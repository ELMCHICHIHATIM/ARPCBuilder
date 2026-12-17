using System;
using System.Linq;
using ArPcBuilder.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArPcBuilder.Editor
{
    // Read-only check. No scene edits, asset reimports or builds.
    internal static class ARPCBuilderCheck
    {
        private const string ScenePath = "Assets/Scenes/ARPCBuilder.unity";

        [MenuItem("Tools/AR PC Builder/Check project")]
        private static void Check()
        {
            try
            {
                Require(!EditorApplication.isPlayingOrWillChangePlaymode, "Exit Play Mode and run the check again.");
                var scene = SceneManager.GetActiveScene();
                Require(scene.path == ScenePath, "Open " + ScenePath + " first.");
                var first = EditorBuildSettings.scenes.FirstOrDefault(item => item.enabled);
                Require(first != null && first.path == ScenePath, "Enable ARPCBuilder as the first scene in Build Profiles.");
                var controller = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<ArAssemblyController>(true)).Single();
                var hud = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<AssemblyHud>(true)).Single();
                Require(Reference(hud, "assembly") == controller && Reference(hud, "greetingPrompt") != null,
                    "Check Assembly HUD references.");
                Require(Reference(controller, "removeObjectsButton") != null, "Assign the Remove Objects button.");

                var pc = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PC_Case_Real.prefab");
                Require(pc != null, "Could not import PC_Case_Real.");
                var spawner = controller.GetComponents<MonoBehaviour>()
                    .FirstOrDefault(item => item != null && item.GetType().Name == "ObjectSpawner");
                Require(spawner != null, "Object Spawner is missing.");
                var index = new SerializedObject(controller).FindProperty("casePrefabIndex").intValue;
                var prefabs = new SerializedObject(spawner).FindProperty("m_ObjectPrefabs");
                Require(index >= 0 && index < prefabs.arraySize &&
                    prefabs.GetArrayElementAtIndex(index).objectReferenceValue == pc, "Check the case prefab on Object Spawner.");
                CheckMeshes(pc, 3);
                var slots = pc.GetComponentsInChildren<InstallationSlot>(true).ToDictionary(x => x.SlotId);
                Require(slots.Count == 3, "The case should contain exactly three installation slots.");
                var lesson = new GameplaySession();
                void Part(string id, string target, string prefab)
                {
                    var slot = slots[target];
                    var hit = slot.GetComponent<BoxCollider>();
                    Require(slot.enabled && hit != null && hit.enabled && slot.ModelAnchor != null &&
                        slot.ModelAnchor.IsChildOf(slot.transform) && Reference(slot, "marker") != null, "Check " + target);
                    for (var parent = slot.transform; parent != null; parent = parent.parent)
                        Require(parent.gameObject.activeSelf, parent.name + " is disabled.");
                    var part = Reference(slot, "modelPrefab") as GameObject;
                    Require(part != null && part.name == prefab, "Expected " + prefab + " on " + target);
                    CheckMeshes(part, 1);
                    lesson.SelectComponent(id);
                    Require(lesson.InstallComponent(target).Outcome == GameplayOutcome.Installed, "Could not install " + id);
                }
                Part(GameplaySession.Ram, GameplaySession.DimmSlot, "RAM_Part");
                Part(GameplaySession.Ssd, GameplaySession.M2Slot, "SSD_Part");
                Part(GameplaySession.Gpu, GameplaySession.PcieSlot, "GPU_Part");
                Require(lesson.PowerAction().Outcome == GameplayOutcome.StartupFault, "Missing simulated fault.");
                lesson.SelectComponent(GameplaySession.Ram);
                lesson.PowerAction();
                lesson.InstallComponent(GameplaySession.DimmSlot);
                Require(lesson.Progress == 2, "RAM should be removed.");
                lesson.InstallComponent(GameplaySession.DimmSlot);
                lesson.PowerAction();
                Require(lesson.Stage == LessonStage.Passed && lesson.IsComplete, "Startup retest failed.");
                lesson.ResetSession();
                Require(lesson.Progress == 0 && lesson.Stage == LessonStage.Assemble, "Reset failed.");
                EditorUtility.DisplayDialog("AR PC Builder", "Project check passed. Scene, models, slots and lesson rules are ready for Play Mode testing.", "OK");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorUtility.DisplayDialog("AR PC Builder", "Check failed. " + error.Message + "\nSee the Console for details.", "OK");
            }
        }

        private static UnityEngine.Object Reference(UnityEngine.Object owner, string field) =>
            new SerializedObject(owner).FindProperty(field).objectReferenceValue;

        private static void CheckMeshes(GameObject prefab, int expected)
        {
            var count = 0;
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.StartsWith("Studio ", StringComparison.Ordinal)) continue;
                count++;
                var mesh = filter.sharedMesh;
                Require(mesh != null && mesh.vertexCount > 0 && mesh.bounds.size.sqrMagnitude > 0,
                    "Mesh missing or empty on " + filter.name);
                var materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
                Require(materials.Length == mesh.subMeshCount && materials.All(m => m != null && m.shader != null),
                    "Check materials on " + filter.name);
                for (int i = 0; i < mesh.subMeshCount; i++)
                    Require(mesh.GetIndexCount(i) > 0, "Empty submesh on " + filter.name);
            }
            Require(count == expected, "Expected " + expected + " detail meshes on " + prefab.name);
        }

        private static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
    }
}
