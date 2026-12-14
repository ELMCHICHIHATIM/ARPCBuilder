# AR PC Builder gameplay integration

Open `Assets/Scenes/ARPCBuilder.unity` in Unity **6000.6.11f1**. This is also the enabled build scene. Gameplay runs under the existing AR Mobile Template and uses the scene's screen-space XR ray, UI canvas and event system.

| Component | Selection ID | Installation slot ID | Placeholder color |
|---|---|---|---|
| RAM | `ram` | `slot_dimm` | Green |
| GPU | `gpu` | `slot_pcie_x16` | Blue |
| M.2 SSD | `ssd_m2` | `slot_m2` | Amber |

## Scripts and public APIs

| Script | Responsibility and contract |
|---|---|
| `GameplaySession.cs` | Applies the prototype's component-to-slot rules. `SelectComponent(string)` and `InstallComponent(string)` return a `GameplayResult`. `ResetSession()` clears state. `Changed(GameplayResult)` fires after each action. Read `SelectedComponent`, `Progress`, `TotalComponents`, `IsComplete` and `IsInstalled(string)` for current state. |
| `ArAssemblyController.cs` | Adapts the session to the AR scene. `PlaceCase(Vector3, Vector3)` delegates to the existing spawner. `SelectComponent(string)` and `InstallComponent(string)` require a placed case and return a `GameplayResult`. `ResetExperience()` invokes the scene's Remove Objects Button. `ClearAssembly()` is the gameplay callback on that button. `Changed(GameplayResult)` reflects session outcomes and placement gating. `CaseChanged()` signals placement or removal. Read `CurrentCase`, `CanAssemble`, `SelectedComponent`, `Progress`, `TotalComponents`, `IsComplete` and `IsInstalled(string)`. |
| `InstallationSlot.cs` | Defines `SlotId`, `ModelAnchor` and `InstalledVisual`. Its `Tapped(InstallationSlot)` event wraps the XR Simple Interactable's `selectEntered` event. It uses the slot collider, creates the component visual once and keeps the collider available for occupied-slot feedback. |
| `AssemblyHud.cs` | Builds RAM, GPU, M.2 SSD and Reset buttons under the existing screen-space canvas. Displays the selection, feedback, installed count and completion. Installed components are disabled in the HUD. |

`GameplayResult` carries `Outcome`, `ComponentId`, `SlotId` and `ExpectedSlotId` when applicable. Outcomes include `Selected`, `Installed`, `WrongSlot`, `AlreadyInstalled`, `SlotOccupied`, `NothingSelected`, `UnknownComponent`, `CaseRequired` and `Reset`. A successful final install sets `IsComplete` before the `Installed` event is raised. Selection clears on a successful install. A wrong or occupied slot keeps it active for retry.

## Scene and Inspector wiring

1. **Object Spawner** holds `ObjectSpawner`, `ARInteractorSpawnTrigger` and `ArAssemblyController`. In the controller, keep **Case Prefab Index** at the index of `PC_Case.prefab` (currently 0). Assign **Remove Objects Button** to the existing menu button. Leave **Spawn As Children** enabled so the template reset can destroy spawned cases.
2. The trigger's **Object Spawn Triggered** event calls `ArAssemblyController.PlaceCase` with the hit position and plane normal. The trigger still requires a horizontal upward-facing AR plane. The controller uses `ObjectSpawner.TrySpawnObject` and captures the instance via `objectSpawned`. It disables the trigger after successful spawning and ignores a second placement request while the case exists.
3. Enable **Block Interactions With Screen Space UI** on the scene's screen-space XR ray. The inherited `ARInteractorSpawnTrigger` also checks for UI before placing a case.
4. **Remove Objects Button** still calls `ARTemplateMenuManager.ClearAllObjects` and re-enables the spawn trigger. Its final callback, `ClearAssembly`, removes visual references and subscriptions and resets the session and HUD. Both the template menu and gameplay Reset button use this path.
5. **UI / Assembly HUD** references the controller. It uses the canvas's Graphic Raycaster and the scene's XR UI input module.

## Case prefab and final models

- Keep the case root at its base and retain one active `InstallationSlot` for each ID in the table. Each slot needs a tap-sized `BoxCollider` and its own child **Model anchor**. The script adds an **XR Simple Interactable** at runtime if the slot does not already have one.
- The current case is a solid template placeholder. The three colored pads are mounted on its camera-facing +Z side. The case material uses the tracked template ObjectMaterial asset.
- Put the final markers and colliders on the relevant motherboard positions. Assign a visual-only component prefab to **Model Prefab** for each slot. Its instance is parented to the anchor with local position zero and local rotation identity, using the prefab's authored scale. Adjust the anchor transform for placement and orientation, and adjust the model prefab scale if required. Component visual colliders are disabled so the slot remains tappable.
- An empty **Model Prefab** uses a colored cube sized by **Placeholder Size**. **Marker** provides the empty-slot renderer and the placeholder material. Use a tintable material with a Base Color or Color property for the placeholder.

## Verification

1. Select **DefaultSimulationEnvironment** under **Window > XR > AR Foundation > XR Environment**. Open the AR scene and enter Play Mode. Follow the template coaching prompts, scan a horizontal surface, then place the case within the middle of the view.
2. Check that the HUD shows `0/3` and its part buttons are disabled before placement. After placement, tap a slot without selecting a component and check the feedback. Confirm a tap elsewhere on a plane creates no second case.
3. Select RAM and tap the green DIMM slot. Select GPU, first tap the empty amber M.2 slot to check the wrong-slot message, then tap the occupied green slot to check the occupied-slot message. Tap the blue PCIe slot to install the GPU. Finish with M.2 SSD in the amber slot. Confirm that each correct install shows one part and increments the count, and that completion appears at `3/3`.
4. Reset from the HUD during a partial assembly and from **Remove All Objects** after completion. Place a fresh case each time and inspect the Hierarchy for a single case, exactly one visual per installed part and visuals parented to their model anchors. Check that pressing a HUD control above a slot never installs a part.
5. In **Window > General > Test Runner**, run the Edit Mode `GameplaySessionTests` and Play Mode `AssemblySceneTests`. The Play Mode test invokes the scene's placement event, buttons and XR select event directly. Use XR Simulation for the physical-style pointer path, plane detection, UI occlusion and layout checks.

The 12 rule cases passed in a standalone run using the C# SDK and NUnit framework bundled with the installed Unity version. An offline compile used installed Unity engine, uGUI and NUnit assemblies with stand-ins for XR and Test Runner signatures. The scene and prefab references passed static checks. Unity exited during Licensing Client initialization, so Unity compilation, Test Runner execution and XR Simulation still require verification. An ADB device scan returned no connected devices. Physical Android testing and final models are pending.
