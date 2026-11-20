using System.Collections;
using System.Linq;
using Denizinyeri.Recycling;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Denizinyeri.Menu.Tests
{
    /// <summary>
    /// End-to-end tutorial scenarios in the real first level (ClassScene) and main menu
    /// (LoginScene). Panel buttons are pressed through their real onClick, XR hover/select are
    /// raised through the practice item's interactable events, and sorting happens by moving
    /// the item into the bin's physical trigger.
    /// </summary>
    public sealed class TutorialPlayModeTests
    {
        private const string FirstLevel = "ClassScene";

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // No headset in CI/batch: XR runtime init errors are expected and not what we test.
            LogAssert.ignoreFailingMessages = true;
            MenuSettings.Store = new MemoryMenuStore();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            MenuSettings.Store = new PlayerPrefsMenuStore();
        }

        private static IEnumerator LoadScene(string name)
        {
            LogAssert.ignoreFailingMessages = true; // reset by the framework per test; no headset here
            SceneManager.LoadScene(name, LoadSceneMode.Single);
            for (int i = 0; i < 30 && SceneManager.GetActiveScene().name != name; i++)
                yield return null;
            for (int i = 0; i < 10; i++)
                yield return null; // let Start() of every component run
        }

        private static TutorialController Controller() => Object.FindFirstObjectByType<TutorialController>();
        private static RecyclingGameManager Manager() => Object.FindFirstObjectByType<RecyclingGameManager>();

        private static IEnumerator MoveInto(WasteItem item, Collider target)
        {
            var body = item.GetComponent<Rigidbody>();
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = target.bounds.center;
            item.transform.position = target.bounds.center;
            Physics.SyncTransforms();
            body.WakeUp();
            for (int i = 0; i < 6; i++)
                yield return new WaitForFixedUpdate();
            yield return null;
        }

        // Scenario 1 + 2 + 7: first visit offers, skip goes straight to play, not offered again.
        [UnityTest]
        public IEnumerator FirstVisit_OffersTutorial_SkipStartsLevel_AndIsNotOfferedAgain()
        {
            yield return LoadScene(FirstLevel);
            TutorialController controller = Controller();
            Assert.IsNotNull(controller, "tutorial controller missing from the first level");
            Assert.IsTrue(controller.IsPanelVisible, "first visit must show the welcome panel");
            Assert.AreEqual(TutorialStep.Prompt, controller.Flow.Step);
            Assert.IsTrue(controller.Panel.SecondaryButton.gameObject.activeSelf, "skip must be available");

            controller.Panel.SecondaryButton.onClick.Invoke(); // "ALIŞTIRMAYI GEÇ"
            yield return null;

            Assert.AreEqual(TutorialStep.Exited, controller.Flow.Step);
            Assert.IsFalse(controller.IsPanelVisible);
            Assert.IsNull(controller.PracticeItem);
            Assert.IsTrue(TutorialProgress.HasBeenOffered);
            Assert.IsFalse(TutorialProgress.IsCompleted);
            Assert.AreEqual(8, Manager().TotalItemCount, "normal level runs with its own items");

            yield return LoadScene(FirstLevel);
            Assert.IsFalse(Controller().IsPanelVisible, "answered once -> not offered again");
        }

        // Scenario 1 + 3 + 4 + 6 + 7: full tutorial in order, wrong bin does not block,
        // practice never scores, completion is saved and normal play continues.
        [UnityTest]
        public IEnumerator Tutorial_RunsInOrder_WrongBinDoesNotBlock_PracticeIsNotScored()
        {
            yield return LoadScene(FirstLevel);
            TutorialController controller = Controller();
            RecyclingGameManager manager = Manager();

            controller.Panel.PrimaryButton.onClick.Invoke(); // "ALIŞTIRMA YAP"
            yield return null;
            Assert.AreEqual(TutorialStep.Controllers, controller.Flow.Step);
            WasteItem practice = controller.PracticeItem;
            Assert.IsNotNull(practice, "a practice item must be spawned");
            Assert.IsTrue(practice.IsPractice);
            Assert.AreEqual(8, manager.TotalItemCount, "practice item is not part of the level");

            controller.Panel.PrimaryButton.onClick.Invoke(); // "DEVAM"
            yield return null;
            Assert.AreEqual(TutorialStep.PointAtItem, controller.Flow.Step);
            Assert.IsFalse(controller.Panel.PrimaryButton.gameObject.activeSelf, "action steps are completed by doing, not clicking");
            Assert.IsTrue(controller.Panel.SecondaryButton.gameObject.activeSelf, "quit must stay available");
            yield return null;
            Assert.IsNotNull(GameObject.Find("TutorialMarker"), "highlight arrow must point at the practice item");

            var grab = practice.GetComponent<XRGrabInteractable>();
            grab.hoverEntered.Invoke(new HoverEnterEventArgs());
            yield return null;
            Assert.AreEqual(TutorialStep.GrabItem, controller.Flow.Step);

            grab.selectEntered.Invoke(new SelectEnterEventArgs());
            yield return null;
            // The first level starts beside the recycling corner, so "find the bin" may complete at once.
            Assert.That(controller.Flow.Step, Is.EqualTo(TutorialStep.FindBin).Or.EqualTo(TutorialStep.DropInBin));
            TutorialStep carrying = controller.Flow.Step;

            // Wrong bin: rejected, hint shown, step kept, level counters untouched.
            RecycleBin wrong = Object.FindObjectsByType<RecycleBin>(FindObjectsSortMode.None)
                .First(b => b.isActiveAndEnabled && b.AcceptedCategory != practice.Category);
            yield return MoveInto(practice, wrong.GetComponent<Collider>());
            Assert.AreEqual(1, controller.Flow.WrongAttempts);
            Assert.AreEqual(carrying, controller.Flow.Step, "a wrong bin keeps the current step");
            StringAssert.Contains("yanlış", controller.Panel.Body);
            Assert.AreEqual(0, manager.IncorrectCount, "practice mistakes are not level mistakes");

            yield return new WaitForSeconds(0.8f); // reject lock ends

            RecycleBin target = controller.TargetBin;
            Assert.IsNotNull(target);
            Assert.AreEqual(practice.Category, target.AcceptedCategory);
            practice.GetComponent<Rigidbody>().position = target.transform.position + Vector3.up * 1.2f;
            practice.transform.position = target.transform.position + Vector3.up * 1.2f;
            yield return null;
            yield return null;
            Assert.AreEqual(TutorialStep.DropInBin, controller.Flow.Step);

            yield return MoveInto(practice, target.GetComponent<Collider>());
            Assert.AreEqual(TutorialStep.Scoring, controller.Flow.Step);
            Assert.AreEqual(0, manager.CorrectCount, "practice success is not level score");
            Assert.AreEqual(0, manager.Score);

            controller.Panel.PrimaryButton.onClick.Invoke(); // "BÖLÜME BAŞLA"
            yield return null;
            yield return null;
            Assert.AreEqual(TutorialStep.Completed, controller.Flow.Step);
            Assert.IsTrue(TutorialProgress.IsCompleted);
            Assert.IsNull(controller.PracticeItem, "practice item cleaned up");
            Assert.IsNull(GameObject.Find("TutorialMarker"), "highlight cleaned up");
            Assert.IsFalse(manager.IsRoundComplete);
            Assert.AreEqual(8, manager.TotalItemCount);

            yield return LoadScene(FirstLevel);
            Assert.IsFalse(Controller().IsPanelVisible, "completed tutorial is not forced again");
        }

        // Scenario 4: dropping the item mid-way sends the player back to "grab", never locks.
        [UnityTest]
        public IEnumerator DroppingItem_ReturnsToGrabStep()
        {
            yield return LoadScene(FirstLevel);
            TutorialController controller = Controller();
            controller.StartTutorial();
            controller.ContinueStep();
            var grab = controller.PracticeItem.GetComponent<XRGrabInteractable>();
            grab.selectEntered.Invoke(new SelectEnterEventArgs());
            yield return null;
            Assert.That(controller.Flow.Step, Is.EqualTo(TutorialStep.FindBin).Or.EqualTo(TutorialStep.DropInBin));

            grab.selectExited.Invoke(new SelectExitEventArgs());
            yield return new WaitForSeconds(1.6f);
            Assert.AreEqual(TutorialStep.GrabItem, controller.Flow.Step);
        }

        // Scenario 5: quitting mid-tutorial goes to normal play and leaves nothing behind.
        [UnityTest]
        public IEnumerator QuitDuringTutorial_GoesToNormalPlay()
        {
            yield return LoadScene(FirstLevel);
            TutorialController controller = Controller();
            controller.Panel.PrimaryButton.onClick.Invoke();
            yield return null;
            controller.Panel.PrimaryButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(TutorialStep.PointAtItem, controller.Flow.Step);

            controller.Panel.SecondaryButton.onClick.Invoke(); // "ALIŞTIRMAYI BIRAK"
            yield return null;
            yield return null;

            Assert.AreEqual(TutorialStep.Exited, controller.Flow.Step);
            Assert.IsNull(controller.PracticeItem);
            Assert.IsNull(GameObject.Find("Alistirma_Atigi"));
            Assert.IsNull(GameObject.Find("TutorialMarker"));
            Assert.IsFalse(controller.IsPanelVisible);
            Assert.IsFalse(TutorialProgress.IsCompleted);
            Assert.IsTrue(TutorialProgress.HasBeenOffered);
            Assert.AreEqual(8, Manager().TotalItemCount);
        }

        // Visual check (opt-in): set TUTORIAL_CAPTURE_DIR to save what the player sees.
        [UnityTest]
        public IEnumerator Capture_PlayerViewOfTutorial()
        {
            string folder = System.Environment.GetEnvironmentVariable("TUTORIAL_CAPTURE_DIR");
            if (string.IsNullOrEmpty(folder))
            {
                Assert.Ignore("TUTORIAL_CAPTURE_DIR not set");
                yield break;
            }

            yield return LoadScene(FirstLevel);
            TutorialController controller = Controller();
            Camera eye = Camera.main;
            Assert.IsNotNull(eye);

            void Save(string name)
            {
                var rt = new RenderTexture(1280, 720, 24) { antiAliasing = 4 };
                RenderTexture previous = eye.targetTexture;
                eye.targetTexture = rt;
                eye.Render();
                eye.targetTexture = previous;
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), tex.EncodeToPNG());
                Object.Destroy(tex);
                rt.Release();
            }

            yield return new WaitForSeconds(1f);
            Save("tutorial_1_welcome");

            controller.StartTutorial();
            controller.ContinueStep();
            yield return new WaitForSeconds(1f);
            eye.transform.rotation = Quaternion.LookRotation(controller.PracticeItem.transform.position - eye.transform.position);
            yield return new WaitForSeconds(0.2f);
            Save("tutorial_2_point_at_item");

            controller.PracticeItem.GetComponent<XRGrabInteractable>().selectEntered.Invoke(new SelectEnterEventArgs());
            yield return new WaitForSeconds(0.3f);
            controller.Panel.Recenter(true);
            yield return null;
            Save("tutorial_3_carry_to_bin");
            eye.transform.rotation = Quaternion.LookRotation(controller.TargetBin.transform.position - eye.transform.position);
            yield return new WaitForSeconds(0.2f);
            Save("tutorial_4_target_bin");
        }

        // Scenario 8: replay from the main menu button starts the tutorial directly.
        [UnityTest]
        public IEnumerator MainMenuReplayButton_StartsTutorialInFirstLevel()
        {
            TutorialProgress.MarkCompleted();
            yield return LoadScene("LoginScene");

            Button replay = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(b => b.name == "Dugme_Alistirma");
            Assert.IsNotNull(replay, "replay tutorial button missing from the main menu");

            replay.onClick.Invoke();
            float timeout = Time.realtimeSinceStartup + 20f;
            while (SceneManager.GetActiveScene().name != FirstLevel && Time.realtimeSinceStartup < timeout)
                yield return null;
            for (int i = 0; i < 10; i++)
                yield return null;

            Assert.AreEqual(FirstLevel, SceneManager.GetActiveScene().name);
            TutorialController controller = Controller();
            Assert.AreEqual(TutorialStep.Controllers, controller.Flow.Step, "replay skips the prompt and starts at step 1");
            Assert.IsFalse(TutorialProgress.IsReplayRequested, "the request is consumed");

            yield return LoadScene(FirstLevel);
            Assert.IsFalse(Controller().IsPanelVisible, "a single replay does not make the tutorial mandatory");
        }
    }
}
