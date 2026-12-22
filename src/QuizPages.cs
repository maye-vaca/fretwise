using System;
using System.Linq;
using System.Threading.Tasks;
using GuitarCoach.Core;
using GuitarCoach.Controls;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace GuitarCoach
{
    public sealed partial class MainPage
    {
        private readonly Random random = new Random();
        private string quizTopic = "Chord tones", quizMode = "Theory", playType = "Single note";
        private Pattern quizChord = Music.Chords[0], playPattern = Music.Scales[0];
        private string round = Guid.NewGuid().ToString();
        private int roundCount;
        private Question question;
        private bool hinted, submitted;
        private int attempts;
        private TextBlock quizFeedback, playStatus, hintDetails;
        private readonly AnnouncementGate playAnnouncements = new AnnouncementGate();
        private StackPanel questionPanel;
        private SequenceGrader playGrader;
        private int[] playNotes;
        private string playId;

        private void OpenQuiz(string topic)
        {
            quizMode = "Theory"; quizTopic = topic;
            Navigate("Quiz me");
        }
        private void OpenPlay(Pattern pattern)
        {
            playPattern = pattern; quizMode = "Play"; playType = Music.Scales.Contains(pattern) ? "Scale" : "Arpeggio";
            if (Music.Chords.Contains(pattern)) quizChord = pattern;
            Navigate("Quiz me");
        }
        private void ShowQuiz()
        {
            playGrader = null;
            var card = Card(quizMode == "Theory" ? "Choose an answer." : "Play the next prompt.",
                quizMode == "Theory" ? "No microphone needed. Hints are optional." : "Start the microphone when ready. Play one note at a time.");
            var controls = Row();
            controls.Children.Add(Choice("Mode", new[] { "Theory", "Play" }, quizMode, v => { quizMode = v; Navigate("Quiz me"); }));
            controls.Children.Add(Choice("Root", Music.Roots, root, v => { root = v; Navigate("Quiz me"); }));
            var unlocked = Music.Chords.Where(c => store.Data.IsUnlocked(root, c)).ToArray();
            if (!unlocked.Contains(quizChord)) quizChord = Music.Chords[0];
            controls.Children.Add(Choice("Chord family", unlocked.Select(c => c.Name).ToArray(), quizChord.Name, v => { quizChord = unlocked.First(c => c.Name == v); Navigate("Quiz me"); }));
            if (quizMode == "Theory")
                controls.Children.Add(Choice("Topic", new[] { "Chord tones", "Inversions", "Keys", "Intervals", "Fretboard", "Scales", "Dominant", "Diminished", "Sevenths" }, quizTopic, v => { quizTopic = v; Navigate("Quiz me"); }));
            else
            {
                controls.Children.Add(Choice("Play prompt", new[] { "Single note", "Interval", "Scale", "Arpeggio" }, playType, v => { playType = v; Navigate("Quiz me"); }));
                if (playType == "Scale")
                    controls.Children.Add(Choice("Scale", Music.Scales.Select(p => p.Name).ToArray(), Music.Scales.Contains(playPattern) ? playPattern.Name : Music.Scales[0].Name,
                        v => { playPattern = Music.Scales.First(p => p.Name == v); Navigate("Quiz me"); }));
            }
            card.Children.Add(controls);
            questionPanel = new StackPanel(); card.Children.Add(questionPanel);
            NextQuestion();
            card.Children.Add(ActionButton("Start a new round", () => { round = Guid.NewGuid().ToString(); roundCount = 0; NextQuestion(); }));
            var mastery = new StackPanel();
            mastery.Children.Add(Label("Master a root/family with 8 correct of the latest 10 unhinted first-attempt prompts across 2+ rounds, including 3+ chord-tone and 3+ inversion prompts. A round rolls over after 5 answered prompts; you can also start a new round. Hints, retries and duplicate submissions never add mastery credit."));
            mastery.Children.Add(Label("Major -> maj7; minor -> m7. Dominant also needs two b7 foundation answers; diminished needs two b5 answers. Dim7 / m7b5 need diminished mastery plus two b7-versus-bb7 answers. Seventh-family mastery unlocks higher extensions. Three mastered roots generalize that family's mastery. Earned unlocks never disappear."));
            mastery.Children.Add(Label("Only matching chord-family prompts count toward that family. Use the Chord tones and Inversions topics for the required mix. Foundation questions are always accessible, even before a chord family unlocks.", 13));
            PageContent.Children.Add(new Disclosure("how chord unlocks work", mastery, "Practice mastery"));
        }
        private void NextQuestion()
        {
            StopMicrophone(); StopMetronome(); playGrader = null;
            if (roundCount >= 5) { roundCount = 0; round = Guid.NewGuid().ToString(); }
            hinted = false; submitted = false; attempts = 0;
            questionPanel.Children.Clear();
            questionPanel.Children.Add(Label("ROUND " + (roundCount + 1) + " / 5", 11));
            if (quizMode == "Play") { NewPlayQuestion(); return; }
            question = Quiz.Create(random, quizTopic, root, quizChord);
            questionPanel.Children.Add(Label(question.Prompt, 26));
            var answers = Row();
            foreach (string option in question.Options)
            {
                string answer = option;
                answers.Children.Add(ActionButton(option, async () =>
                {
                    var activeQuestion = question;
                    attempts++;
                    bool correct = answer == question.Answer;
                    if (!submitted)
                    {
                        submitted = true; roundCount++;
                        await RecordResult(question.Id, correct, "Theory", question.Topic, question.Kind, question.Family);
                    }
                    if (question != activeQuestion || currentPage != "Quiz me" || quizMode != "Theory") return;
                    SetStatus(quizFeedback, correct ? attempts == 1 ? "Correct." : "Correct after retry (no additional mastery credit)." : "Not quite. Retry, or reveal the explanation.");
                    if (correct)
                    {
                        hintDetails.Visibility = Visibility.Visible;
                        SetStatus(hintDetails, question.Explanation);
                    }
                }));
            }
            questionPanel.Children.Add(answers);
            quizFeedback = StatusLabel("Choose an answer. You can retry without losing access to learning.");
            questionPanel.Children.Add(quizFeedback);
            hintDetails = StatusLabel("");
            hintDetails.Visibility = Visibility.Collapsed;
            questionPanel.Children.Add(hintDetails);
            var buttons = Row();
            buttons.Children.Add(ActionButton("Hint / explanation", () =>
            {
                if (!submitted) hinted = true;
                hintDetails.Visibility = Visibility.Visible;
                SetStatus(hintDetails, (submitted ? "EXPLANATION / " : "HINT / ") + question.Explanation +
                    (submitted ? " Your recorded first answer is unchanged." : " This prompt will not earn mastery credit."));
            }, "Reveal help for this question. Before your first answer, this makes the prompt ineligible for mastery credit."));
            buttons.Children.Add(ActionButton("Next question", () => NextQuestion()));
            questionPanel.Children.Add(buttons);
        }
        private async Task RecordResult(string id, bool correct, string source, string topic, string kind, string family)
        {
            store.Data.Record(new PracticeResult { Id = id, Round = round, Root = root, Family = family, Topic = topic, Kind = kind, Source = source,
                Correct = correct, Hinted = hinted, FirstAttempt = attempts <= 1, UtcTicks = DateTime.UtcNow.Ticks });
            await SaveProgress();
        }
        private void NewPlayQuestion()
        {
            playAnnouncements.Reset();
            playId = Guid.NewGuid().ToString();
            int baseMidi = 48 + Music.Mod(Music.PitchClass(root));
            string prompt;
            if (playType == "Single note")
            {
                int midi = 40 + random.Next(25); playNotes = new[] { midi };
                prompt = "Play " + Music.Chromatic[Music.Mod(midi)] + " in any octave.";
            }
            else if (playType == "Interval")
            {
                int interval = new[] { 3, 4, 5, 7, 10 }[random.Next(5)];
                playNotes = new[] { baseMidi, baseMidi + interval };
                prompt = "Play " + root + ", then " + interval + " semitones above it.";
            }
            else
            {
                Pattern pattern = playType == "Scale" ? (Music.Scales.Contains(playPattern) ? playPattern : Music.Scales[0]) : quizChord;
                playNotes = pattern.Steps.Concat(new[] { 12 }).Select(step => baseMidi + step).ToArray();
                prompt = "Play " + root + " " + pattern.Name + ", ascending, then return to the root.";
                if (pattern.Steps.Last() > 12) prompt = "Play " + root + " " + pattern.Name + " in formula order, then return to the root.";
            }
            questionPanel.Children.Add(Label(prompt, 25));
            questionPanel.Children.Add(Label("Any octave. Let one clean, tuned note ring at a time; mute before a repeated note. Pitch only, not fingering or strummed chords.", 14));
            playStatus = StatusLabel("Ready. Start the microphone, then play the first note.", 20); questionPanel.Children.Add(playStatus);
            hintDetails = StatusLabel("");
            hintDetails.Visibility = Visibility.Collapsed;
            questionPanel.Children.Add(hintDetails);
            playGrader = new SequenceGrader(playNotes, false);
            var actions = Row();
            actions.Children.Add(ActionButton("Hint: show notes", () =>
            {
                if (!submitted) hinted = true;
                hintDetails.Visibility = Visibility.Visible;
                SetStatus(hintDetails, "HINT / " + string.Join(" > ", playNotes.Select(n => Music.Chromatic[Music.Mod(n)])) +
                    (submitted ? ". Your recorded first result is unchanged." : ". No mastery credit for this prompt."));
            }));
            actions.Children.Add(ActionButton("Retry sequence", () =>
            {
                hinted = true; attempts++;
                playGrader = new SequenceGrader(playNotes, false);
                SetStatus(playStatus, "Retrying from the beginning. No additional mastery credit.");
            }));
            actions.Children.Add(ActionButton("Next prompt", () => NextQuestion()));
            questionPanel.Children.Add(actions);
            AudioControls(questionPanel);
            AddMetronome(questionPanel);
            questionPanel.Children.Add(new Disclosure("how note matching works", Label(
                "The microphone matches ordered pitch classes in any octave. A note must remain stable for at least 140 ms and be within 40 cents. Silence, noise and uncertain pitch never pass. This does not verify ascending register, a particular string, fingering, simultaneous chords or technique. Repeated notes need a release or a clear new attack."), "Microphone playing prompts"));
        }
        private async Task UpdatePlay(PitchReading reading)
        {
            if (playGrader == null || playGrader.Complete) return;
            var grader = playGrader;
            grader.Observe(reading, audioClock.Elapsed.TotalMilliseconds);
            string feedback = grader.Feedback + "\n" + grader.Position + " / " + playNotes.Length + " matched";
            SetStatus(playStatus, feedback, false);
            if (playAnnouncements.ShouldAnnounce(feedback, audioClock.Elapsed.TotalMilliseconds, 1000) || grader.Complete) Announce(playStatus);
            if ((grader.HadWrongNote || grader.Complete) && !submitted)
            {
                submitted = true; roundCount++;
                string family = playType == "Arpeggio" ? quizChord.Family : "";
                await RecordResult(playId, grader.Complete && !grader.HadWrongNote, "Microphone", playType, "sequence", family);
                if (playGrader != grader) return;
            }
            if (grader.Complete)
            {
                if (grader.HadWrongNote) SetStatus(playStatus, playStatus.Text + "\nCompleted after corrections; not scored as a first-pass success.");
                StopMicrophone();
            }
        }
        private void ShowProgress()
        {
            var card = Card("See what is sticking.", "Saved locally on this Windows account. No account or cloud sync required.");
            if (!progressAvailable) card.Children.Add(Label("Progress storage unavailable. Check the status message below; existing data is not overwritten."));
            var data = store.Data;
            card.Children.Add(Label(data.Lessons.Count + " / " + Lessons.All.Length + " lessons completed", 25));
            card.Children.Add(Label(data.Results.Count + " answered prompts / " + data.Earned.Count + " earned root-family mastery awards", 20));
            foreach (var group in data.Results.GroupBy(r => r.Source))
                card.Children.Add(Label(group.Key + ": " + group.Count(r => r.Correct) + "/" + group.Count() + " first-submission successes. " +
                    (group.Key == "Theory" ? "Knowledge, not verified playing." : "Real microphone pitch verification only.")));
            var weak = Card("Your next useful practice", "Topic accuracy uses the first submitted answer per prompt. Hint-assisted answers are included here but excluded from mastery.");
            var groups = data.Results.GroupBy(r => r.Topic).OrderBy(g => g.Count(r => r.Correct) / (double)g.Count()).ToArray();
            if (groups.Length == 0) weak.Children.Add(Label("Start a lesson or try a quiz. Your topic accuracy will appear here after you answer."));
            foreach (var group in groups)
            {
                string topic = group.Key;
                var line = Row();
                line.Children.Add(Label(topic + " / " + Math.Round(100.0 * group.Count(r => r.Correct) / group.Count()) + "% / " + group.Count() + " prompts", 17));
                line.Children.Add(ActionButton("Review", () =>
                {
                    var lesson = Lessons.All.FirstOrDefault(l => topic == "Lesson: " + l.Topic);
                    if (lesson != null) OpenLesson(lesson);
                    else OpenQuiz(new[] { "Keys", "Intervals", "Scales", "Dominant", "Diminished", "Sevenths", "Fretboard", "Inversions" }.Contains(topic) ? topic : "Chord tones");
                }));
                weak.Children.Add(line);
            }
            var mastery = Card("Root-by-root mastery", "Theory awards unlock learning; microphone performance never gates theory access. Previously earned awards are retained.");
            foreach (string family in new[] { "major", "minor", "maj7", "m7", "dom7", "dim", "m7b5", "dim7" })
            {
                var earned = Music.Roots.Where(r => data.Earned.Contains("Theory|" + r + "|" + family)).ToArray();
                var eligible = data.Eligible(root, family, "Theory");
                mastery.Children.Add(Label(family + ": " + (earned.Length == 0 ? "not yet earned" : string.Join(", ", earned)) +
                    (earned.Length >= 3 ? " / generalized across roots" : "") + "\n" + root + " latest eligible: " + eligible.Count(r => r.Correct) + "/" + eligible.Length +
                    ", chord-tone " + eligible.Count(r => r.Kind == "tones") + ", inversion " + eligible.Count(r => r.Kind == "inversion") + ", rounds " + eligible.Select(r => r.Round).Distinct().Count(), 14));
            }
        }
    }
}
