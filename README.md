# AR PC Builder

An educational augmented reality application for learning desktop PC assembly and basic hardware troubleshooting on iPhone.

Place a virtual PC on a real desk, install three components, then diagnose and repair a simulated startup fault. The open case makes the motherboard and component slots visible throughout the lesson.

## Final delivery (V2)

The project targets **iOS** for the university demonstration. The team integrated the AR scene, gameplay and 3D assets in `integration/ar-gameplay-models`. The tested iPhone build is associated with [ios-export-002](https://github.com/ELMCHICHIHATIM/ARPCBuilder/releases/tag/ios-export-002), whose source snapshot is commit `89590fd`.

- Test device: iPhone 13 (iOS 18).
- Development environment: Unity 6000.6.11f1 on Windows.
- AR Foundation and Apple ARKit XR Plug-in: 6.6.2.
- XR Interaction Toolkit: 3.6.1.
- Rendering: Universal Render Pipeline.
- Deployment: Unity iOS export, GitHub Actions macOS build and AltStore Classic installation.

The release contains a Unity Xcode project export and the IPA produced by the cloud build. The IPA requires signing for installation. Access to the private repository and the appropriate device installation setup is required. The project is demonstrated through sideloading, without an App Store publication.

## Use the application

1. Open AR PC Builder and select **Continue**.
2. Move the phone slowly over a well-lit, textured horizontal surface until it is detected.
3. Tap the surface to place one PC case.
4. Choose a component and tap its matching slot. The target brightens and the interface explains incorrect or occupied slots.

| Component | Target | Function |
| --- | --- | --- |
| RAM | Green DIMM slot near the rear ports | Working memory |
| GPU | Blue PCIe x16 slot near the front fans | Graphics processing |
| M.2 SSD | Amber M.2 slot beside the CPU cooler | Persistent storage |

5. At 3/3 installed, select **Power on**. The startup simulation presents a DRAM fault.
6. Identify RAM, choose **Shut down & unplug**, remove the loose module, and reseat it in the highlighted DIMM slot.
7. Choose **Reconnect & test**. The lesson displays **Startup passed** when the repair is complete.
8. Use **Reset** or **Build again** to repeat the exercise.

The options menu offers a lesson hint and surface visualization controls.

## Open the source project

Clone the repository and open it in Unity Hub with Unity **6000.6.11f1**. Install iOS Build Support in Unity Hub for new iPhone exports.

Keep `Assets`, `Packages`, `ProjectSettings` and `ContentPackages` together at the project root. The package manifest references `ContentPackages/com.unity.xr-content.xr-sim-environments-2.1.1.tgz` for the editor simulation environment.

Open `Assets/Scenes/ARPCBuilder.unity` and wait for package import. In Edit Mode, select **Tools > AR PC Builder > Check project** to validate the scene, slot references, model assets and lesson logic. For the full editor and device test procedure, see [GAMEPLAY_INTEGRATION.md](GAMEPLAY_INTEGRATION.md).

## Project structure

| Location | Responsibility |
| --- | --- |
| `Assets/Scenes/ARPCBuilder.unity` | AR session, XR Origin, placement and UI |
| `Assets/Gameplay/GameplaySession.cs` | Assembly rules and troubleshooting progression |
| `Assets/Gameplay/ArAssemblyController.cs` | Placement, interaction events and reset |
| `Assets/Gameplay/InstallationSlot.cs` | Slot targets, model placement and DRAM indicator |
| `Assets/Gameplay/AssemblyHud.cs` | Mobile controls, progress and feedback |
| `Assets/Prefabs/PC_Case_Real.prefab` | PC enclosure, motherboard and installation targets |
| `Assets/Prefabs/*_Part.prefab` | Models for the three installable parts |
| `Assets/Gameplay/Tests` | Edit Mode and Play Mode tests |
| `Assets/Editor/ARPCBuilderCheck.cs` | Read-only Unity project validation |
| `.github/workflows/build-ios.yml` | Remote Xcode compilation and IPA packaging |

## Verification

The V2 Unity import and project check passed. The team reported passing the 21 Edit Mode cases, the Play Mode scene test, the seven-section editor acceptance checklist and the final real-device iPhone test on December 17, 2026. The V2 iOS build and AltStore installation also succeeded.

These are recorded team test results for the demonstrated device and build. Raw test reports, performance measurements and wider device compatibility results are not included. The Play Mode scene test invokes placement, button and XR selection events directly. Manual simulation and physical device tests exercise the actual input path.

Android packages and settings remain available in the repository for possible future work, but Android is outside the final delivery scope and has no completed physical-device acceptance test.

## Scope and credits

This is a three-person university project. The team contributed AR integration, original 3D models and gameplay. The V2 refinements were developed with AI assistance, integrated and tested by the team.

The original model is in `Assets/Models/AR_PC_Builder.fbx`. Additional frame, cooling, board and hardware details use six `Studio*.asset` meshes and nine URP materials. Existing Unity template and sample assets are retained with their package licenses and notices.

The PC is a simplified teaching model. CPU, cooler, PSU, fans, front controls and ports are visual context, while RAM, GPU and SSD are installable. The power controls and DRAM fault are simulated. The application does not diagnose or control real hardware.

For a short recording and live presentation sequence, see [DEMO_GUIDE.md](DEMO_GUIDE.md).
