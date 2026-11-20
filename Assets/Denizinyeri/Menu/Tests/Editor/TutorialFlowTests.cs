using System.Collections.Generic;
using NUnit.Framework;

namespace Denizinyeri.Menu.Tests
{
    public sealed class TutorialFlowTests
    {
        [Test]
        public void Steps_AdvanceInTheTaughtOrder()
        {
            var flow = new TutorialFlow();
            var seen = new List<TutorialStep>();
            flow.StepChanged += seen.Add;

            flow.Begin();
            flow.Continue();
            flow.ItemHovered();
            flow.ItemGrabbed();
            flow.ReachedTargetBin();
            flow.ItemSorted(true);
            flow.Continue();

            CollectionAssert.AreEqual(new[]
            {
                TutorialStep.Controllers, TutorialStep.PointAtItem, TutorialStep.GrabItem, TutorialStep.FindBin,
                TutorialStep.DropInBin, TutorialStep.Scoring, TutorialStep.Completed,
            }, seen);
            Assert.IsTrue(flow.IsFinished);
        }

        [Test]
        public void ActionsForLaterSteps_DoNothingBeforeTheyAreTaught()
        {
            var flow = new TutorialFlow();
            flow.ItemGrabbed();
            flow.ItemSorted(true);
            Assert.AreEqual(TutorialStep.Prompt, flow.Step, "nothing happens before the player opts in");

            flow.Begin();
            flow.ItemHovered();
            flow.ItemSorted(true);
            Assert.AreEqual(TutorialStep.Controllers, flow.Step, "the ray/controller step must be acknowledged first");
        }

        [Test]
        public void GrabbingOrSortingEarly_SkipsAlreadyDemonstratedSteps()
        {
            var flow = new TutorialFlow();
            flow.Begin();
            flow.Continue();
            flow.ItemGrabbed(); // grabbed without an explicit hover event (e.g. near grab)
            Assert.AreEqual(TutorialStep.FindBin, flow.Step);

            flow.ItemSorted(true); // thrown straight into the bin
            Assert.AreEqual(TutorialStep.Scoring, flow.Step);
        }

        [Test]
        public void WrongBin_KeepsTheStepAndCountsTheAttempt()
        {
            var flow = new TutorialFlow();
            flow.Begin();
            flow.Continue();
            flow.ItemGrabbed();
            int notifications = 0;
            flow.StepChanged += _ => notifications++;

            flow.ItemSorted(false);

            Assert.AreEqual(TutorialStep.FindBin, flow.Step);
            Assert.AreEqual(1, flow.WrongAttempts);
            Assert.IsTrue(flow.LastSortWasWrong);
            Assert.AreEqual(1, notifications, "the panel must refresh with a hint");
        }

        [Test]
        public void DroppingTheItem_ReturnsToGrabStep_AndNeverLocks()
        {
            var flow = new TutorialFlow();
            flow.Begin();
            flow.Continue();
            flow.ItemGrabbed();
            flow.ReachedTargetBin();

            flow.ItemDropped();
            Assert.AreEqual(TutorialStep.GrabItem, flow.Step);

            flow.ItemGrabbed();
            flow.ItemSorted(true);
            Assert.AreEqual(TutorialStep.Scoring, flow.Step);
        }

        [Test]
        public void Exit_WorksFromPromptAndFromEveryRunningStep()
        {
            for (int stop = 0; stop <= 6; stop++)
            {
                var flow = new TutorialFlow();
                if (stop >= 1) flow.Begin();
                if (stop >= 2) flow.Continue();
                if (stop >= 3) flow.ItemHovered();
                if (stop >= 4) flow.ItemGrabbed();
                if (stop >= 5) flow.ReachedTargetBin();
                if (stop >= 6) flow.ItemSorted(true);

                flow.Exit();
                Assert.AreEqual(TutorialStep.Exited, flow.Step, $"exit from step {stop}");
                Assert.IsFalse(flow.IsRunning);
            }
        }

        [Test]
        public void FinishedFlow_IgnoresFurtherInput()
        {
            var flow = new TutorialFlow();
            flow.Begin();
            flow.Exit();
            flow.Begin();
            flow.Continue();
            flow.ItemSorted(true);
            Assert.AreEqual(TutorialStep.Exited, flow.Step);
        }
    }

    public sealed class TutorialProgressTests
    {
        [SetUp]
        public void SetUp() => MenuSettings.Store = new MemoryMenuStore();

        [TearDown]
        public void TearDown() => MenuSettings.Store = new MemoryMenuStore();

        [Test]
        public void FirstVisit_OffersTheTutorial()
        {
            Assert.IsTrue(TutorialProgress.ShouldOfferOnEntry);
            Assert.IsFalse(TutorialProgress.IsCompleted);
        }

        [Test]
        public void Skipping_IsRemembered_AndNotOfferedAgain()
        {
            TutorialProgress.MarkOffered();
            Assert.IsFalse(TutorialProgress.ShouldOfferOnEntry);
            Assert.IsFalse(TutorialProgress.IsCompleted);
        }

        [Test]
        public void Completing_IsRemembered_AndNotOfferedAgain()
        {
            TutorialProgress.MarkCompleted();
            Assert.IsTrue(TutorialProgress.IsCompleted);
            Assert.IsFalse(TutorialProgress.ShouldOfferOnEntry);
        }

        [Test]
        public void ReplayRequest_IsConsumedExactlyOnce()
        {
            TutorialProgress.MarkCompleted();
            TutorialProgress.RequestReplay();
            Assert.IsTrue(TutorialProgress.ConsumeReplayRequest());
            Assert.IsFalse(TutorialProgress.ConsumeReplayRequest());
            Assert.IsTrue(TutorialProgress.IsCompleted, "replaying does not forget completion");
        }

        [Test]
        public void MenuProgressReset_OffersTheTutorialAgain()
        {
            TutorialProgress.MarkCompleted();
            var catalog = UnityEngine.ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.SetEntries(new List<LevelEntry>());
            MenuProgress.ResetAll(catalog);
            UnityEngine.Object.DestroyImmediate(catalog);
            Assert.IsTrue(TutorialProgress.ShouldOfferOnEntry);
        }
    }
}
