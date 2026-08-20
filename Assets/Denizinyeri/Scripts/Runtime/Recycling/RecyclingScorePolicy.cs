using UnityEngine;

namespace Denizinyeri.Recycling
{
    public static class RecyclingScorePolicy
    {
        public const int BaseCorrectScore = 100;
        public const int ComboStepScore = 25;
        public const int MaximumComboBonus = 100;

        public static int CalculateCorrectScore(int combo)
        {
            int safeCombo = Mathf.Max(1, combo);
            int comboBonus = Mathf.Min((safeCombo - 1) * ComboStepScore, MaximumComboBonus);
            return BaseCorrectScore + comboBonus;
        }

        public static float CalculateAccuracy(int correctCount, int incorrectCount)
        {
            int attemptCount = Mathf.Max(0, correctCount) + Mathf.Max(0, incorrectCount);
            return attemptCount == 0 ? 1f : Mathf.Clamp01((float)Mathf.Max(0, correctCount) / attemptCount);
        }

        public static int CalculateStars(float accuracy, float elapsedSeconds, float targetSeconds)
        {
            if (accuracy < 0.7f)
                return 1;

            bool completedNearTarget = targetSeconds <= 0f || elapsedSeconds <= targetSeconds;
            return accuracy >= 0.9f && completedNearTarget ? 3 : 2;
        }
    }
}
