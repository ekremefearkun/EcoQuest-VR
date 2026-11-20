using UnityEngine;

[CreateAssetMenu(fileName = "TreeVisualStages", menuName = "EcoQuest/Trees/Tree Visual Stage Settings")]
public sealed class TreeVisualStageSettings : ScriptableObject
{
    public const int StageHealthy = 0;
    public const int StageYellowing = 1;
    public const int StageLeafDrop = 2;
    public const int StageDried = 3;

    [Header("Health Thresholds (EnvironmentHealthController.Health: 1 = healthy, 0 = polluted)")]
    [SerializeField, Range(0f, 1f)] private float healthyThreshold = 0.75f;
    [SerializeField, Range(0f, 1f)] private float yellowingThreshold = 0.5f;
    [SerializeField, Range(0f, 1f)] private float leafDropThreshold = 0.25f;

    [Header("Leaf Materials")]
    [SerializeField] private Material healthyLeafMaterial;
    [SerializeField] private Material yellowingLeafMaterial;

    [Header("Trunk Materials")]
    [SerializeField] private Material normalTrunkMaterial;
    [SerializeField] private Material driedTrunkMaterial;

    public Material HealthyLeafMaterial => healthyLeafMaterial;
    public Material YellowingLeafMaterial => yellowingLeafMaterial;
    public Material NormalTrunkMaterial => normalTrunkMaterial;
    public Material DriedTrunkMaterial => driedTrunkMaterial;

    // Stateless: the same health value always maps to the same stage, so recovery
    // (health rising again) naturally reverses through the stages with no extra bookkeeping.
    public int GetStageForHealth(float health)
    {
        if (health >= healthyThreshold) return StageHealthy;
        if (health >= yellowingThreshold) return StageYellowing;
        if (health >= leafDropThreshold) return StageLeafDrop;
        return StageDried;
    }
}
