using System.Collections.Generic;
using NUnit.Framework;

namespace ArPcBuilder.Gameplay.Tests
{
    public sealed class GameplaySessionTests
    {
        [Test]
        public void InstallationRequiresSelection()
        {
            var session = new GameplaySession();

            Assert.That(session.InstallComponent(GameplaySession.DimmSlot).Outcome,
                Is.EqualTo(GameplayOutcome.NothingSelected));
            Assert.That(session.Progress, Is.Zero);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("gpu2")]
        public void UnknownSelectionPreservesThePreviousSelection(string componentId)
        {
            var session = new GameplaySession();
            session.SelectComponent(GameplaySession.Gpu);

            Assert.That(session.SelectComponent(componentId).Outcome, Is.EqualTo(GameplayOutcome.UnknownComponent));
            Assert.That(session.SelectedComponent, Is.EqualTo(GameplaySession.Gpu));
        }

        [TestCase(GameplaySession.Ram, GameplaySession.DimmSlot)]
        [TestCase(GameplaySession.Gpu, GameplaySession.PcieSlot)]
        [TestCase(GameplaySession.Ssd, GameplaySession.M2Slot)]
        public void CorrectSlotInstallsExactlyOnePart(string componentId, string slotId)
        {
            var session = new GameplaySession();

            Assert.That(session.SelectComponent(componentId).Outcome, Is.EqualTo(GameplayOutcome.Selected));
            var result = session.InstallComponent(slotId);

            Assert.That(result.Outcome, Is.EqualTo(GameplayOutcome.Installed));
            Assert.That(result.ComponentId, Is.EqualTo(componentId));
            Assert.That(result.SlotId, Is.EqualTo(slotId));
            Assert.That(session.IsInstalled(componentId), Is.True);
            Assert.That(session.Progress, Is.EqualTo(1));
            Assert.That(session.SelectedComponent, Is.Null);
        }

        [Test]
        public void WrongSlotReportsTheCorrectSlotAndKeepsSelection()
        {
            var session = new GameplaySession();
            session.SelectComponent(GameplaySession.Gpu);

            var result = session.InstallComponent(GameplaySession.M2Slot);

            Assert.That(result.Outcome, Is.EqualTo(GameplayOutcome.WrongSlot));
            Assert.That(result.ExpectedSlotId, Is.EqualTo(GameplaySession.PcieSlot));
            Assert.That(session.SelectedComponent, Is.EqualTo(GameplaySession.Gpu));
            Assert.That(session.Progress, Is.Zero);
        }

        [Test]
        public void DuplicateComponentAndOccupiedSlotAreRejected()
        {
            var session = new GameplaySession();
            session.SelectComponent(GameplaySession.Ram);
            session.InstallComponent(GameplaySession.DimmSlot);

            Assert.That(session.SelectComponent(GameplaySession.Ram).Outcome,
                Is.EqualTo(GameplayOutcome.AlreadyInstalled));
            session.SelectComponent(GameplaySession.Gpu);
            Assert.That(session.InstallComponent(GameplaySession.DimmSlot).Outcome,
                Is.EqualTo(GameplayOutcome.SlotOccupied));
            Assert.That(session.Progress, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ResetClearsPartialAndCompletedSessions(bool complete)
        {
            var session = new GameplaySession();
            session.SelectComponent(GameplaySession.Ram);
            session.InstallComponent(GameplaySession.DimmSlot);
            session.SelectComponent(GameplaySession.Gpu);
            if (complete)
            {
                session.InstallComponent(GameplaySession.PcieSlot);
                session.SelectComponent(GameplaySession.Ssd);
                session.InstallComponent(GameplaySession.M2Slot);
            }

            Assert.That(session.Progress, Is.EqualTo(complete ? 3 : 1));
            Assert.That(session.IsComplete, Is.EqualTo(complete));
            session.ResetSession();

            Assert.That(session.Progress, Is.Zero);
            Assert.That(session.IsComplete, Is.False);
            Assert.That(session.SelectedComponent, Is.Null);
            Assert.That(session.IsInstalled(GameplaySession.Ram), Is.False);
            session.SelectComponent(GameplaySession.Ram);
            Assert.That(session.InstallComponent(GameplaySession.DimmSlot).Outcome,
                Is.EqualTo(GameplayOutcome.Installed));
        }

        [Test]
        public void ChangeEventReportsProgressAfterStateChanges()
        {
            var session = new GameplaySession();
            var changes = new List<(GameplayOutcome, int)>();
            session.Changed += result => changes.Add((result.Outcome, session.Progress));

            session.SelectComponent(GameplaySession.Ssd);
            session.InstallComponent(GameplaySession.M2Slot);
            session.ResetSession();

            Assert.That(changes, Is.EqualTo(new[]
            {
                (GameplayOutcome.Selected, 0),
                (GameplayOutcome.Installed, 1),
                (GameplayOutcome.Reset, 0)
            }));
        }

        private static GameplaySession CompleteAssembly()
        {
            var s = new GameplaySession();
            s.SelectComponent(GameplaySession.Ssd);
            s.InstallComponent(GameplaySession.M2Slot);
            s.SelectComponent(GameplaySession.Gpu);
            s.InstallComponent(GameplaySession.PcieSlot);
            s.SelectComponent(GameplaySession.Ram);
            s.InstallComponent(GameplaySession.DimmSlot);
            Assert.That(s.Stage, Is.EqualTo(LessonStage.Ready));
            return s;
        }

        [TestCase(GameplaySession.Gpu)]
        [TestCase(GameplaySession.Ssd)]
        public void FaultRequiresDiagnosisAndDisconnectedPower(string wrongAnswer)
        {
            var s = CompleteAssembly();
            Assert.That(s.PowerAction().Outcome, Is.EqualTo(GameplayOutcome.StartupFault));
            Assert.That(s.SelectComponent(wrongAnswer).Outcome, Is.EqualTo(GameplayOutcome.WrongDiagnosis));
            Assert.That(s.Stage, Is.EqualTo(LessonStage.Diagnose));
            Assert.That(s.PowerAction().Outcome, Is.EqualTo(GameplayOutcome.StepRequired));
            Assert.That(s.SelectComponent(GameplaySession.Ram).Outcome, Is.EqualTo(GameplayOutcome.DiagnosisCorrect));
            Assert.That(s.InstallComponent(GameplaySession.DimmSlot).Outcome, Is.EqualTo(GameplayOutcome.StepRequired));
            Assert.That(s.IsComplete, Is.True);
            Assert.That(s.PowerAction().Outcome, Is.EqualTo(GameplayOutcome.PowerDisconnected));
            Assert.That(s.InstallComponent(GameplaySession.PcieSlot).Outcome, Is.EqualTo(GameplayOutcome.WrongSlot));
            Assert.That(s.Stage, Is.EqualTo(LessonStage.RemoveRam));
            Assert.That(s.InstallComponent(GameplaySession.DimmSlot).Outcome, Is.EqualTo(GameplayOutcome.RamRemoved));
            Assert.That(s.IsInstalled(GameplaySession.Ram), Is.False);
            Assert.That(s.IsInstalled(GameplaySession.Gpu) && s.IsInstalled(GameplaySession.Ssd), Is.True);
            Assert.That(s.PowerAction().Outcome, Is.EqualTo(GameplayOutcome.StepRequired));
            Assert.That(s.SelectComponent(GameplaySession.Ram).Outcome, Is.EqualTo(GameplayOutcome.StepRequired));
            Assert.That(s.InstallComponent(GameplaySession.M2Slot).Outcome, Is.EqualTo(GameplayOutcome.WrongSlot));
            Assert.That(s.Progress, Is.EqualTo(2));
            Assert.That(s.InstallComponent(GameplaySession.DimmSlot).Outcome, Is.EqualTo(GameplayOutcome.RamReseated));
            Assert.That(s.IsComplete, Is.True);
            Assert.That(s.Stage, Is.EqualTo(LessonStage.Retest));
            Assert.That(s.PowerAction().Outcome, Is.EqualTo(GameplayOutcome.StartupPassed));
            Assert.That(s.PowerAction().Outcome, Is.EqualTo(GameplayOutcome.StepRequired));
            Assert.That(s.Stage, Is.EqualTo(LessonStage.Passed));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        public void ResetFromEveryRepairStepStartsAFreshLesson(int steps)
        {
            var s = CompleteAssembly();
            if (steps >= 1) s.PowerAction();
            if (steps >= 2) s.SelectComponent(GameplaySession.Ram);
            if (steps >= 3) s.PowerAction();
            if (steps >= 4) s.InstallComponent(GameplaySession.DimmSlot);
            if (steps >= 5) s.InstallComponent(GameplaySession.DimmSlot);
            if (steps >= 6) s.PowerAction();
            s.ResetSession();
            Assert.That(s.Stage, Is.EqualTo(LessonStage.Assemble));
            Assert.That(s.PowerAction().Outcome, Is.EqualTo(GameplayOutcome.StepRequired));
            Assert.That(s.Progress, Is.Zero);
            Assert.That(s.SelectedComponent, Is.Null);
            s.SelectComponent(GameplaySession.Ram);
            Assert.That(s.InstallComponent(GameplaySession.DimmSlot).Outcome, Is.EqualTo(GameplayOutcome.Installed));
        }
    }
}
