using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace GuitarCoach.Core
{
    [DataContract]
    public sealed class PracticeResult
    {
        [DataMember] public string Id;
        [DataMember] public string Round;
        [DataMember] public string Root;
        [DataMember] public string Family;
        [DataMember] public string Topic;
        [DataMember] public string Kind;
        [DataMember] public string Source;
        [DataMember] public bool Correct;
        [DataMember] public bool Hinted;
        [DataMember] public bool FirstAttempt;
        [DataMember] public long UtcTicks;
    }
    [DataContract]
    public sealed class PracticeProgress
    {
        [DataMember] public List<string> Lessons = new List<string>();
        [DataMember] public List<PracticeResult> Results = new List<PracticeResult>();
        [DataMember] public List<string> Earned = new List<string>();
        [DataMember] public List<string> LessonCredits = new List<string>();
        [OnDeserializing]
        private void PrepareLessonCredits(StreamingContext context)
        {
            // Older saves have no lesson-credit field; an explicit null remains invalid.
            LessonCredits = new List<string>();
        }
        public bool Record(PracticeResult result)
        {
            if (Results.Any(r => r.Id == result.Id)) return false;
            Results.Add(result);
            foreach (string source in new[] { "Theory", "Microphone" })
                foreach (string root in Music.Roots)
                    foreach (string family in new[] { "major", "minor", "maj7", "m7", "dom7", "dim", "m7b5", "dim7" })
                        if (MeetsMastery(root, family, source)) Earn(source, root, family);
            return true;
        }
        public string[] LessonCreditRoots(string topic)
        {
            return LessonCredits.Where(c => c.StartsWith(topic + "|")).Select(c => c.Substring(topic.Length + 1)).Distinct().ToArray();
        }
        internal void CreditLesson(string topic, string root)
        {
            if (!global::GuitarCoach.Core.Lessons.All.Any(l => l.Topic == topic) || !Music.Roots.Contains(root))
                throw new ArgumentException("Lesson credit needs a known lesson and starting root.");
            string credit = topic + "|" + root;
            if (!LessonCredits.Contains(credit)) LessonCredits.Add(credit);
            if (LessonCreditRoots(topic).Length >= 3 && !Lessons.Contains(topic)) Lessons.Add(topic);
        }
        private void Earn(string source, string root, string family)
        {
            string key = source + "|" + root + "|" + family;
            if (!Earned.Contains(key)) Earned.Add(key);
        }
        public bool Mastered(string root, string family, string source = "Theory")
        {
            return Earned.Contains(source + "|" + root + "|" + family) ||
                Music.Roots.Count(r => Earned.Contains(source + "|" + r + "|" + family)) >= 3;
        }
        public PracticeResult[] Eligible(string root, string family, string source)
        {
            return Results.Where(r => r.Root == root && r.Family == family && r.Source == source && r.FirstAttempt && !r.Hinted)
                .OrderByDescending(r => r.UtcTicks).Take(10).ToArray();
        }
        private bool MeetsMastery(string root, string family, string source)
        {
            var latest = Eligible(root, family, source);
            return latest.Length == 10 && latest.Count(r => r.Correct) >= 8 && latest.Select(r => r.Round).Distinct().Count() >= 2 &&
                latest.Count(r => r.Kind == "tones") >= 3 && latest.Count(r => r.Kind == "inversion") >= 3;
        }
        private bool Prerequisite(string root, string topic)
        {
            return Results.Count(r => r.Root == root && r.Topic == topic && r.Source == "Theory" && r.FirstAttempt && !r.Hinted && r.Correct) >= 2;
        }
        public bool IsUnlocked(string root, Pattern chord)
        {
            switch (chord.Family)
            {
                case "major": case "minor": case "power": return true;
                case "maj7": return Mastered(root, "major");
                case "m7": return Mastered(root, "minor");
                case "dom7": return Mastered(root, "major") && Prerequisite(root, "Dominant");
                case "dim": return Mastered(root, "minor") && Prerequisite(root, "Diminished");
                case "m7b5": case "dim7": return Mastered(root, "dim") && Prerequisite(root, "Sevenths");
                case "maj9": case "maj13": return Mastered(root, "maj7");
                case "m9": case "m11": case "m13": case "mMaj7": return Mastered(root, "m7");
                default: return Mastered(root, "dom7");
            }
        }
        public string UnlockReason(string root, Pattern chord)
        {
            string family = chord.Family;
            string prerequisite = family == "maj7" || family == "dom7" ? "major triad" :
                family == "m7" || family == "dim" ? "minor triad" :
                family == "dim7" || family == "m7b5" ? "diminished triad" :
                family.StartsWith("maj") ? "major 7" : family.StartsWith("m") ? "minor 7" : "dominant 7";
            return "Unlock with " + root + " " + prerequisite + " mastery: 8/10 latest eligible first-attempt answers across 2+ rounds, including 3+ chord-tone and 3+ inversion prompts. " +
                (family == "dom7" ? "Also answer two b7 / Dominant foundation questions correctly. " :
                 family == "dim" ? "Also answer two b5 / Diminished foundation questions correctly. " :
                 family == "dim7" || family == "m7b5" ? "Also answer two b7 vs bb7 / Sevenths foundation questions correctly. " : "") +
                "Mastering a family on three roots unlocks that family across roots. Hints/retries do not earn credit. Earned mastery is never revoked.";
        }
    }
}
