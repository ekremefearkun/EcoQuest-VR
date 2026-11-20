using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Denizinyeri.Recycling
{
    /// <summary>Tamamlanan bir turun sonucu. Menu bunu kaydedip en iyi skoru gosterir.</summary>
    public readonly struct RoundResult
    {
        public RoundResult(int score, int stars, float accuracy, float elapsedSeconds, int correctCount, int incorrectCount)
        {
            Score = score;
            Stars = stars;
            Accuracy = accuracy;
            ElapsedSeconds = elapsedSeconds;
            CorrectCount = correctCount;
            IncorrectCount = incorrectCount;
        }

        public int Score { get; }
        public int Stars { get; }
        public float Accuracy { get; }
        public float ElapsedSeconds { get; }
        public int CorrectCount { get; }
        public int IncorrectCount { get; }
    }

    [DisallowMultipleComponent]
    [RequireComponent(typeof(RecyclingFeedbackAudio))]
    public sealed class RecyclingGameManager : MonoBehaviour
    {
        [Header("World-space UI")]
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text instructionText;
        [SerializeField] private RecyclingFeedbackAudio feedbackAudio;

        [Header("Round")]
        [SerializeField, Min(1f)] private float threeStarTargetSeconds = 120f;
        [SerializeField] private bool allowKeyboardReset = true;

        [SerializeField, Tooltip("Atanirsa tur basinda atiklar spawn noktalarinda yeniden dogar. Bos birakilirsa sahneye elle konmus atiklar kullanilir.")]
        private WasteSpawner spawner;

        private readonly List<WasteItem> items = new();
        private int correctCount;
        private int incorrectCount;
        private int combo;
        private int score;
        private float roundStartTime;
        private bool roundComplete;
        private int displayedScore = -1;
        private int displayedCombo = -1;
        private int displayedCorrect = -1;
        private int displayedIncorrect = -1;
        private int displayedTotal = -1;
        private int displayedSeconds = -1;

        public int CorrectCount => correctCount;
        public int IncorrectCount => incorrectCount;
        public int Score => score;
        public int Combo => combo;
        public int TotalItemCount => items.Count;
        public bool IsRoundComplete => roundComplete;

        /// <summary>Tur bittiginde bir kez tetiklenir; menu skoru bu olaydan kaydeder.</summary>
        public event Action<RoundResult> RoundCompleted;

        /// <summary>
        /// Uc yildiz icin hedeflenen sure. Menudeki zorluk ayari bunu disaridan
        /// degistirir; boylece oyun kodu menu paketine bagimli olmaz.
        /// </summary>
        public void SetThreeStarTarget(float seconds)
        {
            threeStarTargetSeconds = Mathf.Max(1f, seconds);
        }

        private void Awake()
        {
            if (feedbackAudio == null)
                feedbackAudio = GetComponent<RecyclingFeedbackAudio>();
        }

        private void Start()
        {
            BeginRound();
        }

        private void Update()
        {
            if (allowKeyboardReset && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
                BeginRound();

            if (!roundComplete)
                UpdateScoreboard();
        }

        public void Configure(TMP_Text score, TMP_Text status, TMP_Text instruction)
        {
            scoreText = score;
            statusText = status;
            instructionText = instruction;
        }

        public void SetSpawner(WasteSpawner wasteSpawner)
        {
            spawner = wasteSpawner;
        }

        public void BeginRound()
        {
            // Spawner varsa once yeni atiklari dogur, sonra listeyi topla; sirasi
            // ters olursa tur bir onceki turun atiklariyla baslar.
            if (spawner != null)
                spawner.Respawn();

            RefreshItemList();
            foreach (WasteItem item in items)
                item.ReturnToSpawn();

            correctCount = 0;
            incorrectCount = 0;
            combo = 0;
            score = 0;
            roundComplete = false;
            roundStartTime = Time.time;

            SetStatus("Atıkları doğru kutulara bırak.", Color.white);
            if (instructionText != null)
                instructionText.text = "Tut veya uzaktan çek • Kutunun içine bırak • R: turu sıfırla";
            UpdateScoreboard();
        }

        public void TrySort(WasteItem item, RecycleBin targetBin)
        {
            if (roundComplete || item == null || targetBin == null || item.IsPractice || !item.TryBeginSortAttempt())
                return;

            if (item.Category == targetBin.AcceptedCategory)
            {
                combo++;
                correctCount++;
                int earnedScore = RecyclingScorePolicy.CalculateCorrectScore(combo);
                score += earnedScore;
                item.Accept(targetBin.AcceptDestination);
                targetBin.ShowFeedback(true);
                feedbackAudio?.PlayCorrect();
                SetStatus($"Doğru! {item.DisplayName}  +{earnedScore}", item.Category.ToDisplayColor());

                if (correctCount >= items.Count)
                    CompleteRound();
            }
            else
            {
                incorrectCount++;
                combo = 0;
                item.Reject(targetBin.GetRejectDirection(item.transform.position));
                targetBin.ShowFeedback(false);
                feedbackAudio?.PlayIncorrect();
                SetStatus($"{item.DisplayName}, {item.Category.ToTurkishName()} kutusuna gitmeli.", new Color(1f, 0.35f, 0.2f));
            }

            UpdateScoreboard();
        }

        private void CompleteRound()
        {
            roundComplete = true;
            float elapsed = Time.time - roundStartTime;
            float accuracy = RecyclingScorePolicy.CalculateAccuracy(correctCount, incorrectCount);
            int stars = RecyclingScorePolicy.CalculateStars(accuracy, elapsed, threeStarTargetSeconds);
            string starText = $"{stars}/3 YILDIZ";
            feedbackAudio?.PlayRoundComplete();
            SetStatus($"Demo tamamlandı!  {starText}  Doğruluk %{accuracy * 100f:0}", new Color(0.25f, 1f, 0.45f));
            if (instructionText != null)
                instructionText.text = "Tekrar oynamak için klavyeden R tuşuna bas.";

            RoundCompleted?.Invoke(new RoundResult(score, stars, accuracy, elapsed, correctCount, incorrectCount));
        }

        private void RefreshItemList()
        {
            items.Clear();
            foreach (WasteItem item in FindObjectsByType<WasteItem>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!item.IsPractice)
                    items.Add(item);
            }
            items.Sort((left, right) => string.CompareOrdinal(left.name, right.name));
        }

        private void UpdateScoreboard()
        {
            if (scoreText == null)
                return;

            float elapsed = Mathf.Max(0f, Time.time - roundStartTime);

            // Rebuilding the TMP string every frame allocates garbage and forces a mesh
            // rebuild; only do it when something visible actually changed.
            int elapsedSeconds = Mathf.RoundToInt(elapsed);
            if (score == displayedScore && combo == displayedCombo && correctCount == displayedCorrect &&
                incorrectCount == displayedIncorrect && items.Count == displayedTotal && elapsedSeconds == displayedSeconds)
            {
                return;
            }

            displayedScore = score;
            displayedCombo = combo;
            displayedCorrect = correctCount;
            displayedIncorrect = incorrectCount;
            displayedTotal = items.Count;
            displayedSeconds = elapsedSeconds;

            scoreText.text =
                $"PUAN  {score:0000}     KALAN  {Mathf.Max(0, items.Count - correctCount)}/{items.Count}\n" +
                $"SERİ  x{combo}        HATA  {incorrectCount}        SÜRE  {elapsed:0}s";
        }

        private void SetStatus(string message, Color color)
        {
            if (statusText == null)
                return;

            statusText.text = message;
            statusText.color = color;
        }
    }
}
