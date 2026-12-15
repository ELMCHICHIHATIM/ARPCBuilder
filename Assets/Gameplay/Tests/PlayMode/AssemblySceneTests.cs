using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Samples.ARStarterAssets;

namespace ArPcBuilder.Gameplay.Tests
{
    public sealed class AssemblySceneTests
    {
        [UnityTest]
        public IEnumerator SpawnAndResetUseTheSceneWiringAcrossThreeAssemblies()
        {
            yield return SceneManager.LoadSceneAsync("ARPCBuilder", LoadSceneMode.Single);
            yield return null;

            var assembly = Object.FindAnyObjectByType<ArAssemblyController>();
            Assert.That(assembly, Is.Not.Null);
            var tray = Object.FindAnyObjectByType<AssemblyHud>().transform.Find("Assembly controls");
            var greeting = GameObject.Find("Greeting Prompt");
            Assert.That(greeting, Is.Not.Null);
            var coaching = GameObject.Find("Coaching UI").GetComponent<CanvasGroup>();
            Assert.That(coaching.blocksRaycasts, Is.False);
            Assert.That(tray.gameObject.activeInHierarchy, Is.False);
            greeting.SetActive(false);
            yield return null;
            Assert.That(tray.gameObject.activeInHierarchy, Is.True);

            var ui = GameObject.Find("UI").transform;
            foreach (var templateButton in new[] { "Create Button", "Delete Button" })
            {
                var group = ui.Find(templateButton).GetComponent<CanvasGroup>();
                Assert.That(group.alpha, Is.Zero);
                Assert.That(group.interactable, Is.False);
                Assert.That(group.blocksRaycasts, Is.False);
            }

            var ram = tray.Find(GameplaySession.Ram).GetComponent<Button>();
            var gpu = tray.Find(GameplaySession.Gpu).GetComponent<Button>();
            var ssd = tray.Find(GameplaySession.Ssd).GetComponent<Button>();
            var reset = tray.Find("Reset assembly").GetComponent<Button>();
            var progress = tray.Find("Progress").GetComponent<Text>();
            var feedback = tray.Find("Feedback").GetComponent<Text>();
            var selection = tray.Find("Selection").GetComponent<Text>();
            var trigger = assembly.GetComponent<ARInteractorSpawnTrigger>();

            Assert.That(assembly.CanAssemble, Is.False);
            Assert.That(ram.interactable, Is.False);
            Assert.That(progress.text, Is.EqualTo("0/3 installed"));
            Assert.That(assembly.InstallComponent(GameplaySession.DimmSlot).Outcome,
                Is.EqualTo(GameplayOutcome.CaseRequired));

            // A failed placement must leave the scan-and-place flow available.
            var outsideView = Camera.main.ViewportToWorldPoint(new Vector3(-1f, 0.5f, 2f));
            LogAssert.Expect(LogType.Warning, "Object spawn point out of view and OnlySpawnInView is set to true.");
            trigger.objectSpawnTriggered.Invoke(outsideView, Vector3.up);
            Assert.That(assembly.CurrentCase, Is.Null);
            Assert.That(trigger.enabled, Is.True);

            var actions = 0;
            assembly.Changed += _ => actions++;

            for (var run = 0; run < 3; run++)
            {
                var point = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 2f));
                trigger.objectSpawnTriggered.Invoke(point, Vector3.up);
                var placedCase = assembly.CurrentCase;
                Assert.That(placedCase, Is.Not.Null);
                Assert.That(trigger.enabled, Is.False);
                Assert.That(ram.interactable, Is.True);
                trigger.objectSpawnTriggered.Invoke(point, Vector3.up);
                Assert.That(assembly.CurrentCase, Is.SameAs(placedCase));
                Assert.That(assembly.transform.childCount, Is.EqualTo(1));

                var slots = placedCase.GetComponentsInChildren<InstallationSlot>()
                    .ToDictionary(slot => slot.SlotId);
                var dimm = slots[GameplaySession.DimmSlot];
                var pcie = slots[GameplaySession.PcieSlot];
                var m2 = slots[GameplaySession.M2Slot];
                var actionsBeforeTap = actions;
                Tap(dimm);
                Assert.That(actions - actionsBeforeTap, Is.EqualTo(1));
                Assert.That(feedback.text, Does.Contain("Choose a component"));

                ram.onClick.Invoke();
                Tap(dimm);
                Assert.That(progress.text, Is.EqualTo("1/3 installed"));
                Assert.That(ram.interactable, Is.False);
                Assert.That(dimm.InstalledVisual.transform.parent, Is.SameAs(dimm.ModelAnchor));
                Assert.That(dimm.InstalledVisual.transform.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(dimm.GetComponentInChildren<BoxCollider>(), Is.Not.Null);
                Assert.That(assembly.SelectComponent(GameplaySession.Ram).Outcome,
                    Is.EqualTo(GameplayOutcome.AlreadyInstalled));

                gpu.onClick.Invoke();
                Tap(m2);
                Assert.That(feedback.text, Does.Contain("Wrong slot"));
                Tap(dimm);
                Assert.That(feedback.text, Does.Contain("occupied"));
                Assert.That(progress.text, Is.EqualTo("1/3 installed"));
                Tap(pcie);
                Assert.That(progress.text, Is.EqualTo("2/3 installed"));

                if (run == 1)
                {
                    ssd.onClick.Invoke();
                    Tap(m2);
                    Assert.That(assembly.IsComplete, Is.True);
                    Assert.That(progress.text, Is.EqualTo("3/3 installed"));
                    Assert.That(selection.text, Is.EqualTo("Assembly complete!"));
                    Assert.That(m2.InstalledVisual.transform.parent, Is.SameAs(m2.ModelAnchor));
                }

                reset.onClick.Invoke();
                Assert.That(assembly.CurrentCase, Is.Null);
                Assert.That(assembly.CanAssemble, Is.False);
                Assert.That(assembly.SelectedComponent, Is.Null);
                Assert.That(progress.text, Is.EqualTo("0/3 installed"));
                Assert.That(feedback.text, Is.Empty);
                Assert.That(trigger.enabled, Is.True);
                yield return null;
                Assert.That(placedCase == null, Is.True);
            }
        }

        private static void Tap(InstallationSlot slot) =>
            slot.GetComponent<XRSimpleInteractable>().selectEntered.Invoke(null);
    }
}
