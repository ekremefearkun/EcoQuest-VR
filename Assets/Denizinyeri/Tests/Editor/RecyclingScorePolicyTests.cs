using NUnit.Framework;
using UnityEngine;

namespace Denizinyeri.Recycling.Tests
{
    public sealed class RecyclingScorePolicyTests
    {
        [TestCase(1, 100)]
        [TestCase(2, 125)]
        [TestCase(3, 150)]
        [TestCase(5, 200)]
        [TestCase(99, 200)]
        public void CorrectScore_UsesCappedComboBonus(int combo, int expectedScore)
        {
            Assert.That(RecyclingScorePolicy.CalculateCorrectScore(combo), Is.EqualTo(expectedScore));
        }

        [Test]
        public void Accuracy_IncludesIncorrectAttempts()
        {
            Assert.That(RecyclingScorePolicy.CalculateAccuracy(8, 2), Is.EqualTo(0.8f).Within(0.001f));
        }

        [TestCase(0.69f, 60f, 120f, 1)]
        [TestCase(0.80f, 60f, 120f, 2)]
        [TestCase(0.95f, 121f, 120f, 2)]
        [TestCase(0.95f, 90f, 120f, 3)]
        public void Stars_RespectAccuracyAndSoftTimeTarget(float accuracy, float elapsed, float target, int expectedStars)
        {
            Assert.That(RecyclingScorePolicy.CalculateStars(accuracy, elapsed, target), Is.EqualTo(expectedStars));
        }

        [Test]
        public void WasteItem_SortAttemptLockPreventsDuplicateTriggerProcessing()
        {
            GameObject gameObject = new("Waste item test");
            try
            {
                WasteItem item = gameObject.AddComponent<WasteItem>();

                Assert.That(item.TryBeginSortAttempt(), Is.True);
                Assert.That(item.TryBeginSortAttempt(), Is.False);

                item.ReturnToSpawn();
                Assert.That(item.TryBeginSortAttempt(), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
