using System.Collections;
using System.Globalization;
using System.Linq;
using Denizinyeri.Recycling;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Denizinyeri.Menu
{
    /// <summary>
    /// Optional, hands-on tutorial for the first level. Never locks movement or the level:
    ///  - first visit: a welcome panel offers "do the tutorial" / "skip" (answered once, remembered);
    ///  - the tutorial teaches with a dedicated practice item that the bins judge but the round
    ///    never scores, so tutorial and level scoring cannot mix;
    ///  - "quit tutorial" is on every step; finishing or quitting removes every temporary object
    ///    and (if the player has not sorted anything yet) restarts the round clock;
    ///  - the main menu can request a replay (<see cref="TutorialProgress.RequestReplay"/>).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TutorialController : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset font;
        [SerializeField, Tooltip("Rounded 9-slice sprite for the panel and buttons (UGUI default UISprite).")]
        private Sprite panelSprite;
        [SerializeField, Tooltip("Unlit material for the floating target arrow.")]
        private Material markerMaterial;
        [SerializeField] private WasteCategory preferredCategory = WasteCategory.Plastic;
        [SerializeField, Min(0.5f)] private float binReachDistance = 2f;
        [SerializeField, Min(0.2f)] private float dropGraceSeconds = 1.2f;
        [SerializeField, Min(1f)] private float completionNoticeSeconds = 4f;

        private static readonly CultureInfo Turkish = new("tr-TR");

        private readonly TutorialFlow flow = new();
        private RecyclingGameManager manager;
        private RecyclingFeedbackAudio feedbackAudio;
        private Transform head;
        private Camera headCamera;
        private TutorialPanel panel;
        private WasteItem template;
        private WasteItem practiceItem;
        private XRGrabInteractable practiceGrab;
        private RecycleBin targetBin;
        private Transform marker;
        private AudioSource audioSource;
        private AudioClip stepClip;
        private Coroutine dropRoutine;
        private bool started;
        private float lastWrongTime = -100f;

        public TutorialFlow Flow => flow;
        public TutorialPanel Panel => panel;
        public WasteItem PracticeItem => practiceItem;
        public RecycleBin TargetBin => targetBin;
        public bool IsPanelVisible => panel != null && panel.gameObject.activeInHierarchy;

        private void Awake()
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
            stepClip = CreateChime();
        }

        private void Start()
        {
            manager = FindFirstObjectByType<RecyclingGameManager>();
            if (manager != null)
                manager.TryGetComponent(out feedbackAudio);

            XROrigin origin = FindFirstObjectByType<XROrigin>();
            headCamera = origin != null && origin.Camera != null ? origin.Camera : Camera.main;
            head = headCamera != null ? headCamera.transform : transform;

            flow.StepChanged += OnStepChanged;
            RecycleBin.PracticeSorted += OnPracticeSorted;
            started = true;

            if (TutorialProgress.ConsumeReplayRequest())
            {
                EnsurePanel();
                StartTutorial();
            }
            else if (TutorialProgress.ShouldOfferOnEntry)
            {
                EnsurePanel();
                ShowPrompt();
            }
        }

        private void OnDestroy()
        {
            RecycleBin.PracticeSorted -= OnPracticeSorted;
            flow.StepChanged -= OnStepChanged;
            CleanupTemporaryObjects();
            if (panel != null)
                Destroy(panel.gameObject);
            if (stepClip != null)
                Destroy(stepClip);
        }

        // ------------------------------------------------------------- choices (UI + tests)

        /// <summary>Welcome panel: "do the tutorial".</summary>
        public void StartTutorial()
        {
            if (!started || flow.IsRunning)
                return;
            TutorialProgress.MarkOffered();
            EnsurePanel();
            flow.Begin();
        }

        /// <summary>Welcome panel: "skip". Goes straight to normal play.</summary>
        public void SkipTutorial()
        {
            TutorialProgress.MarkOffered();
            flow.Exit();
        }

        public void ContinueStep() => flow.Continue();

        /// <summary>Quit button, available on every step.</summary>
        public void QuitTutorial() => flow.Exit();

        // ------------------------------------------------------------- step presentation

        private void ShowPrompt()
        {
            panel.Show("ECOQUEST · İLK BÖLÜM", "Hoş geldin!",
                "Oyunu ilk kez mi oynuyorsun? Kısa bir alıştırmayla çöpleri ışınla almayı ve doğru kutuya atmayı öğren. Yaklaşık 2 dakika sürer.",
                "ALIŞTIRMA YAP", StartTutorial, "ALIŞTIRMAYI GEÇ", SkipTutorial);
            panel.Recenter(true);
        }

        private void OnStepChanged(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Controllers:
                    SpawnPracticeItem();
                    Present("Kontrolcülerin",
                        "Her kontrolcüden bir ışın çıkar. Işını aşağıdaki DEVAM düğmesine doğrult ve tetiğe bas.",
                        "DEVAM");
                    panel.Recenter(true);
                    break;
                case TutorialStep.PointAtItem:
                    Present("Işını çöpe doğrult", $"Ok ile işaretlenen {ItemName()} atığa ışınını tut.");
                    break;
                case TutorialStep.GrabItem:
                    Present(flow.WrongAttempts > 0 ? "Çöpü tekrar al" : "Çöpü al",
                        WrongHint() ?? "Işın çöpün üzerindeyken kavrama (yan) tuşuna bas ve basılı tut. Yakındaysan elinle de tutabilirsin.");
                    break;
                case TutorialStep.FindBin:
                    Present("Doğru kutuyu bul", WrongHint() ?? $"Bu bir {CategoryName()} atık. {CategoryName()} atıklar {BinColor()} kutuya gider. İşaretli kutuya yaklaş.");
                    break;
                case TutorialStep.DropInBin:
                    Present("Kutuya bırak", WrongHint() ?? "Çöpü kutunun ağzına götür ve tuşu bırak. Yakından fırlatabilirsin de.");
                    break;
                case TutorialStep.Scoring:
                    if (feedbackAudio != null) feedbackAudio.PlayCorrect();
                    Present("Harika, doğru kutu!",
                        "Her doğru atık puan kazandırır; art arda doğrular seri bonusu verir. Yanlış kutu çevreyi kirletir. Tüm atıkları ayırınca bölüm biter.",
                        "BÖLÜME BAŞLA");
                    panel.Recenter(true);
                    break;
                case TutorialStep.Completed:
                    Finish(true);
                    return;
                case TutorialStep.Exited:
                    Finish(false);
                    return;
            }

            if (flow.LastSortWasWrong)
                if (feedbackAudio != null) feedbackAudio.PlayIncorrect();
            else
                audioSource.PlayOneShot(stepClip, 0.6f);
        }

        private void Present(string heading, string text, string primary = null)
        {
            panel.Show($"ALIŞTIRMA · ADIM {flow.StepNumber} / {TutorialFlow.PracticeStepCount}", heading, text,
                primary, ContinueStep, "ALIŞTIRMAYI BIRAK", QuitTutorial, flow.LastSortWasWrong);
        }

        // Keep the "wrong bin" explanation up for a few seconds even after the step moves on.
        private string WrongHint() => flow.LastSortWasWrong || Time.time - lastWrongTime < 8f
            ? $"O kutu yanlıştı. {CategoryName()} atıklar {BinColor()} kutuya gider. Çöpü al ve işaretli kutuyu dene."
            : null;

        private void Finish(bool completed)
        {
            if (completed)
                TutorialProgress.MarkCompleted();
            else
                TutorialProgress.MarkOffered();

            CleanupTemporaryObjects();

            // Start the level clock fresh, but never undo real sorting the player already did.
            if (manager != null && manager.CorrectCount == 0 && manager.IncorrectCount == 0 && !manager.IsRoundComplete)
                manager.BeginRound();

            if (panel == null)
                return;

            if (completed)
            {
                int total = manager != null ? manager.TotalItemCount : 0;
                panel.Show("ALIŞTIRMA TAMAMLANDI", "Bölüm başladı!",
                    total > 0 ? $"Sınıftaki {total} atığı doğru kutulara ayır. Başarılar!" : "Atıkları doğru kutulara ayır. Başarılar!",
                    null, null, null, null);
                StartCoroutine(HidePanelAfter(completionNoticeSeconds));
            }
            else
            {
                Destroy(panel.gameObject);
                panel = null;
            }
        }

        private IEnumerator HidePanelAfter(float seconds)
        {
            yield return new WaitForSecondsRealtime(seconds);
            if (panel != null)
                Destroy(panel.gameObject);
            panel = null;
        }

        // ------------------------------------------------------------- practice item & bins

        private void SpawnPracticeItem()
        {
            if (practiceItem != null)
                return;

            WasteItem[] candidates = FindObjectsByType<WasteItem>(FindObjectsSortMode.None)
                .Where(i => !i.IsPractice && !i.IsResolved && BinFor(i.Category, i.transform.position) != null)
                .ToArray();
            template = candidates.FirstOrDefault(i => i.Category == preferredCategory) ?? candidates.FirstOrDefault();
            if (template == null)
            {
                Debug.LogWarning("[Tutorial] No waste item with a matching bin found; tutorial steps 2-5 cannot be demonstrated.");
                return;
            }

            Vector3 position = PracticeSpawnPoint();
            Quaternion rotation = Quaternion.Euler(0f, head.eulerAngles.y + 90f, 0f);
            GameObject clone = Instantiate(template.gameObject, position, rotation);
            clone.name = "Alistirma_Atigi";
            clone.transform.localScale = template.transform.lossyScale; // same world size as the level's item
            clone.SetActive(true);
            practiceItem = clone.GetComponent<WasteItem>();
            practiceItem.MarkAsPractice();
            clone.transform.SetPositionAndRotation(position, rotation);
            practiceItem.CaptureSpawnPose();
            practiceItem.ReturnToSpawn(); // clears any state copied from the template
            if (clone.TryGetComponent(out Rigidbody body))
            {
                body.isKinematic = false;
                body.WakeUp();
            }

            practiceGrab = clone.GetComponent<XRGrabInteractable>();
            if (practiceGrab != null)
            {
                practiceGrab.hoverEntered.AddListener(OnPracticeHovered);
                practiceGrab.selectEntered.AddListener(OnPracticeGrabbed);
                practiceGrab.selectExited.AddListener(OnPracticeReleased);
            }

            targetBin = BinFor(practiceItem.Category, position);
            CreateMarker();
        }

        private Vector3 PracticeSpawnPoint()
        {
            Vector3 forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
            forward.Normalize();

            // 0.9 m ahead and a little to the right, below the panel; land on whatever surface is there.
            Vector3 desired = head.position + forward * 0.9f + Vector3.Cross(Vector3.up, forward) * 0.35f;
            if (Physics.Raycast(head.position, (desired - head.position).normalized, out RaycastHit wall,
                    Vector3.Distance(head.position, desired), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                desired = wall.point - forward * 0.25f;

            if (Physics.Raycast(desired + Vector3.up * 0.3f, Vector3.down, out RaycastHit ground, 4f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return ground.point + Vector3.up * 0.15f;
            return new Vector3(desired.x, head.position.y - 1.2f, desired.z);
        }

        private static RecycleBin BinFor(WasteCategory category, Vector3 near)
        {
            return FindObjectsByType<RecycleBin>(FindObjectsSortMode.None)
                .Where(b => b.isActiveAndEnabled && b.AcceptedCategory == category)
                .OrderBy(b => (b.transform.position - near).sqrMagnitude)
                .FirstOrDefault();
        }

        private void OnPracticeHovered(HoverEnterEventArgs args) => flow.ItemHovered();

        private void OnPracticeGrabbed(SelectEnterEventArgs args)
        {
            if (dropRoutine != null)
            {
                StopCoroutine(dropRoutine);
                dropRoutine = null;
            }
            flow.ItemGrabbed();
        }

        private void OnPracticeReleased(SelectExitEventArgs args)
        {
            // Let a throw or a drop above the bin reach the trigger before calling it a drop.
            if (dropRoutine != null)
                StopCoroutine(dropRoutine);
            dropRoutine = StartCoroutine(DropAfterGrace());
        }

        private IEnumerator DropAfterGrace()
        {
            yield return new WaitForSeconds(dropGraceSeconds);
            dropRoutine = null;
            if (practiceItem != null && !practiceItem.IsResolved && (practiceGrab == null || !practiceGrab.isSelected))
                flow.ItemDropped();
        }

        private void OnPracticeSorted(WasteItem item, RecycleBin bin, bool correct)
        {
            if (item != practiceItem)
                return;
            if (!correct)
            {
                lastWrongTime = Time.time;
                targetBin = BinFor(item.Category, item.transform.position) ?? targetBin;
            }
            flow.ItemSorted(correct);
        }

        private void Update()
        {
            if (!flow.IsRunning)
                return;

            if (practiceItem != null && !practiceItem.IsResolved)
            {
                // Lost item (fell out of the world / left far behind): bring it back, never soft-lock.
                Vector3 p = practiceItem.transform.position;
                if (p.y < head.position.y - 6f || (p - head.position).sqrMagnitude > 12f * 12f)
                {
                    Vector3 spawn = PracticeSpawnPoint();
                    practiceItem.transform.position = spawn;
                    practiceItem.CaptureSpawnPose();
                    practiceItem.ReturnToSpawn();
                }

                if (flow.Step == TutorialStep.FindBin && targetBin != null &&
                    Vector3.Distance(p, targetBin.transform.position) < binReachDistance)
                    flow.ReachedTargetBin();
            }

            UpdateMarker();
        }

        // ------------------------------------------------------------- highlight marker

        private void CreateMarker()
        {
            if (marker != null)
                return;
            var go = new GameObject("TutorialMarker");
            var mesh = new Mesh { name = "TutorialArrow" };
            // Downward-pointing four-sided arrow head, 14 cm wide, 20 cm tall.
            Vector3 tip = Vector3.zero;
            float h = 0.2f, r = 0.07f;
            Vector3[] ring = { new(-r, h, -r), new(r, h, -r), new(r, h, r), new(-r, h, r) };
            mesh.vertices = new[] { tip, ring[0], ring[1], ring[2], ring[3] };
            mesh.triangles = new[] { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4, 1, 2, 3, 1, 3, 4 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = markerMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            marker = go.transform;
            marker.gameObject.SetActive(false);
        }

        private void UpdateMarker()
        {
            if (marker == null)
                return;

            Transform target = flow.Step switch
            {
                TutorialStep.PointAtItem or TutorialStep.GrabItem => practiceItem != null ? practiceItem.transform : null,
                TutorialStep.FindBin or TutorialStep.DropInBin => targetBin != null ? targetBin.transform : null,
                _ => null,
            };

            if (target == null || (practiceGrab != null && practiceGrab.isSelected && target == practiceItem.transform))
            {
                marker.gameObject.SetActive(false);
                return;
            }

            float top = TopOf(target);
            marker.gameObject.SetActive(true);
            marker.position = new Vector3(target.position.x, top + 0.18f + Mathf.Sin(Time.time * 4f) * 0.04f, target.position.z);
            marker.rotation = Quaternion.Euler(0f, Time.time * 90f, 0f);
        }

        private static float TopOf(Transform target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0 && target.parent != null)
                renderers = target.parent.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
                return target.position.y + 0.3f;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return b.max.y;
        }

        private void CleanupTemporaryObjects()
        {
            if (dropRoutine != null)
            {
                StopCoroutine(dropRoutine);
                dropRoutine = null;
            }

            if (practiceGrab != null)
            {
                practiceGrab.hoverEntered.RemoveListener(OnPracticeHovered);
                practiceGrab.selectEntered.RemoveListener(OnPracticeGrabbed);
                practiceGrab.selectExited.RemoveListener(OnPracticeReleased);
                if (practiceGrab.isSelected && practiceGrab.interactionManager != null)
                    practiceGrab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)practiceGrab);
            }

            if (practiceItem != null)
            {
                practiceItem.gameObject.SetActive(false);
                Destroy(practiceItem.gameObject);
            }

            if (marker != null)
            {
                Destroy(marker.GetComponent<MeshFilter>().sharedMesh);
                Destroy(marker.gameObject);
            }

            practiceItem = null;
            practiceGrab = null;
            marker = null;
            targetBin = null;
        }

        // ------------------------------------------------------------- helpers

        private void EnsurePanel()
        {
            if (panel == null)
                panel = TutorialPanel.Create(head, headCamera, font, panelSprite);
        }

        private string CategoryName() =>
            (practiceItem != null ? practiceItem.Category : preferredCategory).ToTurkishName().ToUpper(Turkish);

        private string ItemName() => practiceItem != null ? practiceItem.DisplayName.ToLower(Turkish) : "işaretli";

        private string BinColor() => (practiceItem != null ? practiceItem.Category : preferredCategory) switch
        {
            WasteCategory.Paper => "MAVİ",
            WasteCategory.Plastic => "SARI",
            WasteCategory.Glass => "YEŞİL",
            WasteCategory.Metal => "KIRMIZI",
            WasteCategory.Organic => "KAHVERENGİ",
            _ => "GRİ",
        };

        private static AudioClip CreateChime()
        {
            const int rate = 22050;
            const float duration = 0.22f;
            int count = Mathf.CeilToInt(rate * duration);
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float f = t < duration * 0.45f ? 784f : 1046.5f; // G5 -> C6, soft "next step" cue
                float env = Mathf.Min(1f, t / 0.01f) * Mathf.Clamp01((duration - t) / 0.08f);
                samples[i] = Mathf.Sin(2f * Mathf.PI * f * t) * 0.35f * env;
            }

            AudioClip clip = AudioClip.Create("Tutorial step", count, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
