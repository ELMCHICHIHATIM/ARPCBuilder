# Integration and test guide

## What changed

The active scene uses **PC_Case_Real**. The front faces the player at placement and the case stays open. The enclosure has a 34 by 40 cm footprint before trim. Its floor is 6 mm above the desk on feet. The board origin is 20 mm above the desk and 60 mm toward the rear. The PSU is in a separate front bay. Its rear edge is at +83 mm on Z, leaving 21 mm from the motherboard edge at +62 mm. Front cooling and side vents are visual details. The six new meshes add 17,492 triangles across the assembled model.

Use the prefab's **Case_Enclosure** and **AR_PC_Builder** siblings as the layout reference. The six decorative enclosure colliders are disabled to preserve screen-ray access. The old shell, duplicate chips and original loose visuals remain disabled. The original FBX and legacy PC_Case prefab remain available.

## Wiring and rules

- **Object Spawner** uses prefab index 0 and spawns as children. The trigger requires a horizontal upward plane. Its event calls `ArAssemblyController.PlaceCase`. The first successful placement disables the trigger. Failed attempts allow retry.
- **Assembly HUD** references the controller and greeting. The screen-space ray blocks interaction through the UI. The control panel accounts for the phone's safe area. The template's placement-only flag applies in the assembly scene. The options menu's lesson hint uses `AssemblyHud.ShowHint`.
- **Reset** and **Build again** invoke the template Remove Objects button. Its events remove spawned children, re-enable the trigger and clear the controller's session. The controller also recovers when a case is destroyed externally.
- One **InstallationSlot** per row below uses a BoxCollider and an XR Simple Interactable. Runtime instances snap into Model anchor with local position zero and identity rotation. Part colliders are disabled. The slot remains tappable after fitting. Only the scripted slot participates in gameplay, even if a mesh has the same name.

| Component ID | Slot ID | Parent | Prefab |
| --- | --- | --- | --- |
| ram | slot_dimm | RAM_Snap_Target | RAM_Part |
| gpu | slot_pcie_x16 | GPU_Snap_Target | GPU_Part |
| ssd_m2 | slot_m2 | M2_Snap_Target | SSD_Part |

`GameplaySession.IsComplete` means three parts are fitted. `Stage == LessonStage.Passed` means the startup retest passed. Wrong and occupied targets keep the selection during assembly. A correct diagnosis exposes the tilted module. The DRAM indicator is red during the fault, off after simulated disconnection, and green after success.

## Acceptance checklist

1. In **Window > General > Test Runner**, run the **GameplaySessionTests** Edit Mode suite (21 cases). Run **AssemblySceneTests** in Play Mode (one test with three placement/reset cycles). Record results from this revision. The scene test invokes events directly.
2. For desktop input select **DefaultSimulationEnvironment** under **Window > XR > AR Foundation > XR Environment**. Enable **Window > Analysis > Input Debugger > Options > Simulate Touch Input From Mouse or Pen**. In Game view choose Continue, look toward the floor with the right mouse button and click a detected patch.
3. Confirm one case appears, front toward the camera. Check the PSU clears the board, the mounting rails and fans are visible, and no part appears in advance. The marker nearest the front fans is the GPU target. A second surface tap must leave one case. Tap a slot without a selection to check the prompt.
4. Fit RAM. Pick GPU, tap the empty M.2 target and then the occupied RAM target. Both mistakes should leave the GPU selected at 1/3. Tap PCIe, then fit the SSD. Verify progress and visible models at 3/3.
5. Tap **Power on**. Choose GPU or SSD first and check the explanation. Choose RAM, then try removing it before disconnecting power. It must stay in place. Choose **Shut down & unplug**. Tap the raised RAM to remove it. Confirm 2/3, a green marker, and unchanged GPU and SSD. Tap the green slot, confirm 3/3, and choose **Reconnect & test**. Expect **Startup passed**.
6. Reset during assembly, while the RAM is removed, and after success. Repeat with **Remove All Objects**. All cases should allow a fresh placement. Check that tapping a control over a slot never installs a part.
7. On iPhone, test readability above the home indicator, AR stability while moving around the case, and slot accuracy from above. Toggle Visualize Surfaces if the dots obscure the demo. Repeat on an ARCore phone when available. If placement fails, record the device, OS, camera permission, whether horizontal planes appear, and any Console or device logs. Camera video alone does not confirm plane detection.

## Next iPhone build

The existing workflow and previous release are unchanged. Re-running the previous job uses the previous export. After the checks above, create a fresh export.

1. In the iOS build profile verify that ARPCBuilder is first, Apple ARKit is enabled, camera permission text is present and Project Validation has no unresolved errors. Choose **Build** into a fresh folder such as `Builds/v2/iOS`. Keep the final folder name iOS for the workflow.
2. From the project root in PowerShell, package the new export.

```powershell
if (-not (Test-Path 'Builds/v2/iOS/Unity-iPhone.xcodeproj/project.pbxproj')) {
    throw 'The new Unity iOS export is missing.'
}
tar.exe -czf Builds/v2/iOS-Export.tar.gz -C Builds/v2 iOS
if ($LASTEXITCODE -ne 0) { throw 'Archive creation failed.' }
Get-Item Builds/v2/iOS-Export.tar.gz
```

3. Keep the archive and generated Builds folder out of source control. Review the changes and commit the tested source with its .meta files on the integration branch. Create a new private prerelease on that commit with an unused tag such as `ios-export-002`. Attach the new archive with the exact name `iOS-Export.tar.gz`.
4. After the upload finishes, replace all three occurrences of `ios-export-001` in `.github/workflows/build-ios.yml` with the new tag. Review the change before pushing. The existing workflow runs when its file changes on `integration/ar-gameplay-models`. Check the included compute allowance first and retain the zero paid-spend limit.
5. On success, use the newly attached IPA from the new release with the existing AltStore setup. Repeat the phone checks. For Android use the existing ARCore configuration and verify the enabled build scene on the device.

## Short demo

Show a real desk, place the case and walk around it. Demonstrate one incorrect slot, complete all three installs, and run the startup test. Explain how the DRAM warning guided the diagnosis. Disconnect simulated power, remove and reseat the RAM, show the passing result, and reset.
