using UnityEngine;
using UnityEngine.UI;

namespace ArPcBuilder.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class AssemblyHud : MonoBehaviour
    {
        [SerializeField] private ArAssemblyController assembly;
        [SerializeField] private GameObject greetingPrompt;

        private static readonly string[] Ids = { GameplaySession.Ram, GameplaySession.Gpu, GameplaySession.Ssd };
        private static readonly string[] Names = { "RAM", "GPU", "M.2 SSD" };
        private static readonly Color Mint = new Color32(85, 231, 195, 255);
        private static readonly Color Amber = new Color32(255, 197, 100, 255);
        private static readonly Color Ink = new Color32(14, 24, 35, 255);
        private static readonly Color Slate = new Color32(50, 67, 85, 255);
        private static readonly Color Muted = new Color32(190, 206, 219, 255);
        private static readonly Color[] Accents = { Mint, new Color32(116, 190, 255, 255), Amber };

        private readonly Button[] parts = new Button[3];
        private readonly Text[] labels = new Text[3];
        private readonly Image[] segments = new Image[3];
        private Button reset, power;
        private Text progress, title, feedback, powerText, resetText;
        private RectTransform card;
        private Font font;
        private Sprite rounded;
        private Texture2D corners;

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            MakeCorners();
            card = MakeRect("Assembly controls", transform, .5f, 0, .5f, 0);
            card.pivot = new Vector2(.5f, 0);
            Panel(card, new Color32(12, 22, 34, 248)).raycastTarget = true;
            title = Label("Selection", card, 31, TextAnchor.MiddleLeft, .041f, .746f, .65f, .96f);
            progress = Label("Progress", card, 24, TextAnchor.MiddleRight, .65f, .746f, .959f, .96f);
            progress.color = Muted;
            feedback = Label("Feedback", card, 26, TextAnchor.MiddleLeft, .041f, .435f, .966f, .713f);
            feedback.fontStyle = FontStyle.Normal;
            feedback.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (var i = 0; i < Ids.Length; i++)
            {
                var id = Ids[i];
                var x = .04f + i * .235f;
                parts[i] = Control(id, x, x + .217f, out labels[i]);
                parts[i].onClick.AddListener(() => assembly.SelectComponent(id));
                x = .042f + i * .31f;
                segments[i] = Panel(MakeRect("Progress " + id, card, x, .716f, x + .296f, .737f), Slate);
            }

            reset = Control("Reset assembly", .745f, .96f, out resetText);
            reset.onClick.AddListener(assembly.ResetExperience);
            power = Control("Power action", .04f, .727f, out powerText);
            power.onClick.AddListener(() =>
            {
                if (assembly.Stage == LessonStage.RemoveRam || assembly.Stage == LessonStage.ReinsertRam)
                    ShowHint();
                else
                    assembly.PowerAction();
            });
            Layout();
        }

        private void OnEnable()
        {
            assembly.Changed += OnChange;
            assembly.CaseChanged += OnCase;
            OnCase();
        }

        private void OnDisable()
        {
            assembly.Changed -= OnChange;
            assembly.CaseChanged -= OnCase;
        }

        private void OnDestroy()
        {
            if (rounded != null) Destroy(rounded);
            if (corners != null) Destroy(corners);
        }

        private void LateUpdate() => Layout();

        private void Layout()
        {
            var visible = greetingPrompt == null || !greetingPrompt.activeInHierarchy;
            if (card.gameObject.activeSelf != visible) card.gameObject.SetActive(visible);
            if (!visible || Screen.width <= 0 || Screen.height <= 0) return;

            // Work in the existing canvas's units so the template keeps its own scaling.
            var host = ((RectTransform)transform).rect;
            var safe = Screen.safeArea;
            if (safe.width < 1 || safe.height < 1) safe = new Rect(0, 0, Screen.width, Screen.height);
            float sx = host.width / Screen.width, sy = host.height / Screen.height;
            var width = Mathf.Min(safe.width * sx * .95f, 740);
            var height = Mathf.Min(width * .394f, safe.height * sy * .32f);
            if (assembly.CurrentCase == null) height *= .72f;
            card.sizeDelta = new Vector2(width, height);
            card.anchoredPosition = new Vector2(safe.center.x * sx - host.width * .5f, safe.yMin * sy + 10);
        }

        // Also called by the options menu. Hints never change the session.
        public void ShowHint()
        {
            feedback.color = Mint;
            if (assembly.CurrentCase == null)
            {
                feedback.text = "Move slowly over a well-lit desk. Tap a detected surface.";
                return;
            }
            feedback.text = assembly.Stage switch
            {
                LessonStage.Diagnose => "DRAM means working memory. Select RAM below.",
                LessonStage.Disconnect => "Use Shut down & unplug before touching the memory.",
                LessonStage.RemoveRam => "Look beside the rear ports. Tap the long upright green stick.",
                LessonStage.ReinsertRam => "Tap the long green strip near the rear ports, behind the CPU fan.",
                LessonStage.Ready => "Select Power on to simulate the first startup.",
                LessonStage.Retest => "Select Reconnect & test to check whether the fault is gone.",
                LessonStage.Passed => "The loose memory is fixed. Build again for another try.",
                _ => assembly.SelectedComponent switch
                {
                    GameplaySession.Ram => "The green DIMM slot is near the rear ports.",
                    GameplaySession.Gpu => "The blue PCIe slot is beside the large front fans.",
                    GameplaySession.Ssd => "The short amber M.2 slot is beside the CPU cooler.",
                    _ => "Choose a remaining part. The matching slot will brighten."
                }
            };
        }

        private void OnCase()
        {
            Refresh();
            feedback.text = assembly.CanAssemble ? "Choose a component, then tap its matching slot." :
                assembly.CurrentCase == null ? "Move slowly over a well-lit desk. Tap a detected surface." :
                "Slots unavailable. Reset and place the case again.";
            feedback.color = Muted;
        }

        private void OnChange(GameplayResult result)
        {
            Refresh();
            if (assembly.Stage != LessonStage.Assemble)
            {
                if (result.Outcome == GameplayOutcome.WrongDiagnosis)
                {
                    feedback.color = Amber;
                    feedback.text = result.ComponentId == GameplaySession.Gpu
                        ? "The GPU handles graphics. Which part holds working memory?"
                        : "The SSD stores files. Which part holds working memory?";
                }
                else if (result.Outcome == GameplayOutcome.WrongSlot)
                {
                    feedback.color = Amber;
                    feedback.text = assembly.Stage == LessonStage.RemoveRam
                        ? "Leave that part in place. Tap the raised RAM stick."
                        : "Wrong slot. Tap the green DIMM slot to reseat RAM.";
                }
                return;
            }
            var name = PartName(result.ComponentId);
            feedback.color = Amber;
            switch (result.Outcome)
            {
                case GameplayOutcome.Selected:
                    feedback.color = Color.white;
                    feedback.text = result.ComponentId switch
                    {
                        GameplaySession.Ram => "Tap the green DIMM slot for working memory.",
                        GameplaySession.Gpu => "Tap the blue PCIe x16 slot for graphics.",
                        _ => "Tap the amber M.2 slot for storage."
                    };
                    break;
                case GameplayOutcome.Installed:
                    feedback.color = Mint;
                    feedback.text = name + " installed. Choose the next part.";
                    break;
                case GameplayOutcome.WrongSlot:
                    feedback.text = "Wrong slot. Try the " + SlotName(result.ExpectedSlotId) + ".";
                    break;
                case GameplayOutcome.SlotOccupied:
                    feedback.text = "That slot is occupied. Tap the highlighted slot.";
                    break;
                case GameplayOutcome.AlreadyInstalled: feedback.text = name + " is already installed."; break;
                case GameplayOutcome.NothingSelected: feedback.text = "Choose a component first."; break;
                case GameplayOutcome.CaseRequired: feedback.text = "Place the case first."; break;
                case GameplayOutcome.Reset: feedback.text = ""; break;
                default: feedback.text = "Choose an available part."; break;
            }
        }

        private void Refresh()
        {
            var stage = assembly.Stage;
            bool quiz = stage == LessonStage.Diagnose;
            bool showParts = stage == LessonStage.Assemble || quiz;
            bool done = stage == LessonStage.Passed;
            progress.text = $"{assembly.Progress}/{assembly.TotalComponents} installed";
            title.color = quiz ? Amber : done ? Mint : Color.white;
            title.text = assembly.CurrentCase == null ? "Place the case" :
                assembly.SelectedComponent == null ? "Assemble the PC" : "Fit the " + PartName(assembly.SelectedComponent);
            for (var i = 0; i < Ids.Length; i++)
            {
                var installed = assembly.IsInstalled(Ids[i]);
                var selected = assembly.SelectedComponent == Ids[i];
                segments[i].color = installed ? Accents[i] : Slate;
                parts[i].gameObject.SetActive(showParts && assembly.CurrentCase != null);
                parts[i].interactable = assembly.CanAssemble && (quiz || !installed);
                var color = selected ? Color.white : Accents[i];
                parts[i].image.color = parts[i].interactable ? color : Slate;
                labels[i].color = parts[i].interactable ? Ink : Muted;
                labels[i].text = installed && !quiz ? Names[i] + " OK" : Names[i];
            }
            reset.interactable = assembly.CurrentCase != null;
            reset.gameObject.SetActive(reset.interactable);
            reset.image.color = done ? Mint : Slate;
            resetText.color = done ? Ink : Color.white;
            resetText.text = done ? "Build again" : "Reset";
            ((RectTransform)reset.transform).anchorMin = new Vector2(done ? .04f : .745f, .072f);
            power.gameObject.SetActive(!showParts && !done);
            bool hint = stage == LessonStage.RemoveRam || stage == LessonStage.ReinsertRam;
            power.image.color = hint ? Slate : Mint;
            powerText.color = hint ? Color.white : Ink;
            feedback.rectTransform.anchorMin = new Vector2(.041f, assembly.CurrentCase == null ? .07f : .435f);
            feedback.color = Muted;
            switch (stage)
            {
                case LessonStage.Ready:
                    Lesson("Assembly complete!", "All parts fitted. Run the simulated startup test.", "Power on");
                    break;
                case LessonStage.Diagnose:
                    Lesson("Startup failed", "The DRAM light stays on. Which part should you check?", "");
                    break;
                case LessonStage.Disconnect:
                    Lesson("Loose RAM", "Correct. One end is raised. Disconnect power before handling it.", "Shut down & unplug");
                    break;
                case LessonStage.RemoveRam:
                    Lesson("Power disconnected", "Tap the raised RAM stick in the case to remove it.", "Show hint");
                    break;
                case LessonStage.ReinsertRam:
                    Lesson("Reseat the RAM", "Tap the green DIMM slot to seat both ends evenly.", "Show hint");
                    break;
                case LessonStage.Retest:
                    Lesson("RAM seated", "The module is level. Restore power and run the test again.", "Reconnect & test");
                    break;
                case LessonStage.Passed:
                    Lesson("Startup passed", "Memory detected. Reseating the loose module fixed the fault.", "");
                    break;
            }
        }

        private void Lesson(string heading, string instruction, string action)
        {
            title.text = heading;
            feedback.text = instruction;
            powerText.text = action;
        }

        private static string PartName(string id) => id switch
        {
            GameplaySession.Ram => "RAM", GameplaySession.Gpu => "GPU", GameplaySession.Ssd => "M.2 SSD", _ => ""
        };

        private static string SlotName(string id) => id switch
        {
            GameplaySession.DimmSlot => "green DIMM slot",
            GameplaySession.PcieSlot => "blue PCIe x16 slot",
            _ => "amber M.2 slot"
        };

        private Button Control(string key, float left, float right, out Text text)
        {
            var rect = MakeRect(key, card, left, .072f, right, .411f);
            var panel = Panel(rect, Slate);
            panel.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = panel;
            var colors = button.colors;
            colors.pressedColor = new Color(.72f, .79f, .87f, 1);
            colors.disabledColor = Color.white;
            colors.selectedColor = Color.white;
            button.colors = colors;
            text = Label("Label", rect, 26, TextAnchor.MiddleCenter, .04f, .05f, .96f, .95f);
            return button;
        }

        private Text Label(string key, Transform parent, int size, TextAnchor alignment,
            float x0, float y0, float x1, float y1)
        {
            var label = MakeRect(key, parent, x0, y0, x1, y1).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontStyle = FontStyle.Bold;
            label.fontSize = size;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 10;
            label.resizeTextMaxSize = size;
            label.supportRichText = false;
            return label;
        }

        private Image Panel(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private void MakeCorners()
        {
            corners = new Texture2D(48, 48, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (var y = 0; y < 48; y++)
            for (var x = 0; x < 48; x++)
            {
                var dx = Mathf.Max(0, Mathf.Abs(x - 23.5f) - 6);
                var dy = Mathf.Max(0, Mathf.Abs(y - 23.5f) - 6);
                var alpha = Mathf.Clamp01(18 - Mathf.Sqrt(dx * dx + dy * dy));
                corners.SetPixel(x, y, new Color(1, 1, 1, alpha));
            }
            corners.Apply(false, true);
            rounded = Sprite.Create(corners, new Rect(0, 0, 48, 48), new Vector2(.5f, .5f),
                100, 0, SpriteMeshType.FullRect, new Vector4(19, 19, 19, 19));
        }

        private static RectTransform MakeRect(string key, Transform parent, float x0, float y0, float x1, float y1)
        {
            var rect = new GameObject(key, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(x0, y0);
            rect.anchorMax = new Vector2(x1, y1);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
