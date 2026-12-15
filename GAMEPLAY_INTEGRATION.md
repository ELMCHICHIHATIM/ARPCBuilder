# AR PC Builder gameplay integration

Open `Assets/Scenes/ARPCBuilder.unity` in Unity **6000.6.11f1**. This is the enabled build scene on [feature/gameplay](https://github.com/ELMCHICHIHATIM/ARPCBuilder/tree/feature/gameplay). Gameplay runs under the existing AR Mobile Template and uses the scene's screen-space XR ray, UI canvas and event system.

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
5. **UI / Assembly HUD** references the controller and the template **Greeting Prompt**. The card is hidden during the greeting. The HUD is the first child in the UI canvas so later template controls draw above it. It uses the canvas's Graphic Raycaster and the scene's XR UI input module. **Coaching UI** passes pointer input through. The generic **Create Button** and **Delete Button** are hidden and cannot intercept input or remove gameplay slots.

## Case prefab and final models

- Keep the case root at its base and retain one active `InstallationSlot` for each ID in the table. Each slot needs a tap-sized `BoxCollider` and its own child **Model anchor**. The script adds an **XR Simple Interactable** at runtime if the slot does not already have one.
- The current case is a solid template placeholder. The three colored pads are mounted on its camera-facing +Z side. The case material uses the tracked template ObjectMaterial asset.
- Put the final markers and colliders on the relevant motherboard positions. Assign a visual-only component prefab to **Model Prefab** for each slot. Its instance is parented to the anchor with local position zero and local rotation identity, using the prefab's authored scale. Adjust the anchor transform for placement and orientation, and adjust the model prefab scale if required. Component visual colliders are disabled so the slot remains tappable.
- An empty **Model Prefab** uses a colored cube sized by **Placeholder Size**. **Marker** provides the empty-slot renderer and the placeholder material. Use a tintable material with a Base Color or Color property for the placeholder.

## Verification

1. Select **DefaultSimulationEnvironment** under **Window > XR > AR Foundation > XR Environment**. Open the AR scene and enter Play Mode. Click **Continue**. For desktop mouse input in the Game view, enable **Window > Analysis > Input Debugger > Options > Simulate Touch Input From Mouse or Pen**. In the Game view, hold the right mouse button and look down at the floor. Wait for a dotted horizontal patch, then left-click it above the HUD to place the case. Turn toward the case to bring the three colored slots into view.
2. Check that the HUD shows `0/3` and its part buttons are disabled before placement. After placement, tap a slot without selecting a component and check the feedback. Confirm a tap elsewhere on a plane creates no second case.
3. Select RAM and tap the green DIMM slot. Select GPU, first tap the empty amber M.2 slot to check the wrong-slot message, then tap the occupied green slot to check the occupied-slot message. Tap the blue PCIe slot to install the GPU. Finish with M.2 SSD in the amber slot. Confirm that each correct install shows one part and increments the count, and that completion appears at `3/3`.
4. Reset from the HUD during a partial assembly and from **Remove All Objects** after completion. Place a fresh case each time and inspect the Hierarchy for a single case, exactly one visual per installed part and visuals parented to their model anchors. Check that pressing a HUD control above a slot never installs a part.
5. In **Window > General > Test Runner**, run the Edit Mode `GameplaySessionTests` and Play Mode `AssemblySceneTests`. The Play Mode test invokes the scene's placement event, buttons and XR select event directly. Use XR Simulation for the physical-style pointer path, plane detection, UI occlusion and layout checks.

Unity 6000.6.11f1 compiled the project. Unity Test Runner passed 12 Edit Mode cases and one Play Mode scene test covering three placement/reset cycles. Desktop XR Simulation verified the welcome flow, tracked-plane placement, the one-case limit, real HUD and slot input, wrong and occupied slot feedback, visible installation of all three placeholders, 3/3 completion, reset and a fresh assembly. An Android device was unavailable over ADB, so physical-device testing remains pending. The 3D teammate owns the final assets and anchor alignment. The AR teammate owns device tracking verification and the Android build.
