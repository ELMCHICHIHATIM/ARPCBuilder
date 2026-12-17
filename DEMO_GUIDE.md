# AR PC Builder — iPhone demonstration

## Setup

Use the installed V2 application on the tested iPhone 13. Confirm it opens and that camera access is enabled. Refresh the AltStore installation before the presentation if needed. Prepare a well-lit desk with visible texture and enough space for the complete case. Clean the camera lens.

Record the actual iPhone screen in portrait orientation. Enable microphone audio if narrating live. Hide personal notifications and move the camera slowly. Rehearse the lesson once before recording.

## Suggested two-minute recording

| Time | Action | Explanation |
| --- | --- | --- |
| 0:00–0:15 | Open the application, scan the desk, tap the surface. | “The AR system detects a horizontal surface and places the virtual PC in the real environment.” |
| 0:15–0:30 | Move around the case, showing the motherboard, PSU, cooling fans and front ports. | “The open case exposes the hardware and helps learners identify each part.” |
| 0:30–0:50 | Select RAM, deliberately tap the wrong target, then click the matching DIMM slot. | “The application checks the selected component and provides feedback. RAM belongs in the memory slot.” |
| 0:50–1:05 | Fit GPU and M.2 SSD. Hold on the 3/3 display. | “Each correct installation places a model in its anchor and advances assembly progress.” |
| 1:05–1:20 | Select Power on, choose an incorrect diagnosis, then RAM. | “The simulated DRAM fault teaches the role of working memory and gives feedback on incorrect diagnoses.” |
| 1:20–1:40 | Choose Shut down & unplug, tap the raised RAM to remove it, and tap the green target to reseat it. | “The lesson requires simulated power disconnection before service and guides the learner through reseating the module.” |
| 1:40–1:55 | Select Reconnect & test, hold on Startup passed. | “The simulated startup test confirms that the memory fault has been resolved.” |
| 1:55–2:00 | Select Build again and show the reset. | “The experience can be repeated from a fresh placement.” |

The times are approximate. Prioritize clear visibility of the actual interaction over exact duration. If tracked-surface dots obscure the hardware, use the app's surface visualization control. Save the recording separately from the source repository.

## Explain the team contributions

- AR integration and deployment: Unity scene and XR settings, placement, combining the team's models and gameplay, prefab and slot alignment, Git integration, iPhone build and device verification.
- Gameplay: component-to-slot rules, feedback, progress, reset, and contribution to the assembly lesson.
- 3D modeling: original PC hardware assets and component geometry.
- V2 refinements: AI-assisted implementation of additional geometry, UI and troubleshooting features, followed by team integration and testing.

Each presenter should describe the specific work they performed and acknowledge assistance where appropriate.

## Technical points for questions

The scene uses AR Foundation with Apple ARKit as the iOS provider. The placement trigger calls the assembly controller, which uses ObjectSpawner and prevents repeated placement until reset. Three scripted slot targets use colliders and XR Simple Interactables. Their component identifiers are checked by GameplaySession before a visual is instantiated at a model anchor.

The assembly state and troubleshooting state are separate. Progress 3/3 means the components are fitted, while Startup passed means the simulated diagnosis and repair are finished. The lesson is scripted and does not diagnose a real PC.

The iPhone build uses a two-stage process: Unity generates an Xcode project on Windows, then GitHub Actions compiles and packages the unsigned IPA on macOS. AltStore signs and installs that IPA on the device. The tested delivery uses iOS only.
