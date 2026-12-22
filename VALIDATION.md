# Validation record

## Environment and completed checks

- Windows 11 ARM64; Windows SDK 10.0.26100.0.
- Visual Studio Build Tools 2022 17.14.47, MSBuild 17.14.60.
- Installed the managed UWP build workload with user approval; installer exit 0.
- .NET SDK 9.0.321 for console regression checks.
- Built genuine UWP C#/XAML and .NET Native ARM64 output, including an unsigned
  development MSIX. Build output is not a WPF or web substitute.
- Registered the local development package successfully; Windows package
  status reported `Ok`. Developer Mode was enabled manually by the user after
  the automated security-setting change was denied. No denied setting change
  was retried.

Run `.\build.ps1` for the current source and core-check result. The test runner
throws and exits nonzero on any failed assertion.

## Contextual metronome

The metronome passed both isolated and normal ARM64 .NET Native builds,
MSIX packaging and **19,652 core checks**. Added checks cover integer BPM
validation (30-240), bounded eight-millisecond click samples, sample-count
timing across variable audio quantum sizes and fractional beat periods,
silence between clicks, stop/restart and tempo-change boundaries, delayed
visual updates, pending-start cancellation, retained tempo without automatic
resume, audible/microphone exclusion, explicit failure state and requiring
300 ms of observed quiet before microphone pitch checking after click use.
Existing lesson, mastery and pitch-grading regressions remain passing.

The first normal build hit `ILC3004`: a background GuitarCoach process held
the installed native output despite having no targetable app window.
Computer Use launch was separately declined, so it was not retried or
bypassed with shell UI controls. The user then confirmed closing the process
manually; the subsequent normal build passed. With explicit user approval,
`deploy.ps1` registered the update successfully. `Get-AppxPackage` reported
`Status: Ok` at `bin\ARM64\Debug\ilc`.
Restore again emitted `NU1900` because NuGet vulnerability data was unavailable;
this is not a successful vulnerability audit.

No interactive metronome controls, audible playback, speaker timing,
minimize/suspend cleanup or click-to-microphone handoff have been verified
on hardware. No new runtime screenshot was captured. Automated sample and
state tests do not establish acoustic playback accuracy or echo rejection.
The implementation prevents simultaneous audible metronome output and
microphone capture; visual-only guidance is permitted with the microphone.

README instructions were saved during the earlier documentation patch, but
the VALIDATION update was denied. This entry was added only after the user
subsequently gave explicit approval to update this log. That approval does
not authorize retrying the separately declined Computer Use launch.

## Maximized window alignment

Reproduced the reported defect in the running, maximized Learn page: the
lesson list was pushed right and clipped while the heading and microphone
status used the full page width. Moved the 1120-DIP width limit from the
ScrollViewer's child to the shared page Grid, explicitly stretched scrolling
content and removed its asymmetric right margin.

The normal ARM64 .NET Native build, MSIX packaging and **5,202 core checks**
passed. With fresh user approval the update was registered and launched.
Actual screenshots confirmed a centered, aligned heading/content/status
column on maximized Home, Learn, Quiz me, Progress, Theory lab and Tuner.
Learn and Tuner were also inspected after restoring the window; content
stretched to the smaller viewport without the wide-window offset.
The native PageScroll viewport measured 2240 physical pixels wide maximized
and 1868 restored at this display's scale. No answers were submitted and
the microphone remained off.

Session captures `fretwise-maximized-before.jpg` and
`fretwise-maximized-after.jpg` show the same maximized Learn page before and
after the fix. `fretwise-restored-after.jpg` records restored Learn.
This verifies the reported window states, not every possible window size,
text-scale setting, touch device or assistive technology.

## Linked lesson tools and explicit answer checks

The follow-up passed the normal ARM64 .NET Native build, MSIX packaging and
**5,202 core checks**, then was registered and launched with explicit user
approval. New checks cover Key finder candidates from generated lesson
progressions, excluding the visible worked root from inline checks, changing
roots between checks and handling a single unlocked extension root.
Existing three-root completion, hints, retries, duplicates and migration
regressions remain passing.
The installed package reports `Status: Ok` at `bin\ARM64\Debug\ilc`.

Computer Use clicked the inline Key finder hyperlink in the yellow lesson
text. The tool opened with `Am F C G`; Find candidate keys returned C major
and A minor as the fully matching candidates. Back returned to the lesson
with its same F# inline exercise. The underlined link, inline Your turn
heading and new prompt were visible in the actual app.

In the shared answer form on Random practice, Check answer was initially
disabled. Selecting a radio-button answer enabled it without changing the
0/3 count or producing grading feedback. No answer was submitted, no lesson
credit was awarded and the microphone remained off. Grading and persistence
were covered by the core checks, not by submitting results into the user's
profile. Automation did not establish scrolling to the complete inline
form: its scroll action produced no visible movement and a targeted
Ctrl+End dispatch had no safe input path. Full inline scrolling and keyboard
operation remain manual acceptance checks.
The app was left on the worked lesson without submitting an answer.
Actual captures are saved in the session files as
`fretwise-key-finder-link.jpg` and `fretwise-answer-check.jpg`; the latter
shows answer selection enabling Check answer, not a submitted or graded result.

## Home, contextual lessons and navigation history

The Home/lesson update passed both isolated and normal ARM64 .NET Native
builds, MSIX packaging and **5,161 core checks**. After explicit user approval,
the final update was registered and launched. Windows reports package status
`Ok` at `bin\ARM64\Debug\ilc`.

Computer Use observed the new Home screen, opened its next lesson, and opened
the clickable lesson catalog with Alt+L while already inside a lesson.
The interval lesson rendered C, E and G on G-string frets 5, 9 and 12,
matching its written example. Its Random practice stayed inside that lesson
and generated Db at fret 6, then Eb at fret 8. The on-screen Back control
returned to the original Db prompt; Alt+Right returned to the same Eb prompt,
and Alt+Left restored Db, including the original answer choices.
No practice answer was submitted, no lesson credit was awarded, and the
microphone remained off during this inspection.

The final navigation handler responds to native item invocation, including
reopening Learn from a lesson when Learn is already the selected section.
Automation's row-selection click did not invoke that navigation item;
Alt+L did. One batched keyboard dispatch could not find a safe input path;
subsequent separate Back/Forward dispatches succeeded as described above.
These observations do not establish complete assistive-technology operation.

Actual Home, worked-fretboard and random-practice captures are preserved in
the session files as `fretwise-home.jpg`, `fretwise-lesson-example.jpg` and
`fretwise-lesson-random-practice.jpg`.

New checks exercise the original C-E-G G-string frets, the A-minor-pentatonic
ascending route, the three original C-triad inversions, randomized routes and
their sounding pitches, unique lesson answers, extension unlocks, distinct-root
completion, hints, duplicates, unhinted retries with preserved first-answer
accuracy, saved credits and migration from the old progress JSON shape.
Back/forward checks cover specific random-exercise routes, root boundaries,
duplicate-page suppression and discarding a forward branch after new navigation.

Mouse Back/Forward are handled on native X-button press edges; keyboard
Alt+Left/Right, browser navigation keys, the on-screen Back control and system
Back share the same history. Compilation and core history tests do not alone
prove that a particular physical mouse emits the expected Windows events.

## Previous action-first redesign

The previous action-first redesign passed **normal ARM64 native build and MSIX packaging
passed; 4,288 core/layout/announcement assertions passed.** With fresh user
approval, `deploy.ps1` registered this update; `Get-AppxPackage` reported
`Status: Ok` at `bin\ARM64\Debug\ilc`. Computer Use successfully launched
Fretwise and observed the redesigned Learn screen in both its native
accessibility tree and a screenshot. Exercises and primary recall actions
appeared before collapsed explanations; the old marketing hero was absent.
The accessibility tree exposed disclosure buttons with expanded/collapsed state,
expand/collapse actions and lesson-specific names. Native clicks opened the
first lesson explanation and both opened and closed the mastery explanation.
Revealing a theory hint displayed a separate, persistent explanation and the
mastery-credit warning; no quiz answer was submitted.

The follow-up single microphone control also passed a normal ARM64 build,
MSIX packaging and the same 4,288 checks, then was registered with fresh user
approval. In the actual app the button displayed Start microphone, then Cancel
microphone while access was requested. A Windows microphone permission prompt
was observed in the window inventory; it had closed before the agent could
inspect its controls. The app subsequently reached live capture with changing
input-level readings and silence feedback. The control changed to Stop
microphone with a slashed mic icon. Clicking it restored Start microphone,
reset the input meter to zero and displayed microphone-off/no-live-reading
feedback. The app was left on Tuner with the microphone off.
This verifies the control/capture lifecycle, not guitar pitch accuracy.

Previous button-sizing run: **normal ARM64 native build and MSIX
packaging passed; 4,281 core/layout assertions passed.** An initial default
build was locked by the running app (`ILC3004`); an isolated output build also
passed, then the user closed the app and the normal build succeeded.
Explicit re-registration was initially denied for lack of specific
authorization. After the user switched to interactive mode and expressly
approved registering the update, `deploy.ps1` completed successfully.
`Get-AppxPackage` verified package status `Ok` and the original development
layout at `bin\ARM64\Debug\ilc`. The next launch/visual sizing result has not
been observed.
Restore emitted `NU1900` because NuGet's online
vulnerability-data endpoint was unavailable; cached package restore/build
succeeded. No vulnerability-audit success is claimed.

## Backlog coverage

Source implementation is present for all assigned task IDs:
`app-foundation`, `teaching-mode`, `circle-fifths`, `fretboard-intervals`,
`scales-arpeggios`, `key-identification`, `microphone-pitch`, `guitar-tuner`,
`quiz-mode`, `microphone-grading`, `practice-progress`, `chord-voicings`, and
`extended-chord-mastery`.

The theory, pitch-estimation, sequence-grading and mastery logic has automated
coverage. Launch and the specific interactions above have been observed.
**Real-guitar grading, full accessibility and physical touch remain
unverified.** Those remaining acceptance checks concern hardware and broader
interaction coverage, not missing feature placeholders.
There is no Git repository, branch or pull request.

## Automated coverage

Core regression checks use the same source files compiled into the UWP app:

- All configured major/relative-minor keys and all chord/scale formulas across
  twelve roots, including interval-aware sharp/flat/double-flat spelling.
- Key candidates, relative-key ambiguity, a tonal-center tie-breaker, dominant
  progression and unsupported chord input.
- Compact voicing pitches, four-fret span, bass inversion and availability for
  every configured root/family; chord-tone-only partial grips.
- Four unique randomized theory options with exactly one answer; unrelated
  topics cannot accidentally earn chord mastery.
- Natural-width control slots, narrow-window wrapping, exact-fit rows and
  mixed-height controls; long Theory labels do not inherit the first
  button's narrower slot. This tests the shared layout algorithm, not a
  rendered-window screenshot.
- Announcement gating: immediate first state, suppression of repeated frames,
  rate-limiting rapid changes, delayed announcement of a still-current state,
  and reset for a new listening session.
- Synthetic pure and harmonic-rich tones, approximately 65-1047 Hz, with
  less-than-eight-cent error; detuned tones within three cents of the expected
  deviation; silence, quiet audio, DC offset, DC-only input and seeded noise.
- Ordered note sequences, wrong notes, exact-octave versus pitch-class rules,
  held-note rejection, release re-arming, transients, interrupted observation,
  uncertainty and out-of-tune rejection.
- Mastery thresholds, hint/retry/duplicate exclusions, inversion evidence,
  permanent awards, three-root family generalization, prerequisite questions,
  extension gates, separate microphone evidence and serialization round-trip.

## Runtime verification still required

The user launched an early build and observed a blank window that closed.
Windows reported a UWP XAML startup exception (`0x802B000A`). The application
resource definition was moved to the standard package-root `App.xaml` layout;
explicit error display and local `startup-error.txt` logging were added.
**The user subsequently confirmed successful launch with a screenshot of the
rendered Learn screen**, navigation, lesson content and microphone-off status.
This confirms the startup correction, not the remaining interactive checks.
The user also supplied a Theory lab screenshot showing clipped tab labels;
the content-measured wrapping layout addresses that defect in source.

Earlier Computer Use launch attempts were declined by the separate native
approval; no shell/UI launch bypass was used. Following fresh approval for the
action-first update, Computer Use launch and UI observation succeeded.
An attempted disclosure click was interrupted by detected user input; a fresh
observation showed the user had moved to Tuner. This is not a successful
disclosure-interaction test. Later uninterrupted native clicks verified the
lesson and mastery disclosures as described above. An Enter-key automation
attempt could not find a safe dispatch path; a Space-key attempt reported
delivery but did not establish a disclosure state change. Full keyboard/focus
behavior, Narrator announcements and physical touch remain manual checks,
not established by the accessibility tree or native click results.

The user-provided Learn screenshot has been preserved as session evidence;
it is not an agent-captured screenshot. Agent-captured action-first Learn and
single-control Tuner screenshots are now preserved separately in the session
files as `fretwise-action-first-learn.jpg`, `fretwise-microphone-on.jpg` and
`fretwise-microphone-off.jpg`. No real guitar pitch accuracy,
fully controlled permission-dialog flow, responsive resizing, complete keyboard/focus
operation or application progress persistence has yet been verified interactively
by the agent. The specific navigation shortcuts documented above did work.
Synthetic pitch and serialization tests are not claims of hardware or
end-to-end accuracy.

## Manual acceptance route

1. Close Fretwise, run `.\build.ps1`, then `.\deploy.ps1`.
2. Launch **Fretwise** from Start and check Learn, Theory lab, Quiz me, Tuner and
   Progress. If a startup error appears, its full details are saved in the
   app's local-data folder as `startup-error.txt`.
3. Use Tab/arrow keys and Alt access keys. Resize the window and check that
   navigation collapses and fretboard diagrams remain scrollable.
   Open and close lesson explanations using pointer and Enter/Space; check that
   expanded/collapsed state and important status changes are announced.
   Essential exercises, errors and microphone state must remain visible with
   all explanations collapsed. Test optional tooltips with mouse/focus and
   use the corresponding disclosure without hover on touch.
4. In Theory lab compare C/G/A-minor, inspect triad basses and high-fret grips,
   and try `Am F C G` with and without A as the center clue.
5. Answer a quiz incorrectly, retry, reveal a hint, and verify only the first
   submission counts in accuracy. From Home open a lesson, check its worked
   diagram, then use Random practice without leaving the lesson. Complete
   checks on three different roots without revealing a hint; close/reopen and
   check completion and partial-credit persistence. Worked lessons also have
   an inline Your turn section with a different starting root: select a radio
   option, confirm selection alone records nothing, then press Check answer.
   The Key finder link in the yellow text must open with the lesson's chords;
   Back must return to the same inline exercise. A wrong answer followed
   by an unhinted correction may earn lesson credit, but its original accuracy
   result must remain a miss. Revealed solutions must not earn new credit.
   Try Back and Forward through two different practice prompts and the worked
   example using mouse buttons and Alt+Left/Right; prompts must not reroll.
6. Explicitly start the microphone, allow permission, pluck one standard-tuned
   string, and compare the tuner to a trusted physical tuner. Check silence,
   other strings ringing, background sound and a disconnected input device.
7. Try play prompts, holding a note through repeated analysis frames and
   releasing/muting before a repeated pitch. Verify ordered-note feedback.
   Reveal a hint and confirm it remains visible while pitch feedback updates.
8. Stop the microphone, navigate, hide the app or suspend it, and confirm the
   Windows microphone-use indicator stops. It should not resume on its own.

Do not treat this development build as performance-validated, WCAG 2.2 AA
conformant or production ready until the remaining checks are completed.
