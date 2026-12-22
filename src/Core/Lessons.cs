namespace GuitarCoach.Core
{
    public sealed class Lesson
    {
        public string Topic, Title, Body, Exercise;
        public Lesson(string topic, string title, string body, string exercise) { Topic = topic; Title = title; Body = body; Exercise = exercise; }
    }
    public static class Lessons
    {
        public static readonly Lesson[] All =
        {
            new Lesson("Keys", "01 / Hear a home, not just a collection of chords",
                "A key combines a pitch collection with a tonal center. C major and A minor share notes, but not a home. C-G-Am-F may feel like C; Am-F-C-G may feel like A minor. The final chord is a clue, not proof. In minor, an E major or E7 chord can borrow G# from harmonic minor to pull toward Am.",
                "Play Am-F-C-G, then pause on Am. Repeat and pause on C. Hum the note that feels resolved. Enter those chords in Key finder and compare both candidates."),
            new Lesson("Circle", "02 / Make the circle work for you",
                "Clockwise moves by perfect fifths: C-G-D-A-E-B-F#. Each adds a sharp. Counterclockwise adds flats. Adjacent major keys share six of seven notes; C and G differ only by F/F#. A relative minor shares a signature, while a parallel minor shares a root (C major versus C minor).",
                "Choose G major in the circle. Name its one sharp, relative minor (E minor), IV chord (C) and V chord (D). Move to D and find the one new sharp."),
            new Lesson("Intervals", "03 / Find the sound between the notes",
                "An interval measures distance from a root. A major third is four semitones, a minor third three, and a perfect fifth seven. One fret is one semitone. Most adjacent strings are a fourth apart; G to B is a major third, so a familiar shape shifts one fret there.",
                "On the G string play C at fret 5, E at fret 9 and G at fret 12. Sing root-third-fifth, then find the same pitch classes on the B and high-E strings."),
            new Lesson("Scales", "04 / Build scales instead of collecting boxes",
                "Major: 1 2 3 4 5 6 7 (whole-whole-half-whole-whole-whole-half). Natural minor: 1 2 b3 4 5 b6 b7. Major pentatonic omits 4 and 7; minor pentatonic uses 1 b3 4 5 b7. A box is a location, not the identity of the scale.",
                "Select A minor pentatonic in the fretboard. Find A, C, D, E, G in frets 5-9. Say each degree as you play an ascending octave, starting on low-E fret 5."),
            new Lesson("Arpeggios", "05 / Land on chord tones",
                "A major triad stacks 1-3-5; minor lowers only the third. An arpeggio plays those tones separately. Over C-F-G, target E-A-B (each chord's third) to outline the changes with fewer notes. The seventh introduces a second guide tone: Cmaj7 has B, C7 has Bb.",
                "Play C-E-G-C one note at a time. Then C-E-G-B for Cmaj7. Compare with C-E-G-Bb. Let each note decay or mute it before the next when using the microphone."),
            new Lesson("Voicings", "06 / Small grips, big harmonic choices",
                "A voicing arranges chord tones across registers. Root position has the root in the bass; first inversion the third; second inversion the fifth. A C major triad on G-B-E strings is 5-5-3 (C-E-G). Its first inversion is 9-8-8 (E-G-C). These are fragments related to CAGED shapes, not a requirement to hold a full six-string grip. A power chord uses only root and fifth, so it is neither major nor minor.",
                "Compare those two C grips with 12-13-12 (G-C-E, second inversion). Move a C grip to an F grip nearby and listen to how little individual voices need to move."),
            new Lesson("Dominant", "07 / Guide tones and the dominant sound",
                "Dominant 7 is 1-3-5-b7. In G7, B and F form the tension that resolves naturally to C and E in C major. Do not confuse major 7 (B in Cmaj7) with the minor seventh (Bb in C7). A dominant chord quality can appear on any root, not just the V of the current key.",
                "Say and play G-B-D-F as separate notes; resolve B up to C and F down to E. In the chord quiz, distinguish 7 from maj7 before unlocking extensions."),
            new Lesson("Diminished", "08 / Two very different diminished sevenths",
                "A diminished triad is 1-b3-b5. Half-diminished (m7b5) adds b7; fully diminished (dim7) adds bb7. Bm7b5 is B-D-F-A; Bdim7 is B-D-F-Ab. Cdim7 is C-Eb-Gb-Bbb: the last note sounds like A, but Bbb explains its role as a diminished seventh.",
                "Compare B-D-F-A with B-D-F-Ab individually. Hear the last note move down a semitone. Identify the b5 and distinguish b7 from bb7 in theory prompts."),
            new Lesson("Extensions", "09 / Color without impossible stretches",
                "9, 11 and 13 are 2, 4 and 6 an octave higher in chord formulas. Guitarists commonly omit the fifth and sometimes the root when another instrument supplies it. Preserve the third and seventh to state quality. A natural 11 can clash with a major third; the dominant-11 grip here intentionally omits the third and is context-dependent/suspended in isolation. Major 13 usually omits 11. An altered dominant changes a tension, such as b9 or #9, rather than turning major into minor.",
                "After a family unlocks, compare its seventh and ninth voicings. Name every sounded tone and every omission. Never assume that a partial grip alone establishes the full chord context.")
        };
    }
}
