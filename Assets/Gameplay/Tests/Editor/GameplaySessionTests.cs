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
    }
}
