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
        Reset,
        StartupFault,
        WrongDiagnosis,
        DiagnosisCorrect,
        PowerDisconnected,
        RamRemoved,
        RamReseated,
        StartupPassed,
        StepRequired
    }

    public enum LessonStage
    {
        Assemble, Ready, Diagnose, Disconnect, RemoveRam, ReinsertRam, Retest, Passed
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
        public LessonStage Stage { get; private set; }
        public bool IsComplete => Progress == TotalComponents;

        public event Action<GameplayResult> Changed;

        public bool IsInstalled(string componentId) => installedComponents.Contains(componentId);

        public GameplayResult SelectComponent(string componentId)
        {
            if (componentId == null || !ComponentSlots.ContainsKey(componentId))
                return Publish(new GameplayResult(GameplayOutcome.UnknownComponent, componentId));

            if (Stage == LessonStage.Diagnose)
            {
                if (componentId != Ram)
                    return Publish(new GameplayResult(GameplayOutcome.WrongDiagnosis, componentId));

                Stage = LessonStage.Disconnect;
                return Publish(new GameplayResult(GameplayOutcome.DiagnosisCorrect, Ram));
            }

            if (IsInstalled(componentId))
                return Publish(new GameplayResult(GameplayOutcome.AlreadyInstalled, componentId));

            if (Stage != LessonStage.Assemble)
                return Publish(new GameplayResult(GameplayOutcome.StepRequired));

            SelectedComponent = componentId;
            return Publish(new GameplayResult(GameplayOutcome.Selected, componentId));
        }

        public GameplayResult InstallComponent(string slotId)
        {
            // Only the DIMM slot accepts service taps. No power action can skip this step.
            if (Stage == LessonStage.RemoveRam || Stage == LessonStage.ReinsertRam)
            {
                if (slotId != DimmSlot)
                    return Publish(new GameplayResult(GameplayOutcome.WrongSlot, Ram, slotId, DimmSlot));

                if (Stage == LessonStage.RemoveRam)
                {
                    installedComponents.Remove(Ram);
                    occupiedSlots.Remove(DimmSlot);
                    Stage = LessonStage.ReinsertRam;
                    return Publish(new GameplayResult(GameplayOutcome.RamRemoved, Ram, DimmSlot));
                }

                installedComponents.Add(Ram);
                occupiedSlots.Add(DimmSlot);
                Stage = LessonStage.Retest;
                return Publish(new GameplayResult(GameplayOutcome.RamReseated, Ram, DimmSlot));
            }

            if (Stage != LessonStage.Assemble)
                return Publish(new GameplayResult(GameplayOutcome.StepRequired));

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
            if (IsComplete)
                Stage = LessonStage.Ready;
            return Publish(new GameplayResult(GameplayOutcome.Installed, componentId, slotId));
        }

        // This is a scripted training fault, independent of the phone's hardware.
        public GameplayResult PowerAction()
        {
            switch (Stage)
            {
                case LessonStage.Ready:
                    Stage = LessonStage.Diagnose;
                    return Publish(new GameplayResult(GameplayOutcome.StartupFault));
                case LessonStage.Disconnect:
                    Stage = LessonStage.RemoveRam;
                    return Publish(new GameplayResult(GameplayOutcome.PowerDisconnected));
                case LessonStage.Retest:
                    Stage = LessonStage.Passed;
                    return Publish(new GameplayResult(GameplayOutcome.StartupPassed));
                default:
                    return Publish(new GameplayResult(GameplayOutcome.StepRequired));
            }
        }

        public void ResetSession()
        {
            Stage = LessonStage.Assemble;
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
