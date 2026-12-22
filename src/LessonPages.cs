using System;
using System.Collections.Generic;
using System.Linq;
using GuitarCoach.Controls;
using GuitarCoach.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Automation;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Documents;

namespace GuitarCoach
{
    public sealed partial class MainPage
    {
        private readonly Dictionary<string, LessonAttempt> lessonAttempts = new Dictionary<string, LessonAttempt>();
        private readonly Dictionary<string, LessonAttempt> inlineLessonAttempts = new Dictionary<string, LessonAttempt>();
        private readonly Dictionary<string, string> lastLessonRoots = new Dictionary<string, string>();
        private void ShowHome()
        {
            int completed = Lessons.All.Count(l => store.Data.Lessons.Contains(l.Topic));
            var next = Lessons.All.FirstOrDefault(l => !store.Data.Lessons.Contains(l.Topic)) ?? Lessons.All[0];
            var resume = Card(completed == Lessons.All.Length ? "Keep it musical." : "Your next lesson", next.Title);
            resume.Children.Add(Label(next.Body.Split('.')[0] + ".", 18));
            var actions = Row();
            actions.Children.Add(PrimaryButton(completed == Lessons.All.Length ? "Review a lesson" : "Open lesson", () => OpenLesson(next)));
            actions.Children.Add(ActionButton("Browse lessons", () => Navigate("Learn")));
            resume.Children.Add(actions);
            resume.Children.Add(Label(completed + " / " + Lessons.All.Length + " lessons complete. Progress stays on this device.", 13));
            var practice = Card("Change the starting point", "Apply an idea in a new key, chord or scale without leaving its lesson.");
            practice.Children.Add(PrimaryButton("Random lesson practice", () =>
            {
                var available = Lessons.All.Where(l => LessonExercises.AvailableRoots(l.Topic, store.Data).Length > 0).ToArray();
                StartLessonPractice(available[random.Next(available.Length)]);
            }));
            var desk = Card("Your practice desk", null);
            var shortcuts = Row();
            shortcuts.Children.Add(ActionButton("Tune your guitar", () => Navigate("Tuner")));
            shortcuts.Children.Add(ActionButton("Explore theory", () => Navigate("Theory lab")));
            shortcuts.Children.Add(ActionButton("Quiz me", () => Navigate("Quiz me")));
            shortcuts.Children.Add(ActionButton("View progress", () => Navigate("Progress")));
            desk.Children.Add(shortcuts);
        }
        private void ShowLearn()
        {
            PageContent.Children.Add(Label("Open a lesson, study its example, then practice the same idea from a new starting point."));
            foreach (var lesson in Lessons.All)
            {
                var content = new StackPanel();
                content.Children.Add(Label(lesson.Title, 21));
                content.Children.Add(Label(lesson.Body.Split('.')[0] + "."));
                content.Children.Add(Label(LessonProgress(lesson), 13));
                var button = ActionButton(lesson.Title, () => OpenLesson(lesson));
                button.Content = content;
                button.HorizontalAlignment = HorizontalAlignment.Stretch;
                button.HorizontalContentAlignment = HorizontalAlignment.Stretch;
                button.Margin = new Thickness(0, 0, 0, 14);
                button.Padding = new Thickness(20);
                AutomationProperties.SetName(button, "Open lesson: " + lesson.Title + ". " + LessonProgress(lesson));
                PageContent.Children.Add(button);
            }
        }
        private string LessonProgress(Lesson lesson)
        {
            return store.Data.Lessons.Contains(lesson.Topic) ? "Completed / review anytime" :
                store.Data.LessonCreditRoots(lesson.Topic).Length + " / 3 starting points checked without a hint";
        }
        private void OpenLesson(Lesson lesson) { Navigate("Lesson:" + lesson.Topic); }
        private void ShowLesson(Lesson lesson)
        {
            var exercise = LessonExercises.Worked(lesson);
            var card = Card(lesson.Title, null);
            var summary = Label("WORKED EXAMPLE / " + LessonProgress(lesson));
            card.Children.Add(summary);
            card.Children.Add(LessonPrompt(exercise));
            AddLessonPracticeAction(card, lesson);
            if (HasLessonMetronome(lesson.Topic)) AddMetronome(card);
            AddLessonFigures(card, exercise);
            card.Children.Add(new Disclosure("why this works", Label(lesson.Body), lesson.Title));
            card.Children.Add(Label("This worked example shows the answer, so it does not earn completion credit. Complete three checks on different starting points without hints. Playing here is self-guided, not microphone-verified.", 13));
            if (LessonExercises.AvailableRoots(lesson.Topic, store.Data).Any(r => r != exercise.Root))
            {
                var check = Card("Your turn / answer a check", "A new starting point, using the same idea. Select your answer, then choose Check answer.");
                var content = new StackPanel(); check.Children.Add(content);
                RenderInlineLessonCheck(content, lesson, exercise.Root, () => summary.Text = "WORKED EXAMPLE / " + LessonProgress(lesson));
            }
        }
        private TextBlock LessonPrompt(LessonExercise exercise)
        {
            var prompt = Label(exercise.Prompt, 18);
            prompt.Foreground = Brush(255, 207, 135);
            const string text = "Key finder";
            int index = exercise.Prompt.IndexOf(text, StringComparison.Ordinal);
            if (exercise.Topic == "Keys" && index >= 0)
            {
                prompt.Text = "";
                prompt.Inlines.Add(new Run { Text = exercise.Prompt.Substring(0, index) });
                var link = new Hyperlink { Foreground = Brush(255, 207, 135) };
                link.Inlines.Add(new Run { Text = text });
                AutomationProperties.SetName(link, "Open Key finder with this lesson's chords");
                link.Click += (s, e) =>
                {
                    keyFinderChords = string.Join(" ", exercise.Progression);
                    keyFinderCenter = "";
                    lab = "Key finder";
                    Navigate("Theory lab");
                };
                prompt.Inlines.Add(link);
                prompt.Inlines.Add(new Run { Text = exercise.Prompt.Substring(index + text.Length) });
            }
            return prompt;
        }
        private void RenderInlineLessonCheck(StackPanel panel, Lesson lesson, string referenceRoot, Action updateSummary)
        {
            LessonAttempt attempt;
            if (!inlineLessonAttempts.TryGetValue(lesson.Topic, out attempt))
                inlineLessonAttempts[lesson.Topic] = attempt = CreateLessonAttempt(lesson, referenceRoot);
            panel.Children.Clear();
            AddLessonCheck(panel, lesson, attempt, () =>
            {
                inlineLessonAttempts[lesson.Topic] = CreateLessonAttempt(lesson, referenceRoot);
                RenderInlineLessonCheck(panel, lesson, referenceRoot, updateSummary);
            }, updateSummary, false);
        }
        private void AddLessonPracticeAction(StackPanel panel, Lesson lesson)
        {
            bool available = LessonExercises.AvailableRoots(lesson.Topic, store.Data).Length > 0;
            var button = PrimaryButton("Random practice", () => StartLessonPractice(lesson));
            button.IsEnabled = available; panel.Children.Add(button);
            if (available) panel.Children.Add(Label("Random practice opens a new exercise with answer choices and a Check answer button.", 13));
            if (!available)
            {
                panel.Children.Add(Label("Extended-chord practice unlocks with seventh-family mastery. This worked example is a preview; it does not bypass chord unlocks."));
                panel.Children.Add(ActionButton("Build seventh-chord mastery", () => OpenQuiz("Chord tones")));
            }
        }
        private void StartLessonPractice(Lesson lesson)
        {
            var attempt = CreateLessonAttempt(lesson);
            Navigate("Practice:" + lesson.Topic + ":" + attempt.Exercise.Id);
        }
        private LessonAttempt CreateLessonAttempt(Lesson lesson, string excludedRoot = null)
        {
            string previousRoot;
            lastLessonRoots.TryGetValue(lesson.Topic, out previousRoot);
            var exercise = LessonExercises.Random(lesson, random, store.Data, previousRoot, excludedRoot);
            lastLessonRoots[lesson.Topic] = exercise.Root;
            var attempt = new LessonAttempt(exercise);
            lessonAttempts[exercise.Id] = attempt;
            return attempt;
        }
        private void ShowLessonPractice(Lesson lesson, string attemptId)
        {
            LessonAttempt attempt;
            if (!lessonAttempts.TryGetValue(attemptId, out attempt)) throw new InvalidOperationException("This lesson has no active practice exercise.");
            var card = Card(lesson.Title, "RANDOM PRACTICE");
            if (HasLessonMetronome(lesson.Topic)) AddMetronome(card);
            AddLessonCheck(card, lesson, attempt, () => StartLessonPractice(lesson), null, true);
        }
        private void AddLessonCheck(StackPanel card, Lesson lesson, LessonAttempt attempt, Action next, Action updateSummary, bool includeWorkedLink)
        {
            string route = currentPage;
            var exercise = attempt.Exercise;
            card.Children.Add(Label("Starting point: " + exercise.Root, 14));
            card.Children.Add(Label(exercise.Prompt, 20));
            var progress = Label(LessonProgress(lesson), 14); card.Children.Add(progress);
            card.Children.Add(Label("Try it on your guitar, then answer the check below. This checks understanding, not microphone-verified playing.", 13));
            card.Children.Add(Label(exercise.Check.Prompt, 23));
            var feedback = StatusLabel(attempt.HintUsed ?
                "Guided practice: this exercise does not earn completion credit. Try another starting point without a hint." :
                attempt.Correct ? "Correct. " + LessonProgress(lesson) :
                attempt.Attempts == 0 ? "Select your answer, then choose Check answer. No hint has been used." :
                "Not quite. Try again or reveal the diagram.");
            var solution = new StackPanel();
            Action revealSolution = () =>
            {
                solution.Children.Clear();
                solution.Children.Add(Label(exercise.Check.Explanation, 18));
                AddLessonFigures(solution, exercise);
            };
            var answers = Row();
            string selectedAnswer = attempt.Correct ? exercise.Check.Answer : null;
            bool saving = false;
            Button submit = null;
            card.Children.Add(Label("Your answer", 16));
            foreach (string option in exercise.Check.Options)
            {
                string answer = option;
                var choice = new RadioButton
                {
                    Content = new TextBlock { Text = option, TextWrapping = TextWrapping.Wrap },
                    GroupName = "lesson-" + exercise.Id, MinHeight = 44, Margin = new Thickness(0, 0, 18, 8),
                    IsChecked = selectedAnswer == answer, IsEnabled = !attempt.Correct
                };
                AutomationProperties.SetName(choice, "Answer: " + option);
                choice.Checked += (s, e) => { selectedAnswer = answer; submit.IsEnabled = !saving && !attempt.Correct; };
                answers.Children.Add(choice);
            }
            card.Children.Add(answers);
            card.Children.Add(feedback);
            var actions = Row();
            submit = PrimaryButton("Check answer", async () =>
            {
                if (saving || selectedAnswer == null || attempt.Correct) return;
                saving = true; submit.IsEnabled = false;
                bool correct = attempt.Submit(selectedAnswer, store.Data);
                if (correct) foreach (RadioButton choice in answers.Children) choice.IsEnabled = false;
                await SaveProgress();
                saving = false;
                if (currentPage != route) return;
                submit.IsEnabled = !correct;
                progress.Text = LessonProgress(lesson);
                if (updateSummary != null) updateSummary();
                SetStatus(feedback, correct ? attempt.HintUsed ?
                    "Correct with help. Try a new starting point without a hint to earn completion credit." :
                    "Correct. " + LessonProgress(lesson) :
                    "Not quite. Try again; an unhinted correction can still earn lesson credit.");
                if (correct) revealSolution();
            });
            submit.IsEnabled = selectedAnswer != null && !attempt.Correct;
            actions.Children.Add(submit);
            actions.Children.Add(ActionButton("Another starting point", next));
            actions.Children.Add(ActionButton("Show diagram / hint", () =>
            {
                if (!attempt.Correct) attempt.Reveal();
                revealSolution();
                SetStatus(feedback, attempt.Correct ? "Solution shown. Lesson progress is unchanged." : "Guided practice: this exercise will not earn completion credit. Try another starting point afterward.");
            }));
            if (includeWorkedLink) actions.Children.Add(ActionButton("Worked example", () => OpenLesson(lesson)));
            card.Children.Add(actions);
            card.Children.Add(solution);
            if (attempt.HintUsed || attempt.Correct) revealSolution();
        }
        private void AddLessonFigures(StackPanel panel, LessonExercise exercise)
        {
            if (exercise.Topic == "Keys")
            {
                var progression = Row();
                int[] degrees = { 5, 3, 0, 4 };
                for (int i = 0; i < degrees.Length; i++)
                {
                    int degree = degrees[i];
                    var tones = Music.Notes(exercise.Key.Notes[degree], Music.Chords[degree == 5 ? 1 : 0]);
                    var block = new StackPanel();
                    block.Children.Add(Label(exercise.Progression[i], 25));
                    block.Children.Add(Label(new[] { "vi / minor home?", "IV", "I / major home?", "V" }[i], 13));
                    block.Children.Add(Label(string.Join(" - ", tones)));
                    progression.Children.Add(new Border { Child = block, Width = 170, Padding = new Thickness(12),
                        Margin = new Thickness(0, 0, 10, 10), Background = Brush(41, 70, 83), CornerRadius = new CornerRadius(8) });
                }
                panel.Children.Add(progression);
                panel.Children.Add(Label("Play left to right. The same collection can support " + exercise.Root + " major or " + exercise.Key.Notes[5] + " minor; listen for the point of rest."));
            }
            if (exercise.Topic == "Circle")
            {
                panel.Children.Add(CircleDiagram(exercise.Key));
                int index = Array.IndexOf(Music.Keys, exercise.Key);
                panel.Children.Add(Label(exercise.Key.Name + ": " + exercise.Key.SignatureText + ". Relative minor: " + exercise.Key.Notes[5] +
                    ". IV: " + exercise.Key.Chords[3] + "; V: " + exercise.Key.Chords[4] + ". Clockwise neighbor: " + Music.Keys[(index + 1) % 12].Name + "."));
            }
            foreach (var figure in exercise.Figures)
            {
                panel.Children.Add(Label(figure.Caption, 20));
                var names = Music.Notes(figure.Root, figure.Pattern);
                panel.Children.Add(Label("Formula: " + string.Join(" - ", figure.Pattern.Degrees) + " / notes: " + string.Join(" - ", names)));
                if (figure.Voicing != null)
                {
                    var v = figure.Voicing;
                    var sounded = v.Midi.Select(n => Array.FindIndex(figure.Pattern.Steps, step => Music.Mod(step + Music.PitchClass(figure.Root)) == Music.Mod(n))).ToArray();
                    panel.Children.Add(VoicingDiagram(v, figure.Root, figure.Pattern));
                    panel.Children.Add(Label("Frets, low E to high E: " + string.Join(" ", v.Frets.Select(f => f < 0 ? "x" : f.ToString())) +
                        ". Sounding: " + string.Join(" - ", sounded.Select(i => names[i] + " (" + figure.Pattern.Degrees[i] + ")")) +
                        ". Omitted: " + string.Join(", ", figure.Pattern.Degrees.Except(sounded.Select(i => figure.Pattern.Degrees[i])).DefaultIfEmpty("none")) + "."));
                }
                else
                {
                    panel.Children.Add(Fretboard(figure.Root, figure.Pattern, positions: figure.Positions));
                    panel.Children.Add(Label("Play in order (string / fret): " + string.Join(" > ", figure.Positions.Select(n =>
                        (6 - n.StringIndex) + "/" + n.Fret + " " + names[Array.FindIndex(figure.Pattern.Steps, step => Music.Mod(step + Music.PitchClass(figure.Root)) == Music.Mod(n.Midi))]))));
                }
            }
        }
    }
}
