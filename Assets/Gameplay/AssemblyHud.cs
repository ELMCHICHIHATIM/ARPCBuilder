using UnityEngine;
using UnityEngine.UI;

namespace ArPcBuilder.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class AssemblyHud : MonoBehaviour
    {
        [SerializeField] private ArAssemblyController assembly;
        [SerializeField] private GameObject greetingPrompt;

        private static readonly string[] Components =
            { GameplaySession.Ram, GameplaySession.Gpu, GameplaySession.Ssd };
        private static readonly Color[] ComponentColors =
        {
            new(0.24f, 0.88f, 0.64f),
            new(0.41f, 0.73f, 1f),
            new(1f, 0.76f, 0.35f)
        };

        private readonly Button[] choices = new Button[3];
        private readonly Text[] choiceLabels = new Text[3];
        private Button resetButton;
        private Text progress;
        private Text selection;
        private Text feedback;
        private Font font;
        private RectTransform card;

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            card = MakeRect("Assembly controls", transform, new Vector2(0.12f, 0),
                new Vector2(0.88f, 0), new Vector2(0, 18), new Vector2(0, 140));
            var background = card.gameObject.AddComponent<Image>();
            background.color = new Color(0.07f, 0.10f, 0.15f, 0.94f);
            background.raycastTarget = false;

            progress = MakeText("Progress", card, 22, TextAnchor.MiddleLeft,
                new Vector2(0.04f, 0.70f), new Vector2(0.32f, 0.97f));
            selection = MakeText("Selection", card, 18, TextAnchor.MiddleRight,
                new Vector2(0.32f, 0.70f), new Vector2(0.96f, 0.97f));
            feedback = MakeText("Feedback", card, 18, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.05f), new Vector2(0.96f, 0.32f));

            for (var index = 0; index < Components.Length; index++)
            {
                var componentId = Components[index];
                var left = 0.04f + index * 0.235f;
                var label = ComponentName(componentId);
                choices[index] = MakeButton(Components[index], label, card, left, left + 0.22f,
                    ComponentColors[index], out choiceLabels[index]);
                choices[index].onClick.AddListener(() => assembly.SelectComponent(componentId));
            }

            resetButton = MakeButton("Reset assembly", "Reset", card, 0.745f, 0.96f,
                new Color(0.7f, 0.76f, 0.84f), out _);
            resetButton.onClick.AddListener(assembly.ResetExperience);
            UpdateVisibility();
        }

        private void LateUpdate() => UpdateVisibility();

        private void UpdateVisibility()
        {
            var visible = greetingPrompt == null || !greetingPrompt.activeInHierarchy;
            if (card.gameObject.activeSelf != visible)
                card.gameObject.SetActive(visible);
        }

        private void OnEnable()
        {
            assembly.Changed += OnGameplayChanged;
            assembly.CaseChanged += OnCaseChanged;
            OnCaseChanged();
        }

        private void OnDisable()
        {
            assembly.Changed -= OnGameplayChanged;
            assembly.CaseChanged -= OnCaseChanged;
        }

        private void OnCaseChanged()
        {
            feedback.text = assembly.CanAssemble ? "Choose a component, then tap its matching slot." :
                assembly.CurrentCase == null ? "" : "Assembly slots unavailable. Reset to try again.";
            feedback.color = Color.white;
            Refresh();
        }

        private void OnGameplayChanged(GameplayResult result)
        {
            var component = ComponentName(result.ComponentId);
            feedback.text = result.Outcome switch
            {
                GameplayOutcome.Selected => $"Tap a slot to install {component}.",
                GameplayOutcome.Installed => $"{component} installed.",
                GameplayOutcome.WrongSlot => $"Wrong slot. {component} goes in {SlotName(result.ExpectedSlotId)}.",
                GameplayOutcome.AlreadyInstalled => $"{component} is already installed.",
                GameplayOutcome.SlotOccupied => "That slot is already occupied.",
                GameplayOutcome.NothingSelected when assembly.IsComplete => "Reset to build again.",
                GameplayOutcome.NothingSelected => "Choose a component first.",
                GameplayOutcome.UnknownComponent => "Unknown component.",
                GameplayOutcome.CaseRequired => "Place the PC case first.",
                _ => ""
            };

            feedback.color = result.Outcome switch
            {
                GameplayOutcome.Installed => new Color(0.63f, 1f, 0.79f),
                GameplayOutcome.Selected or GameplayOutcome.Reset => Color.white,
                _ => new Color(1f, 0.77f, 0.5f)
            };

            Refresh();
        }

        private void Refresh()
        {
            progress.text = $"{assembly.Progress}/{assembly.TotalComponents} installed";
            selection.text = assembly.IsComplete ? "Assembly complete!" :
                assembly.SelectedComponent == null ? "No selection" :
                $"Selected: {ComponentName(assembly.SelectedComponent)}";

            for (var index = 0; index < Components.Length; index++)
            {
                var componentId = Components[index];
                var installed = assembly.IsInstalled(componentId);
                choices[index].interactable = assembly.CanAssemble && !installed;
                choiceLabels[index].text = installed ? $"{ComponentName(componentId)} installed" : ComponentName(componentId);
            }

            resetButton.interactable = assembly.CurrentCase != null;
        }

        private Button MakeButton(string objectName, string label, RectTransform parent,
            float left, float right, Color color, out Text buttonLabel)
        {
            var rect = MakeRect(objectName, parent, new Vector2(left, 0.35f),
                new Vector2(right, 0.70f), Vector2.zero, Vector2.zero);
            var background = rect.gameObject.AddComponent<Image>();
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.3f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = color * new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.43f, 0.46f, 0.51f);
            button.colors = colors;
            buttonLabel = MakeText("Label", rect, 20, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.97f));
            buttonLabel.text = label;
            buttonLabel.color = new Color(0.07f, 0.10f, 0.15f);
            return button;
        }

        private Text MakeText(string name, RectTransform parent, int size, TextAnchor alignment,
            Vector2 min, Vector2 max)
        {
            var rect = MakeRect(name, parent, min, max, Vector2.zero, Vector2.zero);
            var label = rect.gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.alignment = alignment;
            label.color = Color.white;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = size;
            return label;
        }

        private static RectTransform MakeRect(string name, Transform parent, Vector2 min, Vector2 max,
            Vector2 insetMin, Vector2 insetMax)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = insetMin;
            rect.offsetMax = insetMax;
            return rect;
        }

        private static string ComponentName(string componentId) => componentId switch
        {
            GameplaySession.Ram => "RAM",
            GameplaySession.Gpu => "GPU",
            GameplaySession.Ssd => "M.2 SSD",
            _ => ""
        };

        private static string SlotName(string slotId) => slotId switch
        {
            GameplaySession.DimmSlot => "the green DIMM slot",
            GameplaySession.PcieSlot => "the blue PCIe ×16 slot",
            GameplaySession.M2Slot => "the amber M.2 slot",
            _ => ""
        };
    }
}
