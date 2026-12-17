using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Samples.ARStarterAssets;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace ArPcBuilder.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ObjectSpawner), typeof(ARInteractorSpawnTrigger))]
    public sealed class ArAssemblyController : MonoBehaviour
    {
        [SerializeField] private int casePrefabIndex;
        [SerializeField] private Button removeObjectsButton;

        private readonly GameplaySession session = new();
        private readonly Dictionary<string, InstallationSlot> slots = new();
        private ObjectSpawner spawner;
        private ARInteractorSpawnTrigger spawnTrigger;
        private GameObject currentCase;

        public GameObject CurrentCase => currentCase != null ? currentCase : null;
        public bool CanAssemble => CurrentCase != null && slots.Count == TotalComponents;
        public string SelectedComponent => session.SelectedComponent;
        public int Progress => session.Progress;
        public int TotalComponents => session.TotalComponents;
        public LessonStage Stage => session.Stage;
        public bool IsComplete => session.IsComplete;
        public event Action<GameplayResult> Changed;
        public event Action CaseChanged;

        private void Awake()
        {
            spawner = GetComponent<ObjectSpawner>();
            spawnTrigger = GetComponent<ARInteractorSpawnTrigger>();
        }

        private void OnEnable()
        {
            spawner.objectSpawned += OnObjectSpawned;
            session.Changed += OnSessionChanged;
            foreach (var slot in slots.Values)
                if (slot != null)
                    slot.Tapped += OnSlotTapped;
        }

        private void OnDisable()
        {
            spawner.objectSpawned -= OnObjectSpawned;
            session.Changed -= OnSessionChanged;
            UnsubscribeSlots();
        }

        private void LateUpdate()
        {
            // Recover if the case was removed by a path other than the reset button.
            if (currentCase == null && !ReferenceEquals(currentCase, null))
                ClearAssembly();
        }

        public bool IsInstalled(string componentId) => session.IsInstalled(componentId);

        public void PlaceCase(Vector3 position, Vector3 normal)
        {
            if (!isActiveAndEnabled || CurrentCase != null)
                return;

            if (casePrefabIndex < 0 || casePrefabIndex >= spawner.objectPrefabs.Count ||
                spawner.objectPrefabs[casePrefabIndex] == null)
            {
                Debug.LogError("Assign the PC case prefab at Case Prefab Index on Object Spawner.", this);
                return;
            }

            spawner.SetSpawnObjectIndex(casePrefabIndex);
            spawner.TrySpawnObject(position, normal);
        }

        public GameplayResult SelectComponent(string componentId)
        {
            if (isActiveAndEnabled && CanAssemble)
                return session.SelectComponent(componentId);

            return PublishUnavailable(componentId);
        }

        public GameplayResult InstallComponent(string slotId)
        {
            if (isActiveAndEnabled && CanAssemble)
                return session.InstallComponent(slotId);

            return PublishUnavailable(SelectedComponent, slotId);
        }

        public GameplayResult PowerAction() => isActiveAndEnabled && CanAssemble
            ? session.PowerAction() : PublishUnavailable(null);

        public void ResetExperience() => removeObjectsButton.onClick.Invoke();

        public void ClearAssembly()
        {
            UnsubscribeSlots();
            foreach (var slot in slots.Values)
                if (slot != null)
                    slot.ClearInstalledModel();
            slots.Clear();

            if (CurrentCase != null)
                currentCase.SetActive(false);
            currentCase = null;
            session.ResetSession();
            spawnTrigger.enabled = true;
            CaseChanged?.Invoke();
        }

        private void OnObjectSpawned(GameObject placedObject)
        {
            if (CurrentCase != null)
                return;

            currentCase = placedObject;
            spawnTrigger.enabled = false;

            foreach (var slot in placedObject.GetComponentsInChildren<InstallationSlot>())
            {
                if (slot.ModelAnchor == null || !slot.ModelAnchor.IsChildOf(slot.transform))
                    continue;

                switch (slot.SlotId)
                {
                    case GameplaySession.DimmSlot:
                    case GameplaySession.PcieSlot:
                    case GameplaySession.M2Slot:
                        if (slots.ContainsKey(slot.SlotId))
                            break;

                        slots.Add(slot.SlotId, slot);
                        slot.Tapped += OnSlotTapped;
                        break;
                }
            }

            if (!CanAssemble)
                Debug.LogError("The spawned PC case needs three distinct slots and model anchors.", placedObject);

            CaseChanged?.Invoke();
        }

        private void OnSlotTapped(InstallationSlot slot) => InstallComponent(slot.SlotId);

        private void OnSessionChanged(GameplayResult result)
        {
            switch (result.Outcome)
            {
                case GameplayOutcome.Installed:
                case GameplayOutcome.RamReseated:
                    slots[result.SlotId].ShowInstalledModel();
                    break;
                case GameplayOutcome.DiagnosisCorrect:
                    slots[GameplaySession.DimmSlot].ShowLooseMemory();
                    break;
                case GameplayOutcome.RamRemoved:
                    slots[result.SlotId].ClearInstalledModel();
                    break;
            }

            // The selected slot stays bright. Keep the other two visible for retries.
            var target = session.Stage == LessonStage.ReinsertRam
                ? GameplaySession.DimmSlot : session.SelectedComponent switch
                {
                    GameplaySession.Ram => GameplaySession.DimmSlot,
                    GameplaySession.Gpu => GameplaySession.PcieSlot,
                    GameplaySession.Ssd => GameplaySession.M2Slot,
                    _ => null
                };
            foreach (var pair in slots)
            {
                pair.Value.SetFocus(target == null, pair.Key == target);
                pair.Value.SetDiagnosticLight(session.Stage);
            }

            Changed?.Invoke(result);
        }

        private GameplayResult PublishUnavailable(string componentId, string slotId = null)
        {
            var result = new GameplayResult(GameplayOutcome.CaseRequired, componentId, slotId);
            Changed?.Invoke(result);
            return result;
        }

        private void UnsubscribeSlots()
        {
            foreach (var slot in slots.Values)
                if (slot != null)
                    slot.Tapped -= OnSlotTapped;
        }
    }
}
