using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ArPcBuilder.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class InstallationSlot : MonoBehaviour
    {
        [SerializeField] private string slotId;
        [SerializeField] private Transform modelAnchor;
        [SerializeField] private GameObject modelPrefab;
        [SerializeField] private MeshRenderer marker;
        [SerializeField] private MeshRenderer dramIndicator;
        [SerializeField] private Vector3 placeholderSize = new(0.13f, 0.035f, 0.022f);
        [SerializeField] private Color slotColor = Color.cyan;

        private XRSimpleInteractable interactable;
        private GameObject installedVisual;

        public string SlotId => slotId;
        public Transform ModelAnchor => modelAnchor;
        public GameObject InstalledVisual => installedVisual;

        public event Action<InstallationSlot> Tapped;

        private void Awake()
        {
            interactable = GetComponent<XRSimpleInteractable>();
            if (interactable == null)
                interactable = gameObject.AddComponent<XRSimpleInteractable>();
            SetFocus(true, false);
        }

        private void OnEnable() => interactable.selectEntered.AddListener(OnSelectEntered);
        private void OnDisable() => interactable.selectEntered.RemoveListener(OnSelectEntered);

        private void OnSelectEntered(SelectEnterEventArgs args) => Tapped?.Invoke(this);

        internal void SetFocus(bool showAll, bool focused)
        {
            if (marker == null || !marker.enabled)
                return;
            var brightness = focused ? 1f : showAll ? 0.76f : 0.28f;
            Tint(marker, slotColor * new Color(brightness, brightness, brightness, 1));
        }

        internal void SetDiagnosticLight(LessonStage stage)
        {
            if (dramIndicator == null)
                return;
            var fault = stage == LessonStage.Diagnose || stage == LessonStage.Disconnect;
            dramIndicator.enabled = fault || stage == LessonStage.Passed;
            if (dramIndicator.enabled)
                Tint(dramIndicator, fault ? new Color(1, 0.12f, 0.03f) : slotColor);
        }

        internal void ShowLooseMemory()
        {
            if (installedVisual == null)
                return;
            // This model's DIMM anchor has local +Z pointing up from the board.
            installedVisual.transform.SetLocalPositionAndRotation(
                new Vector3(0, 0, 0.006f), Quaternion.Euler(0, 5, 0));
        }

        internal void ShowInstalledModel()
        {
            if (installedVisual != null)
                return;

            if (modelPrefab != null)
            {
                installedVisual = Instantiate(modelPrefab, modelAnchor, false);
                installedVisual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            }
            else
            {
                installedVisual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                installedVisual.name = $"Placeholder {slotId}";
                installedVisual.transform.SetParent(modelAnchor, false);
                installedVisual.transform.localScale = placeholderSize;
                var primitiveCollider = installedVisual.GetComponent<Collider>();
                primitiveCollider.enabled = false;
                Destroy(primitiveCollider);

                var renderer = installedVisual.GetComponent<MeshRenderer>();
                if (marker != null)
                    renderer.sharedMaterial = marker.sharedMaterial;
                Tint(renderer, slotColor);
            }

            // The slot collider remains the tap target after installation.
            foreach (var collider in installedVisual.GetComponentsInChildren<Collider>(true))
                collider.enabled = false;
            if (marker != null)
                marker.enabled = false;
        }

        internal void ClearInstalledModel()
        {
            if (installedVisual != null)
            {
                installedVisual.SetActive(false);
                Destroy(installedVisual);
                installedVisual = null;
            }

            if (marker != null)
                marker.enabled = true;
        }

        private static void Tint(Renderer renderer, Color color)
        {
            var properties = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(properties);
            properties.SetColor("_BaseColor", color);
            properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties);
        }
    }
}
