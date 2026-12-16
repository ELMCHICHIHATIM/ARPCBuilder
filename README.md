# AR PC Builder

A mobile AR lesson for assembling a small desktop PC and diagnosing a simulated memory fault. Place one open case on a real desk, fit three parts, and use a startup test to check the build.

## Open and check

1. Open the existing project in Unity **6000.6.11f1**. Its root must include `Assets`, `Packages`, `ProjectSettings` and `ContentPackages`. The manifest references the local XR simulation package `ContentPackages/com.unity.xr-content.xr-sim-environments-2.1.1.tgz`.
2. Open **Assets/Scenes/ARPCBuilder.unity**. It is the first enabled build scene. SampleScene is separate.
3. Wait for import to finish. In Edit Mode, run **Tools > AR PC Builder > Check project**. This checks the active scene, model references, six detail meshes and lesson rules. It leaves scene data unchanged.
4. Run the gameplay tests and device checks in [GAMEPLAY_INTEGRATION.md](GAMEPLAY_INTEGRATION.md). A successful project check alone does not verify touch or tracking.

## Try the lesson

Select **Continue** and scan a well-lit, textured desk. Tap a horizontal surface. Look down into the open case, select a part, and tap the brighter slot. Parts can be fitted in any order. The options menu offers a hint for the current step.

| Part | Location | Function |
| --- | --- | --- |
| RAM | Green DIMM slot beside the rear ports | Working memory |
| GPU | Blue PCIe x16 slot near the front fans | Graphics processing |
| M.2 SSD | Amber M.2 slot beside the CPU cooler | Persistent storage |

At **3/3**, select **Power on**. Read the diagnostic clue and choose the suspected part. Follow the instructions to disconnect simulated power, remove and reseat the module, then retry. **Build again** clears the case and starts a new session.

## Scope and credits

The virtual hardware is a simplified teaching model. Installing all three parts is a lesson goal. The exercise demonstrates one possible cause of a memory warning. It does not diagnose a real computer.

The team's original model is in `Assets/Models/AR_PC_Builder.fbx`. The new frame, cooling hardware, board details and part details are original geometry in the six `Studio*.asset` files, with nine URP materials. The PC remains open for access to the slots. The power and USB controls on the front are decorative. Use the on-screen controls for the simulated startup test.

The project uses the Unity AR Mobile template, AR Foundation, ARKit, ARCore, XR Interaction Toolkit samples, Unity UI and the existing TextMesh Pro assets. Keep the included third-party notices and package licenses. Preserve Unity .meta files when moving or committing assets.

## Verification status

The earlier iPhone version demonstrated placement, assembly and reset. This revision needs fresh import, Play Mode and phone checks. Android plane detection and placement still need testing on hardware. The existing iOS workflow targets the earlier export. Follow the release instructions in the integration guide before producing another IPA.
