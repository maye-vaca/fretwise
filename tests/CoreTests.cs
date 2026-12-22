using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using GuitarCoach.Core;

static class CoreTests
{
    static int checks;
    static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
    static void Main()
    {
        Check(string.Join(" ", Music.Notes("F#", Music.Scales[0])) == "F# G# A# B C# D# E#", "Key spelling");
        Check(string.Join(" ", Music.Notes("C", Music.Chords[8])) == "C Eb Gb Bbb", "Diminished seventh spelling");
        Check(Music.Keys[0].Chords.SequenceEqual(new[] { "C", "Dm", "Em", "F", "G", "Am", "Bdim" }), "Diatonic triads");
        Check(Music.IdentifyKeys("Am F C G", "A")[0].Key.Name == "A minor", "Relative-key center");
        Check(Music.IdentifyKeys("C F G7", "C")[0].Key.Name == "C major", "Dominant key");
        bool invalid = false; try { Music.IdentifyKeys("Hwat", ""); } catch (ArgumentException) { invalid = true; }
        Check(invalid, "Reject unknown chords");
        var voicings = Music.Voicings("C", Music.Chords[0], 3, 0, 1);
        Check(voicings.Count > 0 && voicings.All(v => Music.Mod(v.Bass) == 4), "First inversion bass");
        Check(voicings.All(v => v.Midi.Select(n => Music.Mod(n)).OrderBy(n => n).SequenceEqual(new[] { 0, 4, 7 })), "Voicing chord tones");
        TheoryTests();
        PitchTests();
        GraderTests();
        MasteryTests();
        ButtonLayoutTests();
        AnnouncementTests();
        NavigationTests();
        LessonTests();
        MetronomeTests();
        Console.WriteLine("PASS: " + checks + " core checks");
    }
    static void MetronomeTests()
    {
        int tempo;
        foreach (string value in new[] { "30", "80", "240", " 120 " })
            Check(MetronomeClock.TryTempo(value, out tempo), "Whole-number tempo is accepted: " + value);
        foreach (string value in new[] { "", "0", "29", "241", "-1", "80.5", "1e2", "NaN", "9999999999", null })
            Check(!MetronomeClock.TryTempo(value, out tempo), "Invalid tempo rejected: " + value);
        foreach (int bpm in new[] { 30, 80, 137, 240 })
        {
            var clock = new MetronomeClock();
            clock.SetTempo(bpm);
            var stopped = Enumerable.Repeat(1f, 480).ToArray();
            clock.Render(stopped);
            Check(stopped.All(v => v == 0) && clock.Beats == 0, "Clock starts stopped and renders silence");
            clock.Start();
            long total = 0;
            var rng = new Random(19);
            for (int i = 0; i < 1800; i++)
            {
                int count = rng.Next(32, 1537);
                var samples = new float[count];
                clock.Render(samples); total += count;
                long expected = (long)Math.Ceiling(total * (double)bpm / (MetronomeClock.SampleRate * 60));
                Check(clock.Beats == expected, "Sample-count timing has no per-quantum rounding drift");
                Check(samples.All(v => Math.Abs(v) <= .25 && !float.IsNaN(v)), "Click samples are finite and bounded");
            }
            long beats = clock.Beats;
            clock.Stop(); clock.Render(stopped); clock.Advance(48000);
            Check(clock.Beats == beats && stopped.All(v => v == 0), "Stopped clock cannot advance or emit audio");
            clock.Start(); clock.Render(new float[1]);
            Check(clock.Beats == 1, "Restart resets count and emits one initial beat");
        }
        var exact = new MetronomeClock();
        exact.SetTempo(120); exact.Start();
        var second = new float[48000]; exact.Render(second);
        Check(second.Take(384).Any(v => v != 0) && second.Skip(384).Take(24000 - 384).All(v => v == 0) &&
            second.Skip(24000).Take(384).Any(v => v != 0) && second.Skip(24384).All(v => v == 0),
            "At 120 BPM two eight-millisecond clicks are separated by silence in one second");
        exact.SetTempo(60); exact.Render(new float[48000]);
        Check(exact.Beats == 2, "Tempo change schedules next beat at the new interval, without an extra immediate click");
        exact.Render(new float[1]); Check(exact.Beats == 3, "Changed tempo takes effect at its exact boundary");
        var visual = new MetronomeClock(); visual.SetTempo(137); visual.Start();
        visual.Advance(48000 * 600);
        Check(visual.Beats == 1370, "Delayed visual callbacks skip stale beats instead of accumulating timer drift");
        visual.Advance(1); Check(visual.Beats == 1371, "Visual beat boundary matches the sample clock");
        var state = new MetronomeSession();
        Check(!state.Running && !state.Starting && state.Tempo == 80, "Session starts stopped at a comfortable tempo");
        Check(state.Begin(false) && state.Starting && !state.Begin(false), "Only one start may be pending");
        state.Stop(); state.Ready();
        Check(!state.Running, "Canceled startup cannot become active later");
        Check(!state.Begin(true) && state.Error.Contains("microphone"), "Audible start is blocked during microphone access or capture");
        state.SetAudible(false); Check(state.Begin(true), "Visual-only beats are allowed with the microphone");
        state.Ready(); Check(state.Running && !state.MicrophoneStarting(), "Starting microphone does not stop silent visual guidance");
        state.SetAudible(true); Check(!state.Running, "Switching output mode stops playback");
        state.Begin(false); Check(state.MicrophoneStarting() && !state.Starting, "Microphone start cancels pending audible startup");
        state.Begin(false); state.Ready();
        Check(state.MicrophoneStarting() && !state.Running, "Microphone start stops active audible playback");
        Check(state.SetTempo("92") && state.Begin(false), "Valid tempo can be used after stopping");
        state.Ready(); Check(!state.SetTempo("oops") && !state.Running && state.Tempo == 92 && state.Error != null,
            "Invalid edit stops playback explicitly without silently changing the last valid tempo");
        state.SetTempo("92"); state.Begin(false); state.Ready(); state.Stop();
        Check(state.Tempo == 92 && !state.Running, "Navigation or suspension stop preserves tempo but never auto-resumes");
        state.Fail("Device removed");
        Check(!state.Running && !state.Starting && state.Error == "Device removed", "Audio errors leave an explicit stopped state");
        var gate = new MicrophoneQuietGate();
        var sound = PitchDetector.Analyze(Tone(440), 16000);
        var silence = PitchDetector.Analyze(new float[2048], 16000);
        Check(gate.Observe(sound, 0), "No metronome use leaves normal microphone behavior unchanged");
        gate.Arm();
        Check(!gate.Observe(sound, 1000), "Click-tail protection blocks pitched sound before quiet");
        Check(!gate.Observe(silence, 1100) && !gate.Observe(silence, 1399), "A short silence cannot re-arm grading");
        Check(!gate.Observe(sound, 1400) && !gate.Observe(silence, 1500), "Another sound restarts the required quiet interval");
        Check(gate.Observe(silence, 1800) && gate.Observe(sound, 1900), "Pitch checking resumes only after 300 ms of observed quiet");
        gate.Arm(); gate.Observe(silence, 2000); gate.Arm();
        Check(!gate.Observe(silence, 3000), "Restarting capture does not reuse quiet from an earlier request");
    }
    static void NavigationTests()
    {
        var history = new PageHistory();
        Check(!history.Back() && !history.Forward(), "Empty navigation does not move");
        history.Visit("Home");
        Check(!history.CanGoBack && !history.CanGoForward, "Home is the history root");
        history.Visit("Learn"); history.Visit("Learn");
        history.Visit("Lesson:Keys");
        history.Visit("Practice:Keys:first");
        history.Visit("Practice:Keys:second");
        Check(history.Back() && history.Current == "Practice:Keys:first", "Back preserves the specific random exercise");
        Check(history.Forward() && history.Current == "Practice:Keys:second", "Forward returns to the later exercise");
        history.Back(); history.Back();
        Check(history.Current == "Lesson:Keys", "Back returns to the worked example");
        history.Visit("Tuner");
        Check(!history.CanGoForward, "A new destination discards the old forward branch");
        history.Back(); history.Back();
        Check(history.Current == "Learn", "Refreshing a page did not add duplicate history entries");
        Check(history.Back() && history.Current == "Home" && !history.Back(), "Back reaches Home without underflow");
        history.Visit("Home");
        Check(history.CanGoForward, "Revisiting the current page does not destroy forward history");
    }
    static void LessonTests()
    {
        var data = new PracticeProgress();
        var rng = new Random(41);
        foreach (var lesson in Lessons.All)
        {
            var worked = LessonExercises.Worked(lesson);
            Check(worked.Prompt == lesson.Exercise, "Worked diagram accompanies the original exercise");
            string previous = worked.Root;
            if (lesson.Topic == "Extensions") continue;
            for (int i = 0; i < 16; i++)
            {
                var exercise = LessonExercises.Random(lesson, rng, data, previous);
                Check(exercise.Root != previous, "Random practice changes the starting point");
                Check(exercise.Check.Options.Length == 4 &&
                    exercise.Check.Options.Distinct().Count() == 4 &&
                    exercise.Check.Options.Count(n => n == exercise.Check.Answer) == 1, "Lesson check has one unambiguous answer");
                if (lesson.Topic != "Keys") Check(exercise.Check.Options.Select(Music.PitchClass).Distinct().Count() == 4, "Note choices do not contain equivalent enharmonic answers");
                Check(exercise.Check.Topic == "Lesson: " + lesson.Topic && exercise.Check.Family == "", "Lesson evidence is separate from chord mastery");
                if (lesson.Topic == "Keys")
                {
                    var candidates = Music.IdentifyKeys(string.Join(" ", exercise.Progression), "");
                    Check(candidates.Any(c => c.Key.Name == exercise.Key.Name) &&
                        candidates.Any(c => c.Key.Minor && c.Key.Root == exercise.Key.Notes[5]),
                        "Lesson chord prefill preserves both major and relative-minor Key finder candidates");
                }
                foreach (var figure in exercise.Figures)
                {
                    var expected = figure.Pattern.Steps.Select(n => Music.Mod(Music.PitchClass(figure.Root) + n)).ToArray();
                    if (figure.Positions != null)
                    {
                        Check(figure.Positions.All(n => n.StringIndex >= 0 && n.StringIndex < 6 && n.Fret >= 0 && n.Fret <= 18), "Lesson route is playable on the guitar");
                        Check(figure.Positions.Select(n => Music.Mod(n.Midi)).Take(expected.Length).SequenceEqual(expected), "Diagram follows the formula in order, not arbitrary scale dots");
                    }
                    if (figure.Voicing != null)
                        Check(figure.Voicing.Midi.All(n => expected.Contains(Music.Mod(n))), "Lesson grip only sounds the stated chord tones");
                }
                previous = exercise.Root;
            }
        }
        var interval = LessonExercises.Worked(Lessons.All.First(l => l.Topic == "Intervals"));
        Check(interval.Figures[0].Positions.All(n => n.StringIndex == 3) &&
            interval.Figures[0].Positions.Select(n => n.Fret).SequenceEqual(new[] { 5, 9, 12 }), "Original C-E-G example marks the exact G-string frets");
        var scale = LessonExercises.Worked(Lessons.All.First(l => l.Topic == "Scales"));
        Check(scale.Figures[0].Positions.Select(n => n.Midi).SequenceEqual(new[] { 45, 48, 50, 52, 55, 57 }), "Worked A minor pentatonic route is one ascending octave");
        var voicings = LessonExercises.Worked(Lessons.All.First(l => l.Topic == "Voicings"));
        Check(voicings.Figures.Select(f => Music.Mod(f.Voicing.Bass)).SequenceEqual(new[] { 0, 4, 7 }), "Original triad diagrams distinguish all three inversions");
        var extension = Lessons.All.First(l => l.Topic == "Extensions");
        Check(LessonExercises.AvailableRoots(extension.Topic, data).Length == 0, "Lesson practice cannot bypass extension gates");
        bool locked = false;
        try { LessonExercises.Random(extension, rng, data); } catch (InvalidOperationException) { locked = true; }
        Check(locked, "Locked random extension practice reports its prerequisite");
        data.Earned.Add("Theory|C|major");
        data.Earned.Add("Theory|C|maj7");
        for (int i = 0; i < 10; i++)
        {
            var exercise = LessonExercises.Random(extension, rng, data);
            Check(exercise.Root == "C" && exercise.Figures.All(f => data.IsUnlocked(exercise.Root, f.Pattern)), "Extension randomization uses only unlocked root/families");
        }
        var lessonKeys = Lessons.All.First(l => l.Topic == "Keys");
        string previousInlineRoot = null;
        for (int i = 0; i < 24; i++)
        {
            var inline = LessonExercises.Random(lessonKeys, rng, new PracticeProgress(), previousInlineRoot, "C");
            Check(inline.Root != "C" && inline.Root != previousInlineRoot, "Inline checks differ from the visible worked answer and previous starting point");
            previousInlineRoot = inline.Root;
        }
        bool noFreshRoot = false;
        try { LessonExercises.Random(extension, rng, data, excludedRoot: "C"); }
        catch (InvalidOperationException) { noFreshRoot = true; }
        Check(noFreshRoot, "Inline extension checks cannot reuse the only unlocked worked-example root");
        var progress = new PracticeProgress();
        var first = new LessonAttempt(LessonExercises.Random(lessonKeys, rng, progress));
        first.Submit(first.Exercise.Check.Options.First(o => o != first.Exercise.Check.Answer), progress);
        first.Submit(first.Exercise.Check.Answer, progress);
        Check(progress.LessonCreditRoots("Keys").Length == 1 && !progress.Results.Single().Correct, "Unhinted correction earns learning credit without overwriting first-answer accuracy");
        first.Submit(first.Exercise.Check.Answer, progress);
        Check(progress.Results.Count == 1 && progress.LessonCreditRoots("Keys").Length == 1, "Duplicate submissions cannot inflate lesson credit");
        var hinted = new LessonAttempt(LessonExercises.Random(lessonKeys, rng, progress));
        hinted.Reveal(); hinted.Submit(hinted.Exercise.Check.Answer, progress);
        Check(progress.LessonCreditRoots("Keys").Length == 1, "Revealed solution is guided practice, not completion credit");
        for (int i = 0; i < 2; i++)
        {
            var attempt = new LessonAttempt(LessonExercises.Random(lessonKeys, rng, progress));
            attempt.Submit(attempt.Exercise.Check.Answer, progress);
            Check(progress.Lessons.Contains("Keys") == (i == 1), "Lesson completion requires exactly three distinct starting roots");
        }
        Check(!progress.IsUnlocked("C", Music.Chords[3]), "Lesson completion does not manufacture chord-family mastery");
        using (var stream = new MemoryStream())
        {
            var serializer = new DataContractJsonSerializer(typeof(PracticeProgress));
            serializer.WriteObject(stream, progress); stream.Position = 0;
            var saved = (PracticeProgress)serializer.ReadObject(stream);
            Check(saved.Lessons.Contains("Keys") && saved.LessonCreditRoots("Keys").Length == 3, "Partial credits and earned completion survive serialization");
        }
        using (var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("{\"Lessons\":[\"Circle\"],\"Results\":[],\"Earned\":[]}")))
        {
            var old = (PracticeProgress)new DataContractJsonSerializer(typeof(PracticeProgress)).ReadObject(stream);
            Check(old.LessonCredits != null && old.Lessons.Contains("Circle"), "Old progress migrates without removing previous completions");
        }
    }
    static void AnnouncementTests()
    {
        var gate = new AnnouncementGate();
        Check(gate.ShouldAnnounce("Flat", 0, 2000), "First tuner state is announced immediately");
        Check(!gate.ShouldAnnounce("Flat", 2500, 2000), "Repeated frames of the same state do not repeat announcements");
        Check(gate.ShouldAnnounce("In tune", 2500, 2000), "Changed state is announced after the interval");
        Check(!gate.ShouldAnnounce("Sharp", 2600, 2000), "Rapid state changes do not flood speech");
        Check(!gate.ShouldAnnounce("Sharp", 4499, 2000), "Throttle applies until the full interval");
        Check(gate.ShouldAnnounce("Sharp", 4500, 2000), "A throttled state can be announced once it remains current");
        gate.Reset();
        Check(gate.ShouldAnnounce("Sharp", 4510, 2000), "A new listening session announces even the previous state");
    }
    static void ButtonLayoutTests()
    {
        var sizes = new[] { new FlowSize(140, 54), new FlowSize(110, 54), new FlowSize(190, 54), new FlowSize(120, 54), new FlowSize(160, 54) };
        var wide = FlowLayout.Create(800, sizes);
        Check(wide.Slots[2].Width == 190 && wide.Slots[4].Width == 160, "Long button labels retain their measured width, not the first button's slot");
        Check(wide.Width == 720 && wide.Height == 54, "Wide theory tabs use one row");
        var narrow = FlowLayout.Create(320, sizes);
        Check(narrow.Slots[2].X == 0 && narrow.Slots[2].Y == 54, "Long scale button wraps to next row");
        Check(narrow.Slots[3].Y == 54 && narrow.Slots[4].Y == 108 && narrow.Height == 162, "Responsive rows preserve all labels");
        Check(narrow.Slots.All(s => s.X + s.Width <= 320), "No row overflows viewport");
        var exact = FlowLayout.Create(250, sizes.Take(2));
        Check(exact.Height == 54, "Exact-fit buttons stay on one row");
        var mixed = FlowLayout.Create(320, new[] { new FlowSize(180, 90), new FlowSize(150, 44) });
        Check(mixed.Slots[1].Y == 90 && mixed.Height == 134, "Tall selectors and short buttons do not overlap rows");
        Check(FlowLayout.Create(320, new FlowSize[0]).Height == 0, "Empty control row has no height");
    }
    static void TheoryTests()
    {
        foreach (var key in Music.Keys)
        {
            Check(key.Notes.Select(Music.PitchClass).Distinct().Count() == 7, key.Name + " has seven pitches");
            Check(key.Chords.Length == 7, key.Name + " diatonic count");
        }
        foreach (string root in Music.Roots)
        foreach (var pattern in Music.Chords.Concat(Music.Scales))
        {
            var pcs = Music.Notes(root, pattern).Select(Music.PitchClass);
            Check(pcs.SequenceEqual(pattern.Steps.Select(s => Music.Mod(Music.PitchClass(root) + s))), root + " " + pattern.Name + " spelling matches formula");
        }
        var rng = new Random(7);
        foreach (string topic in new[] { "Chord tones", "Inversions", "Keys", "Intervals", "Fretboard", "Scales", "Dominant", "Diminished", "Sevenths" })
        for (int i = 0; i < 30; i++)
        {
            var q = Quiz.Create(rng, topic, Music.Roots[i % 12], Music.Chords[i % 2]);
            Check(q.Options.Length == 4 && q.Options.Distinct().Count() == 4 && q.Options.Count(n => n == q.Answer) == 1, topic + " one answer");
            Check((topic == "Chord tones" || topic == "Inversions") || (q.Family == "" && q.Kind == "theory"), "Unrelated topics must not grant chord mastery");
        }
        foreach (string root in Music.Roots)
        foreach (var chord in Music.Chords)
        {
            var positions = Music.Voicings(root, chord, 3, 0, -1);
            Check(positions.Count > 0, root + chord.Name + " has a voicing");
            foreach (var v in positions)
            {
                var sounded = v.Midi.Select(n => Music.Mod(n)).ToArray();
                Check(sounded.All(n => chord.Steps.Select(s => Music.Mod(Music.PitchClass(root) + s)).Contains(n)), "Only chord tones in voicing");
                Check(v.Frets.Where(f => f >= 0).Max() - v.Position <= 4, "Voicing span bounded");
            }
        }
        Check(Music.Notes("B", Music.Chords[7]).Last() == "A", "Half-diminished b7");
        Check(Music.Notes("B", Music.Chords[8]).Last() == "Ab", "Fully diminished bb7");
    }
    static float[] Tone(double hz, double amplitude = .2, bool harmonics = false)
    {
        var samples = new float[2048];
        for (int i = 0; i < samples.Length; i++)
        {
            double time = i / 16000.0;
            samples[i] = (float)(amplitude * (Math.Sin(2 * Math.PI * hz * time) +
                (harmonics ? .65 * Math.Sin(4 * Math.PI * hz * time) + .3 * Math.Sin(6 * Math.PI * hz * time) : 0)));
        }
        return samples;
    }
    static void PitchTests()
    {
        foreach (double hz in new[] { 65.41, 82.4069, 110, 146.832, 196, 246.942, 329.628, 440, 659.255, 1046.5 })
        foreach (bool harmonics in new[] { false, true })
        {
            var result = PitchDetector.Analyze(Tone(hz, .2, harmonics), 16000);
            Check(result.Reliable && Math.Abs(1200 * Math.Log(result.Frequency / hz, 2)) < 8, "Pitch within 8 cents: " + hz + " => " + result.Frequency);
        }
        foreach (int cents in new[] { -35, -10, 10, 35 })
        {
            double hz = 110 * Math.Pow(2, cents / 1200.0);
            var result = PitchDetector.Analyze(Tone(hz), 16000);
            Check(result.Reliable && Math.Abs(Music.Cents(result.Frequency, 45) - cents) < 3, "Detuning " + cents);
        }
        Check(!PitchDetector.Analyze(new float[2048], 16000).Reliable, "Silence uncertain");
        Check(!PitchDetector.Analyze(Tone(110, .001), 16000).Reliable, "Quiet note uncertain");
        Check(!PitchDetector.Analyze(Enumerable.Repeat(.2f, 2048).ToArray(), 16000).Reliable, "DC is not a note");
        var rng = new Random(42);
        for (int test = 0; test < 20; test++)
        {
            var noise = Enumerable.Range(0, 2048).Select(_ => (float)((rng.NextDouble() - .5) * .5)).ToArray();
            Check(!PitchDetector.Analyze(noise, 16000).Reliable, "Noise uncertain");
        }
        var offset = Tone(196).Select(s => s + .15f).ToArray();
        Check(PitchDetector.Analyze(offset, 16000).Midi == 55, "DC offset pitch");
    }
    static PitchReading Reading(int midi)
    {
        return new PitchReading { Frequency = Music.Frequency(midi), Confidence = .99, Reliable = true, Level = .15 };
    }
    static void Feed(SequenceGrader grader, PitchReading reading, ref double clock, int count = 8)
    {
        for (int i = 0; i < count; i++) { clock += 50; grader.Observe(reading, clock); }
    }
    static void GraderTests()
    {
        double clock = 0;
        var repeated = new SequenceGrader(new[] { 60, 60 }, false);
        Feed(repeated, Reading(48), ref clock, 35);
        Check(repeated.Position == 1, "Held note counted once, octave ignored");
        Feed(repeated, new PitchReading(), ref clock, 4);
        Feed(repeated, Reading(60), ref clock);
        Check(repeated.Complete, "Release rearms repeat");
        var sequence = new SequenceGrader(new[] { 60, 64, 67, 72 }, false);
        Feed(sequence, Reading(60), ref clock);
        Feed(sequence, Reading(62), ref clock);
        Check(sequence.Position == 1 && sequence.HadWrongNote, "Wrong pitch not advanced");
        Feed(sequence, Reading(64), ref clock);
        Feed(sequence, Reading(67), ref clock);
        Feed(sequence, Reading(72), ref clock);
        Check(sequence.Complete, "Ordered arpeggio");
        var exact = new SequenceGrader(new[] { 60 }, true);
        Feed(exact, Reading(48), ref clock);
        Check(!exact.Complete, "Exact octave rejects lower octave");
        Feed(exact, Reading(60), ref clock);
        Check(exact.Complete, "Exact octave accepted");
        var uncertain = new SequenceGrader(new[] { 60 }, false);
        var weak = Reading(60); weak.Confidence = .5;
        Feed(uncertain, weak, ref clock, 20);
        Feed(uncertain, new PitchReading { Level = .2 }, ref clock, 20);
        Feed(uncertain, new PitchReading(), ref clock, 20);
        Check(uncertain.Position == 0, "Uncertainty, noise, silence never pass");
        var detuned = Reading(60); detuned.Frequency *= Math.Pow(2, 45 / 1200.0);
        Feed(uncertain, detuned, ref clock);
        Check(!uncertain.Complete, "Out-of-tune note not accepted");
        var fleeting = new SequenceGrader(new[] { 60 }, false);
        Feed(fleeting, Reading(60), ref clock, 2);
        Check(!fleeting.Complete, "Transient cannot pass");
        clock += 1000; fleeting.Observe(Reading(60), clock);
        Check(!fleeting.Complete, "Long observation gap resets stability");
    }
    static PracticeResult Result(int i, string root, string family, bool correct = true)
    {
        return new PracticeResult { Id = root + family + i, Root = root, Family = family, Topic = "Chord tones", Kind = i % 2 == 0 ? "tones" : "inversion", Source = "Theory", FirstAttempt = true,
            Correct = correct, Round = (i / 5).ToString(), UtcTicks = i + 1 };
    }
    static void MasteryTests()
    {
        var data = new PracticeProgress();
        for (int i = 0; i < 9; i++) data.Record(Result(i, "C", "major"));
        Check(!data.IsUnlocked("C", Music.Chords[3]), "No premature seventh unlock");
        var hint = Result(9, "C", "major"); hint.Hinted = true; data.Record(hint);
        Check(!data.Mastered("C", "major"), "Hint excluded");
        var tenth = Result(10, "C", "major"); data.Record(tenth);
        Check(data.IsUnlocked("C", Music.Chords[3]), "Mastery unlocks maj7");
        Check(!data.Record(tenth), "Duplicate result rejected");
        for (int i = 11; i < 25; i++) data.Record(Result(i, "C", "major", false));
        Check(data.Mastered("C", "major"), "Earned mastery retained after misses");
        Check(!data.IsUnlocked("Db", Music.Chords[3]), "Another root still gated");
        foreach (string root in new[] { "D", "E" })
            for (int i = 0; i < 10; i++) data.Record(Result(i, root, "major"));
        Check(data.IsUnlocked("Db", Music.Chords[3]), "Three roots generalize mastery");
        Check(!data.IsUnlocked("C", Music.Chords[9]), "Higher extension waits for seventh mastery");
        for (int i = 0; i < 10; i++) data.Record(Result(i, "C", "maj7"));
        Check(data.IsUnlocked("C", Music.Chords[9]), "Seventh mastery unlocks higher extension");
        Check(!data.IsUnlocked("C", Music.Chords[5]), "Dominant foundation gate");
        for (int i = 0; i < 2; i++) { var r = Result(i, "C", ""); r.Topic = "Dominant"; data.Record(r); }
        Check(data.IsUnlocked("C", Music.Chords[5]), "Dominant foundation passed");
        var onlyTones = new PracticeProgress();
        for (int i = 0; i < 12; i++) { var r = Result(i, "A", "minor"); r.Kind = "tones"; onlyTones.Record(r); }
        Check(!onlyTones.Mastered("A", "minor"), "Inversion evidence required");
        var mic = new PracticeProgress();
        for (int i = 0; i < 10; i++) { var r = Result(i, "A", "minor"); r.Source = "Microphone"; mic.Record(r); }
        Check(!mic.Mastered("A", "minor") && mic.Mastered("A", "minor", "Microphone"), "Mic separate from theory");
        var retry = new PracticeProgress();
        for (int i = 0; i < 20; i++) { var r = Result(i, "A", "minor"); r.FirstAttempt = false; retry.Record(r); }
        Check(!retry.Mastered("A", "minor"), "Retries excluded");
        using (var stream = new MemoryStream())
        {
            var serializer = new DataContractJsonSerializer(typeof(PracticeProgress));
            serializer.WriteObject(stream, data); stream.Position = 0;
            var reloaded = (PracticeProgress)serializer.ReadObject(stream);
            Check(reloaded.Results.Count == data.Results.Count && reloaded.Mastered("C", "major") && reloaded.IsUnlocked("C", Music.Chords[9]), "Progress and earned unlocks survive serialization");
        }
    }
}
