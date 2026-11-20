using System;

namespace Denizinyeri.Menu
{
    public enum TutorialStep
    {
        Prompt = 0,      // welcome: play tutorial or skip
        Controllers = 1, // meet the controller rays (press CONTINUE with a ray)
        PointAtItem = 2, // point the ray at the practice item
        GrabItem = 3,    // grab it (grip)
        FindBin = 4,     // carry it to the bin of its category
        DropInBin = 5,   // release it into the bin
        Scoring = 6,     // short explanation of score / level completion
        Completed = 7,
        Exited = 8,
    }

    /// <summary>
    /// Order and rules of the tutorial, independent of Unity objects so every transition is
    /// unit-testable. Inputs only ever move forward (or exit); wrong actions never block:
    /// a wrong bin keeps the current step, dropping the item sends the player back to "grab",
    /// and grabbing/sorting early simply skips the steps that were already demonstrated.
    /// </summary>
    public sealed class TutorialFlow
    {
        public const int PracticeStepCount = 6;

        public TutorialStep Step { get; private set; } = TutorialStep.Prompt;
        public int WrongAttempts { get; private set; }
        public bool LastSortWasWrong { get; private set; }

        public bool IsRunning => Step >= TutorialStep.Controllers && Step <= TutorialStep.Scoring;
        public bool IsFinished => Step == TutorialStep.Completed || Step == TutorialStep.Exited;

        /// <summary>1..6 while running, 0 otherwise.</summary>
        public int StepNumber => IsRunning ? (int)Step : 0;

        public event Action<TutorialStep> StepChanged;

        public void Begin()
        {
            if (Step == TutorialStep.Prompt)
                Set(TutorialStep.Controllers);
        }

        /// <summary>The panel's primary button (CONTINUE / START LEVEL).</summary>
        public void Continue()
        {
            if (Step == TutorialStep.Controllers)
                Set(TutorialStep.PointAtItem);
            else if (Step == TutorialStep.Scoring)
                Set(TutorialStep.Completed);
        }

        public void ItemHovered()
        {
            if (Step == TutorialStep.PointAtItem)
                Set(TutorialStep.GrabItem);
        }

        public void ItemGrabbed()
        {
            if (Step == TutorialStep.PointAtItem || Step == TutorialStep.GrabItem)
                Set(TutorialStep.FindBin);
        }

        /// <summary>The item was let go somewhere other than a bin.</summary>
        public void ItemDropped()
        {
            if (Step == TutorialStep.FindBin || Step == TutorialStep.DropInBin)
                Set(TutorialStep.GrabItem);
        }

        public void ReachedTargetBin()
        {
            if (Step == TutorialStep.FindBin)
                Set(TutorialStep.DropInBin);
        }

        public void ItemSorted(bool correct)
        {
            if (!IsRunning || Step < TutorialStep.PointAtItem)
                return;

            if (!correct)
            {
                WrongAttempts++;
                LastSortWasWrong = true;
                StepChanged?.Invoke(Step); // same step, refreshed hint
                return;
            }

            Set(TutorialStep.Scoring);
        }

        /// <summary>Leave at any time (prompt "skip" or "quit tutorial").</summary>
        public void Exit()
        {
            if (!IsFinished)
                Set(TutorialStep.Exited);
        }

        private void Set(TutorialStep step)
        {
            if (Step == step)
                return;
            Step = step;
            LastSortWasWrong = false;
            StepChanged?.Invoke(step);
        }
    }
}
