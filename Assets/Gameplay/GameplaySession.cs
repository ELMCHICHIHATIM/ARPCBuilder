using System;
using System.Collections.Generic;

namespace ArPcBuilder.Gameplay
{
    public enum GameplayOutcome
    {
        Selected,
        Installed,
        WrongSlot,
        AlreadyInstalled,
        SlotOccupied,
        NothingSelected,
        UnknownComponent,
        CaseRequired,
        Reset
    }

    public readonly struct GameplayResult
    {
        public GameplayOutcome Outcome { get; }
        public string ComponentId { get; }
        public string SlotId { get; }
        public string ExpectedSlotId { get; }

        internal GameplayResult(GameplayOutcome outcome, string componentId = null,
            string slotId = null, string expectedSlotId = null)
        {
            Outcome = outcome;
            ComponentId = componentId;
            SlotId = slotId;
            ExpectedSlotId = expectedSlotId;
        }
    }

    public sealed class GameplaySession
    {
        public const string Ram = "ram";
        public const string Gpu = "gpu";
        public const string Ssd = "ssd_m2";
        public const string DimmSlot = "slot_dimm";
        public const string PcieSlot = "slot_pcie_x16";
        public const string M2Slot = "slot_m2";

        private static readonly Dictionary<string, string> ComponentSlots = new()
        {
            { Ram, DimmSlot },
            { Gpu, PcieSlot },
            { Ssd, M2Slot }
        };

        private readonly HashSet<string> installedComponents = new();
        private readonly HashSet<string> occupiedSlots = new();

        public string SelectedComponent { get; private set; }
        public int Progress => installedComponents.Count;
        public int TotalComponents => ComponentSlots.Count;
        public bool IsComplete => Progress == TotalComponents;

        public event Action<GameplayResult> Changed;

        public bool IsInstalled(string componentId) => installedComponents.Contains(componentId);

        public GameplayResult SelectComponent(string componentId)
        {
            if (componentId == null || !ComponentSlots.ContainsKey(componentId))
                return Publish(new GameplayResult(GameplayOutcome.UnknownComponent, componentId));

            if (IsInstalled(componentId))
                return Publish(new GameplayResult(GameplayOutcome.AlreadyInstalled, componentId));

            SelectedComponent = componentId;
            return Publish(new GameplayResult(GameplayOutcome.Selected, componentId));
        }

        public GameplayResult InstallComponent(string slotId)
        {
            var componentId = SelectedComponent;
            if (componentId == null)
                return Publish(new GameplayResult(GameplayOutcome.NothingSelected, slotId: slotId));

            if (occupiedSlots.Contains(slotId))
                return Publish(new GameplayResult(GameplayOutcome.SlotOccupied, componentId, slotId));

            var expectedSlot = ComponentSlots[componentId];
            if (slotId != expectedSlot)
                return Publish(new GameplayResult(GameplayOutcome.WrongSlot, componentId, slotId, expectedSlot));

            installedComponents.Add(componentId);
            occupiedSlots.Add(slotId);
            SelectedComponent = null;
            return Publish(new GameplayResult(GameplayOutcome.Installed, componentId, slotId));
        }

        public void ResetSession()
        {
            installedComponents.Clear();
            occupiedSlots.Clear();
            SelectedComponent = null;
            Publish(new GameplayResult(GameplayOutcome.Reset));
        }

        private GameplayResult Publish(GameplayResult result)
        {
            Changed?.Invoke(result);
            return result;
        }
    }
}
