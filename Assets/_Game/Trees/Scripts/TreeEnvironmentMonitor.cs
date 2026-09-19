using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Reads EnvironmentHealthController.Health on a low-frequency timer (no per-frame Update())
// and notifies registered InteractiveTreeVisual instances only when the discretized stage
// actually changes. Never writes to EnvironmentHealthController or any other existing system.
[DisallowMultipleComponent]
public sealed class TreeEnvironmentMonitor : MonoBehaviour
{
    [SerializeField] private EnvironmentHealthController environmentHealth;
    [SerializeField] private TreeVisualStageSettings stageSettings;
    [SerializeField, Min(0.1f)] private float pollIntervalSeconds = 1f;

    private readonly List<InteractiveTreeVisual> registeredTrees = new();
    private int currentStage = -1;
    private Coroutine pollRoutine;

    private void OnEnable()
    {
        if (environmentHealth == null)
            environmentHealth = FindFirstObjectByType<EnvironmentHealthController>();

        pollRoutine = StartCoroutine(PollHealthRoutine());
    }

    private void OnDisable()
    {
        if (pollRoutine != null)
        {
            StopCoroutine(pollRoutine);
            pollRoutine = null;
        }
    }

    private IEnumerator PollHealthRoutine()
    {
        WaitForSeconds wait = new(pollIntervalSeconds);
        while (true)
        {
            CheckHealth();
            yield return wait;
        }
    }

    private void CheckHealth()
    {
        if (environmentHealth == null || stageSettings == null)
            return;

        int stage = stageSettings.GetStageForHealth(environmentHealth.Health);
        if (stage == currentStage)
            return;

        currentStage = stage;
        NotifyTrees(stage);
    }

    private void NotifyTrees(int stage)
    {
        for (int i = registeredTrees.Count - 1; i >= 0; i--)
        {
            InteractiveTreeVisual tree = registeredTrees[i];
            if (tree == null)
            {
                registeredTrees.RemoveAt(i);
                continue;
            }

            tree.ApplyStage(stage);
        }
    }

    public void Register(InteractiveTreeVisual tree)
    {
        if (tree == null || registeredTrees.Contains(tree))
            return;

        registeredTrees.Add(tree);

        if (currentStage >= 0)
        {
            tree.ApplyStage(currentStage);
        }
        else if (environmentHealth != null && stageSettings != null)
        {
            tree.ApplyStage(stageSettings.GetStageForHealth(environmentHealth.Health));
        }
    }

    public void Unregister(InteractiveTreeVisual tree)
    {
        registeredTrees.Remove(tree);
    }
}
