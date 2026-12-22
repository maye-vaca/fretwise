using System;
using System.Collections.Generic;
using System.Linq;

namespace GuitarCoach.Core
{
    public sealed class FretNote
    {
        public int StringIndex, Fret;
        public int Midi { get { return Music.OpenMidi[StringIndex] + Fret; } }
    }
    public sealed class LessonFigure
    {
        public string Caption, Root;
        public Pattern Pattern;
        public FretNote[] Positions;
        public Voicing Voicing;
    }
    public sealed class LessonExercise
    {
        public string Id = Guid.NewGuid().ToString();
        public string Topic, Root, Prompt;
        public Key Key;
        public string[] Progression;
        public LessonFigure[] Figures = new LessonFigure[0];
        public Question Check;
    }
    public sealed class LessonAttempt
    {
        public LessonExercise Exercise { get; private set; }
        public bool HintUsed { get; private set; }
        public int Attempts { get; private set; }
        public bool Correct { get; private set; }
        public LessonAttempt(LessonExercise exercise) { Exercise = exercise; }
        public void Reveal() { HintUsed = true; }
        public bool Submit(string answer, PracticeProgress progress)
        {
            if (!Exercise.Check.Options.Contains(answer)) throw new ArgumentException("Choose an answer from this exercise.");
            Attempts++; Correct = answer == Exercise.Check.Answer;
            progress.Record(new PracticeResult { Id = Exercise.Id, Round = "lesson-" + Exercise.Topic, Root = Exercise.Root,
                Topic = Exercise.Check.Topic, Kind = "lesson", Family = "", Source = "Theory", Correct = Correct,
                Hinted = HintUsed, FirstAttempt = Attempts == 1, UtcTicks = DateTime.UtcNow.Ticks });
            if (Correct && !HintUsed) progress.CreditLesson(Exercise.Topic, Exercise.Root);
            return Correct;
        }
    }
    public static class LessonExercises
    {
        public static string[] AvailableRoots(string topic, PracticeProgress progress)
        {
            return Music.Roots.Where(r => topic != "Extensions" || ExtensionPatterns(r, progress).Length > 0).ToArray();
        }
        private static Pattern[] ExtensionPatterns(string root, PracticeProgress progress)
        {
            return Music.Chords.Where(p => p.Steps.Last() > 12 && progress.IsUnlocked(root, p)).ToArray();
        }
        public static LessonExercise Worked(Lesson lesson)
        {
            var result = Build(lesson.Topic, ExampleRoot(lesson), new Random(0), false, new PracticeProgress());
            result.Prompt = lesson.Exercise;
            return result;
        }
        public static LessonExercise Random(Lesson lesson, Random random, PracticeProgress progress, string previousRoot = null, string excludedRoot = null)
        {
            if (previousRoot == null) previousRoot = ExampleRoot(lesson);
            var roots = AvailableRoots(lesson.Topic, progress);
            if (roots.Length == 0) throw new InvalidOperationException("Unlock a seventh family before practicing extensions.");
            roots = roots.Where(r => r != excludedRoot).ToArray();
            if (roots.Length == 0) throw new InvalidOperationException("Unlock another starting root to answer a check beside this worked example.");
            var newRoots = roots.Except(progress.LessonCreditRoots(lesson.Topic)).ToArray();
            if (newRoots.Length > 0) roots = newRoots;
            var different = roots.Where(r => r != previousRoot).ToArray();
            if (different.Length > 0) roots = different;
            return Build(lesson.Topic, roots[random.Next(roots.Length)], random, true, progress);
        }
        private static string ExampleRoot(Lesson lesson)
        {
            return lesson.Topic == "Circle" || lesson.Topic == "Dominant" ? "G" :
                lesson.Topic == "Scales" ? "A" : lesson.Topic == "Diminished" ? "B" : "C";
        }
        private static LessonExercise Build(string topic, string root, Random random, bool varied, PracticeProgress progress)
        {
            var exercise = new LessonExercise { Topic = topic, Root = root };
            string answer, question, explanation;
            string[] alternativeAnswers = null;
            Pattern major = Music.Chords[0];
            switch (topic)
            {
                case "Keys":
                {
                    var key = MajorKey(root); exercise.Key = key;
                    exercise.Progression = new[] { key.Chords[5], key.Chords[3], key.Chords[0], key.Chords[4] };
                    exercise.Prompt = "Play " + string.Join(" - ", exercise.Progression) + ". Pause on " + key.Chords[5] +
                        ", then repeat and pause on " + root + ". Hum each possible home note.";
                    answer = key.SignatureText; question = "Which key signature can both the major and relative-minor homes share?";
                    alternativeAnswers = Music.Keys.Take(12).Select(k => k.SignatureText).Where(s => s != answer).Distinct().ToArray();
                    explanation = root + " major and " + key.Notes[5] + " minor share " + answer.ToLowerInvariant() +
                        ", not a tonal center. Neither the chord list nor its last chord alone proves the key.";
                    break;
                }
                case "Circle":
                {
                    var key = MajorKey(root); exercise.Key = key;
                    int index = Array.IndexOf(Music.Keys, key);
                    string neighbor = Music.Keys[(index + 1) % 12].Root;
                    exercise.Prompt = "Explore " + key.Name + ": name its signature, relative minor, IV and V. Move clockwise to " + neighbor + " and identify the changed note.";
                    answer = key.Notes[5]; question = "What is the relative minor of " + key.Name + "?";
                    explanation = key.Name + ": " + key.SignatureText + ". Relative minor: " + answer + ". IV: " + key.Chords[3] + "; V: " + key.Chords[4] +
                        ". Compare sounding pitches at the F#/Db boundary, where the circle respells the key enharmonically.";
                    break;
                }
                case "Intervals":
                {
                    int fret = Music.Mod(Music.PitchClass(root) - Music.OpenMidi[3]);
                    var notes = Music.Notes(root, major);
                    exercise.Prompt = "On string 3 (G), start " + root + " at fret " + fret + ". Play the major third and perfect fifth above it; sing root-third-fifth.";
                    exercise.Figures = new[] { new LessonFigure { Caption = "Root / major third / perfect fifth", Root = root, Pattern = major,
                        Positions = new[] { 0, 4, 7 }.Select(n => new FretNote { StringIndex = 3, Fret = fret + n }).ToArray() } };
                    answer = notes[1]; question = "Which note is the major third above " + root + "?";
                    explanation = string.Join(" - ", notes) + " is 1 - 3 - 5. On one string the third is four frets and the fifth seven frets above the root.";
                    break;
                }
                case "Scales":
                {
                    var pattern = varied ? Music.Scales[random.Next(Music.Scales.Length)] : Music.Scales[3];
                    var figure = Sequence(root, pattern, true);
                    exercise.Figures = new[] { figure };
                    exercise.Prompt = "Play " + root + " " + pattern.Name + " for one ascending octave. Start on string 6, fret " +
                        figure.Positions[0].Fret + ". Say the degrees as you play; return to the octave root.";
                    int degree = random.Next(1, pattern.Degrees.Length);
                    answer = Music.Notes(root, pattern)[degree];
                    question = "Which note is degree " + pattern.Degrees[degree] + " of " + root + " " + pattern.Name + "?";
                    explanation = root + " " + pattern.Name + ": " + string.Join(" - ", Music.Notes(root, pattern)) + " / " + string.Join(" - ", pattern.Degrees) + ".";
                    break;
                }
                case "Arpeggios":
                {
                    exercise.Figures = new[] { Sequence(root, major, true), Sequence(root, Music.Chords[3], false), Sequence(root, Music.Chords[5], false) };
                    exercise.Prompt = "Play " + root + " major as separate 1-3-5-1 notes. Then compare its maj7 and dominant 7 arpeggios: keep the triad, change only the seventh.";
                    answer = Music.Notes(root, Music.Chords[5])[3];
                    question = "Which note supplies b7 in " + root + " dominant 7?";
                    explanation = root + "maj7 has " + Music.Notes(root, Music.Chords[3])[3] + "; " + root + "7 has " + answer + ". These are different chord qualities.";
                    break;
                }
                case "Voicings":
                {
                    var pattern = varied ? Music.Chords[random.Next(2)] : major;
                    var figures = new List<LessonFigure>();
                    for (int inversion = 0; inversion < 3; inversion++)
                    {
                        var voicing = Music.Voicings(root, pattern, 3, 0, inversion).First();
                        if (!varied) voicing = new Voicing { Frets = new[] { -1, -1, -1 }.Concat(new[] { new[] { 5, 5, 3 }, new[] { 9, 8, 8 }, new[] { 12, 13, 12 } }[inversion]).ToArray() };
                        figures.Add(new LessonFigure { Caption = new[] { "Root position", "First inversion", "Second inversion" }[inversion],
                            Root = root, Pattern = pattern, Voicing = voicing });
                    }
                    exercise.Figures = figures.ToArray();
                    exercise.Prompt = "Play " + root + " " + pattern.Name + " on G-B-high E in root position, first inversion and second inversion. Listen to the changing bass, then find a nearby IV-chord grip.";
                    answer = Music.Notes(root, pattern)[1]; question = "Which note belongs in the bass of the first inversion?";
                    explanation = "First inversion puts the third (" + answer + ") below the other chord tones. The chord still contains " + string.Join(" - ", Music.Notes(root, pattern)) + ".";
                    break;
                }
                case "Dominant":
                {
                    var notes = Music.Notes(root, Music.Chords[5]);
                    string tonic = Music.Notes(root, new Pattern("Resolution", "4"))[0];
                    string third = Music.Notes(tonic, major)[1];
                    exercise.Figures = new[] { Sequence(root, Music.Chords[5], false), Sequence(tonic, major, false) };
                    exercise.Prompt = "Play " + root + "7 as separate notes. Resolve its third up a semitone to " + tonic +
                        ", and its b7 down a semitone to the third of " + tonic + " major.";
                    answer = notes[3]; question = "Which b7 of " + root + "7 resolves down to " + third + "?";
                    explanation = string.Join(" - ", notes) + ": " + notes[1] + " moves to " + tonic + "; " + answer + " moves to " + third + ".";
                    break;
                }
                case "Diminished":
                {
                    exercise.Figures = new[] { Sequence(root, Music.Chords[7], false), Sequence(root, Music.Chords[8], false) };
                    exercise.Prompt = "Compare " + root + "m7b5 with " + root + "dim7 one note at a time. Keep 1-b3-b5 and lower only the final note by a semitone.";
                    answer = Music.Notes(root, Music.Chords[8])[3];
                    question = "How is the bb7 of " + root + "dim7 spelled?";
                    explanation = root + "m7b5: " + string.Join(" - ", Music.Notes(root, Music.Chords[7])) + ". " + root + "dim7: " +
                        string.Join(" - ", Music.Notes(root, Music.Chords[8])) + ". A diminished seventh is bb7, not b7; spelling describes its role.";
                    break;
                }
                case "Extensions":
                {
                    var available = varied ? ExtensionPatterns(root, progress) : new[] { Music.Chords[9] };
                    var pattern = available[random.Next(available.Length)];
                    var seventh = pattern.Family.StartsWith("maj") ? Music.Chords[3] : pattern.Family.StartsWith("m") ? Music.Chords[4] : Music.Chords[5];
                    exercise.Figures = new[] { seventh, pattern }.Select(p => new LessonFigure { Caption = p.Name, Root = root, Pattern = p,
                        Voicing = Music.Voicings(root, p, 2, 0, -1).First() }).ToArray();
                    exercise.Prompt = "Compare " + root + " " + seventh.Name + " and " + root + " " + pattern.Name +
                        " partial grips. Name the sounded tones, the highest extension and every omission; do not assume all formula tones fit one grip.";
                    answer = Music.Notes(root, pattern).Last();
                    question = "Which note supplies degree " + pattern.Degrees.Last() + " in " + root + " " + pattern.Name + "?";
                    explanation = string.Join(" - ", Music.Notes(root, pattern)) + " / " + string.Join(" - ", pattern.Degrees) +
                        ". Compact grips can omit tones; the diagram lists the actual sounding notes.";
                    break;
                }
                default: throw new ArgumentException("Unknown lesson topic: " + topic);
            }
            var alternatives = alternativeAnswers ?? Music.Roots.Where(n => Music.PitchClass(n) != Music.PitchClass(answer)).ToArray();
            exercise.Check = new Question { Id = exercise.Id, Topic = "Lesson: " + topic, Kind = "lesson", Family = "",
                Prompt = question, Answer = answer, Explanation = explanation,
                Options = new[] { answer }.Concat(alternatives.OrderBy(n => random.Next()).Take(3))
                    .OrderBy(n => random.Next()).ToArray() };
            return exercise;
        }
        private static Key MajorKey(string root) { return Music.Keys.First(k => !k.Minor && k.Root == root); }
        private static LessonFigure Sequence(string root, Pattern pattern, bool octave)
        {
            int fret = Music.Mod(Music.PitchClass(root) - Music.OpenMidi[0]), start = Music.OpenMidi[0] + fret;
            var steps = octave ? pattern.Steps.Concat(new[] { 12 }) : pattern.Steps;
            var positions = steps.Select(step =>
            {
                int midi = start + step;
                int s = Enumerable.Range(0, 6).Where(i => midi - Music.OpenMidi[i] >= fret && midi - Music.OpenMidi[i] <= fret + 4)
                    .OrderBy(i => midi - Music.OpenMidi[i]).First();
                return new FretNote { StringIndex = s, Fret = midi - Music.OpenMidi[s] };
            }).ToArray();
            return new LessonFigure { Caption = root + " " + pattern.Name, Root = root, Pattern = pattern, Positions = positions };
        }
    }
}
