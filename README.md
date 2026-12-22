# Fretwise

A native **C#/XAML UWP** guitar-theory coach for intermediate players. No website,
account, backend, telemetry, audio files or cloud services.

## Build and launch

On Windows 11, install Visual Studio 2022 Build Tools with
`Microsoft.VisualStudio.Workload.UniversalBuildTools` (Windows application/UWP
managed build tools), and Windows SDK 10.0.26100.0. This machine now has those
tools and .NET SDK 9.0.321 installed. UWP uses the Visual Studio **MSBuild**, not
`dotnet build`. The console tests use .NET 9.

In PowerShell, from `C:\NuevoGit\guitar-coach`:

```powershell
.\build.ps1
.\deploy.ps1
```

Default target is **ARM64**, matching this machine. Both scripts accept
`-Platform x64` or `-Platform x86` for another Windows host; these other targets
have not been validated. The first restore requires NuGet access. The scripts
do not install system workloads, change security settings, create certificates,
or upload anything.

Enable **Windows Developer Mode** yourself in Settings if registration fails
with `0x80073CFF`. Deployment registers the unsigned development layout for
the current user; it is not a distributable, signed production installer.
Do not double-click the unsigned MSIX expecting retail installation.

Launch **Fretwise** from the Windows Start menu after deployment. Close it before
rebuilding/redeploying. Keep the project/output folder in place: the development
registration refers to `bin\ARM64\Debug\ilc`. The generated MSIX and Microsoft
runtime dependencies are under `AppPackages`. No Microsoft account is needed.

```powershell
# Core checks only, without rebuilding UWP:
dotnet run --project tests\CoreTests.csproj --configuration Release
```

## Practice studio

- **Home:** a starting page with the next unfinished lesson, random lesson
  practice and shortcuts to the tuner, theory lab, quiz and progress.
- **Learn:** a clickable catalog of nine lessons. Each opens its original
  guitar exercise with a worked progression, circle, fretboard or voicing
  diagram, followed by lesson-specific random practice and optional rationale.
- **Theory lab:** selectable circle of fifths, major/relative-minor signatures
  and diatonic triads, fretboard notes/degrees, major/natural-minor and both
  pentatonic scales, arpeggios, chord-symbol key candidates and compact voicings.
- **Voicings:** root/fifth power chords, major/minor triads and inversions,
  string-set and high-fret filters, readable diagrams, sounding notes/degrees,
  bass, omitted tones and movement between positions. CAGED is used as a
  relationship, not a requirement to hold a full six-string shape.
- **Quiz me:** randomized theory and microphone-driven note, interval, scale
  and arpeggio prompts; root/topic/family controls, explanations and retries.
- **Tuner:** standard E2 A2 D3 G3 B3 E4, auto/fixed string target, stable detected
  frequency/note, numeric cents and +/-5-cent in-tune indicator. The visual
  meter clamps at +/-50 cents; the numeric display does not.
- **Progress:** local lesson completion, separate theory/microphone outcomes,
  topic accuracy, review links and root/family mastery.

Hold **Alt** to show navigation access keys. All input controls are reachable
with **Tab**, choices with arrow keys, and buttons with Enter/Space. Navigation
collapses on narrower windows; dense fretboards scroll horizontally.
Page headings, scrolling content and microphone status share one centered,
1120-DIP maximum-width frame on wide windows and stretch together when narrower.
The app's Back button, **Alt+Left / Alt+Right**, browser Back/Forward keys and
mouse **Back / Forward** buttons use the same page history. Lesson examples and
individual random exercises retain their own history entries; Back/Forward
returns to that exercise rather than generating a different prompt. Selector
refreshes do not create duplicate history entries. History is session-local;
saved lesson progress survives restarting the app.

### Worked examples and random lesson practice

Open a lesson to study its original example. **Random practice** stays inside
that lesson and transposes or varies the same task: tonal-center progressions,
circle relationships, single-string intervals, scales, arpeggio comparisons,
triad inversions, dominant resolution, diminished sevenths or unlocked
extensions. Its diagram is available as a hint and appears after a correct
check. The general Quiz section remains separate.

The yellow **Key finder** reference is an inline link that opens the tool with
the lesson's progression prefilled; Back returns to the lesson. Key finder
retains your chord and tonal-center edits while navigating.

Worked lessons also include a **Your turn / answer a check** section beneath
the example. Select a radio-button answer and press **Check answer** to receive
feedback and update the completion count. Selecting an option alone does not
submit it. **Another starting point** brings up the next check in place.
These inline checks exclude the visible worked example's root, retain their
attempt when returning from another page, and share the same grading rules
as separate Random practice. An inline check requires an unlocked root other
than the worked example's root.

There is no immediate "Mark understood" action. A lesson completes after correct
checks on **three distinct starting roots without revealing a hint**. Unhinted
corrections can earn lesson credit, while the first incorrect answer remains
a miss in accuracy statistics. Repeated submissions or more questions on the
same root do not add extra completion credit. Partial credits are saved, and
previously marked completions are preserved.

These are knowledge checks alongside self-guided guitar exercises, not
microphone-verified performance. They do not award chord-family mastery or
bypass extended-chord gates. Extension practice uses only unlocked root/family
combinations; its worked example remains an explicitly labeled preview.

### Action-first interface

Exercises, target notes/formulas and the next action stay visible. Longer lesson
explanations, key relationships, chord-unlock rules and tuning/matching details
open through labeled disclosure buttons, not hover. Disclosures expose
expanded/collapsed state through Windows UI Automation and use native
keyboard-operable controls with at least 44-DIP height.

Short, nonessential tooltips supplement unfamiliar controls; the same help is
available to assistive technology and in the related expandable explanation.
Microphone state, input errors and grading feedback never live in a tooltip.
One labeled microphone button starts and stops listening, with a mic/slashed-mic
icon showing the next action. While access is being requested it offers Cancel;
after cancellation it waits for cleanup before allowing another start.
Revealed quiz hints remain visible during live microphone updates and cannot
retroactively change a recorded first result. Pre-answer hints still exclude
mastery credit. Tuner announcements describe state changes rather than every
frequency frame, with a two-second minimum interval.

This follows [Microsoft's tooltip guidance](https://learn.microsoft.com/en-us/windows/apps/develop/ui/controls/tooltips),
[Nielsen's progressive disclosure](https://www.nngroup.com/articles/progressive-disclosure/)
and the interaction semantics of the [W3C disclosure pattern](https://www.w3.org/WAI/ARIA/apg/patterns/disclosure/),
implemented with native UWP controls rather than HTML ARIA. These design choices
are not a WCAG 2.2 AA conformance claim; assistive-technology and touch checks
remain necessary.

### Practice metronome

A compact metronome lives beside scale/arpeggio and fretboard tools, the
scale/arpeggio/voicing/harmony lessons and their random practice, and microphone
Play prompts. There is no extra navigation destination.

Enter a whole-number tempo from **30 to 240 BPM** (initially **80**), choose
**Audible click** or **Visual only**, then press **Start metronome**. The same
control becomes Stop, or Cancel while audio is opening. The visual count groups
beats in fours; every audible beat is the same short click. There is no rhythm
grading, automatic speed increase or mastery award for running the metronome.
Beat counts change without flashing the screen or announcing every beat.

Tempo and output choice stay in memory while navigating. Playback stops on
every page/selector/prompt navigation, changing output mode, invalid tempo
edits, hiding the app or suspension, and never resumes automatically.
Valid tempo edits while playing affect the next beat interval.
One shared output instance supplies locally generated samples to Windows
AudioGraph; timing uses sample counts rather than UI timer callbacks.
Visual-only timing follows elapsed time and skips missed UI updates.
Device latency and UI refresh still affect perceived synchronization.

**Audible click and microphone capture are mutually exclusive.** Starting the
microphone first cancels/stops Fretwise's click; starting audible output while
microphone access is pending or live is blocked with an explanation. Select
Visual only for silent beat guidance while using microphone prompts.
After audible metronome use, microphone pitch checking also waits for
**300 ms of observed quiet**: mute the strings briefly when asked. No notes
are graded while waiting. This is a conservative handoff, not acoustic echo
cancellation or proof of click rejection in arbitrary rooms. Other audio
sources can still interfere with microphone pitch detection.

The metronome never requests microphone access, records audio or uses a
network service. Audio errors stop playback and are displayed; Visual only
remains an explicit alternative, not a silent fallback.

## Chord progression / unlock rules

Major/minor triads and power chords are available immediately. For each
root/family, mastery is **8 correct in the latest 10 eligible first submissions**,
across at least two rounds, including at least three chord-tone and three
inversion questions. Use both the Chord tones and Inversions topics; a round
rolls after five answered prompts, or start a round explicitly.

Hint/reveal-assisted answers, retries, unrelated theory topics and duplicate
result IDs do not earn mastery. Wrong first answers remain misses even when a
retry succeeds. Earned awards are persisted and never revoked by later misses.
Mastery on three roots generalizes that family's mastery across other roots.
Theory knowledge alone can unlock everything; microphone availability is not
a gate. Microphone performance is tracked separately.

- Major mastery -> maj7; minor mastery -> m7.
- Major mastery plus two correct unhinted **Dominant** b7 foundation answers
  for that root -> dominant 7.
- Minor mastery plus two correct unhinted **Diminished** b5 foundation answers
  -> diminished triad.
- Diminished mastery plus two correct unhinted **Sevenths** b7/bb7 comparison
  answers -> m7b5 and dim7.
- Seventh-family mastery -> its higher extensions.

Covered formulas include maj7/9/13, m7/9/11/13, m(maj7), dominant 7/9/11/13
and b9/#9 examples, diminished triads, half-diminished and fully diminished
sevenths. Notes are spelled by degree, including Bbb for Cdim7's diminished
seventh. Compact extension grips retain selected tones rather than promising
an impossible complete grip. The dominant-11 partial grip intentionally
omits the third and needs harmonic context.

## Microphone privacy and limitations

The microphone capability is declared, but capture starts **only** when Start
microphone is pressed. Allow the Windows microphone prompt for Fretwise.
Permission denial, no input devices, graph failures and capture errors are
shown. The same microphone button stops capture. Navigation, hidden-window and
suspension events stop/dispose the shared stream. It must be restarted
explicitly after returning.

AudioGraph supplies local mono float samples at 16 kHz. A 2048-sample YIN
estimator reports RMS, confidence and pitch over approximately 65-1200 Hz.
Silence, low-level input, clipping and uncertain/noisy buffers do not pass.
Stable tuner readings require three agreeing frames. Playback feedback is
deliberately absent, so the app does not create a microphone/speaker loop.

**All playing quizzes match ordered pitch classes, not exact octaves.**
You can use a comfortable octave/position. Therefore they do **not** prove
ascending register, a particular string, CAGED fingering, technique or
simultaneous chord correctness. Arpeggios/voicings must be picked individually.
There is no polyphonic strummed-chord recognition and no automatic analysis of
a recorded song. Sequence grading requires at least 140 ms of stable pitch
within 40 cents, rejects uncertainty, and requires a different note, release,
or a sufficiently distinct re-attack before counting a held note again.
Mute between repeated notes for best results.

The key finder compares chord tones to major/natural-minor pitch collections
and reports ambiguity, including relative keys. Its tonal-center clue breaks
ties; it is not an authoritative harmonic analysis of borrowed chords,
harmonic minor, modes or modulation.

## Local data

Progress is serialized atomically to the app's local `practice.json` in
`ApplicationData.Current.LocalFolder` (the current user's Windows app data).
It stores lesson IDs, first-submission quiz outcomes, source, topic,
root/family, hint flags, rounds and earned mastery; **never audio**. Corrupt
progress is reported and left intact with saving disabled. Lesson completion
credits are saved separately from first-submission quiz accuracy; older saves
without that field are migrated without discarding previous completions.
Save failures are reported rather than silently pretending to persist.

## Validation scope

Automated core checks cover key/chord spelling and inference, voicing pitch
content/span/bass, randomized question answer shapes, synthetic clean/harmonic
tones across the guitar range, detuning, silence/DC/noise, ordered/repeated-note
grading and mastery exclusions, root generalization and permanent unlocks.
They also cover responsive control-slot layout and throttled status
announcements, including repeated frames and restarting a listening session.
Lesson checks cover exact worked-example positions, randomized playable routes,
unambiguous answer choices, extension gates, three-root completion, hint and
duplicate exclusions, unhinted corrections, persistence and older-save
migration. History checks cover both directions, specific practice routes,
root boundaries, duplicate refreshes and branching after Back.
These checks do **not** establish real guitar/microphone end-to-end accuracy.
Hardware, room noise, attacks and octave errors need hands-on guitar testing.
Build and runtime observations for this delivery are in `VALIDATION.md`.
