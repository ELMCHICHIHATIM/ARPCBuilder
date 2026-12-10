# AR PC Builder

Three-person university project for learning PC assembly in augmented reality.

## Open the project
1. Clone this repository.
2. In Unity Hub, add the cloned project folder.
3. Open with Unity 6000.6.11f1 and wait for package import.
4. Open Assets/Scenes/ARPCBuilder.unity.

Keep ContentPackages in the project folder. The package manifest references its XR Simulation environment archive.

## Test in the Editor
1. Select DefaultSimulationEnvironment in Window > XR > AR Foundation > XR Environment.
2. Enter Play mode and open the Game tab.
3. Select the cube option and click a detected horizontal surface.
4. Confirm one PC case appears and further placement clicks create no additional cases.
5. Open the three-dot menu and choose Remove All Objects.
6. Close the menu and place the case again.

## Current status
- Placeholder PC case prefab with its origin at the base.
- Placement, one-case limit, and reset tested in Unity XR Simulation.
- Physical Android testing is pending.
- Assembly gameplay and final 3D models are pending.

## Team workflow
- Mobile AR owner maintains the ARPCBuilder scene and integrates contributions.
- 3D asset owner supplies the case, motherboard, parts, and slot positions.
- Gameplay owner develops assembly rules, feedback, progress, and troubleshooting in a separate test scene.
- Agree on part IDs, slot IDs, scale, and orientation before integration.
- Create a separate Git branch for each task.
- Commit Unity .meta files alongside their assets.
