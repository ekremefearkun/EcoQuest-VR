using UnityEngine;

public sealed class LakePollutionController : MonoBehaviour
{
    [SerializeField] private Renderer waterRenderer;
    [SerializeField] private Transform[] deadFish;
    [SerializeField] private Vector3[] deadFishBaseScales;
    [SerializeField] private Vector3[] deadFishBasePositions;
    [SerializeField, Min(1f)] private float stageDuration = 16f;
    [SerializeField, Min(0.1f)] private float transitionDuration = 13f;
    [SerializeField] private bool advanceAutomatically = true;
    [SerializeField] private bool loopStages;
    [SerializeField, Range(0, 3)] private int currentStage;

    private readonly Color[] surfaceColors =
    {
        new(0.04f, 0.58f, 0.78f, 1f),
        new(0.10f, 0.48f, 0.43f, 1f),
        new(0.31f, 0.32f, 0.13f, 1f),
        new(0.20f, 0.15f, 0.065f, 1f)
    };

    private readonly Color[] deepColors =
    {
        new(0.005f, 0.12f, 0.23f, 1f),
        new(0.025f, 0.18f, 0.15f, 1f),
        new(0.16f, 0.15f, 0.055f, 1f),
        new(0.075f, 0.065f, 0.035f, 1f)
    };

    private readonly float[] murkiness = { 0f, 0.28f, 0.65f, 1f };
    private readonly float[] pollution = { 0f, 0.18f, 0.58f, 1f };
    private readonly float[] opacity = { 0.66f, 0.74f, 0.84f, 0.94f };

    private Material runtimeWaterMaterial;
    private float stageElapsed;
    private float transitionElapsed;
    private bool isTransitioning;
    private Color currentSurfaceColor;
    private Color currentDeepColor;
    private float currentMurkiness;
    private float currentPollution;
    private float currentOpacity;
    private Color startSurfaceColor;
    private Color startDeepColor;
    private float startMurkiness;
    private float startPollution;
    private float startOpacity;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
    private static readonly int MurkyId = Shader.PropertyToID("_Murky");
    private static readonly int PollutionId = Shader.PropertyToID("_Pollution");
    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

    public int CurrentStage => currentStage;

    private void Awake()
    {
        if (waterRenderer == null)
            return;

        runtimeWaterMaterial = waterRenderer.material;
        ApplyStageImmediately(currentStage);
    }

    private void Update()
    {
        UpdateTransition();
        UpdateDeadFish();

        if (!advanceAutomatically)
            return;

        stageElapsed += Time.deltaTime;
        if (stageElapsed < stageDuration)
            return;

        stageElapsed = 0f;
        int nextStage = currentStage + 1;
        if (nextStage >= surfaceColors.Length)
        {
            if (!loopStages)
            {
                advanceAutomatically = false;
                return;
            }

            nextStage = 0;
        }

        BeginStage(nextStage);
    }

    private void OnDestroy()
    {
        if (runtimeWaterMaterial != null)
            Destroy(runtimeWaterMaterial);
    }

    [ContextMenu("Next Pollution Stage")]
    public void NextStage()
    {
        BeginStage((currentStage + 1) % surfaceColors.Length);
        stageElapsed = 0f;
    }

    public void Configure(Renderer targetWaterRenderer, Transform[] fish)
    {
        waterRenderer = targetWaterRenderer;
        deadFish = fish;
        deadFishBaseScales = new Vector3[fish.Length];
        deadFishBasePositions = new Vector3[fish.Length];

        for (int i = 0; i < fish.Length; i++)
        {
            deadFishBaseScales[i] = fish[i].localScale;
            deadFishBasePositions[i] = fish[i].localPosition;
            fish[i].localScale = Vector3.zero;
        }

        currentStage = 0;
        ApplyPreviewStage(0);
    }

    private void BeginStage(int stage)
    {
        if (runtimeWaterMaterial == null)
            return;

        currentStage = Mathf.Clamp(stage, 0, surfaceColors.Length - 1);
        startSurfaceColor = currentSurfaceColor;
        startDeepColor = currentDeepColor;
        startMurkiness = currentMurkiness;
        startPollution = currentPollution;
        startOpacity = currentOpacity;
        transitionElapsed = 0f;
        isTransitioning = true;
    }

    private void UpdateTransition()
    {
        if (!isTransitioning)
            return;

        transitionElapsed += Time.deltaTime;
        float progress = Mathf.Clamp01(transitionElapsed / transitionDuration);
        float easedProgress = Mathf.SmoothStep(0f, 1f, progress);

        currentSurfaceColor = Color.Lerp(startSurfaceColor, surfaceColors[currentStage], easedProgress);
        currentDeepColor = Color.Lerp(startDeepColor, deepColors[currentStage], easedProgress);
        currentMurkiness = Mathf.Lerp(startMurkiness, murkiness[currentStage], easedProgress);
        currentPollution = Mathf.Lerp(startPollution, pollution[currentStage], easedProgress);
        currentOpacity = Mathf.Lerp(startOpacity, opacity[currentStage], easedProgress);
        ApplyWaterProperties(runtimeWaterMaterial);

        if (progress >= 1f)
            isTransitioning = false;
    }

    private void ApplyStageImmediately(int stage)
    {
        currentStage = Mathf.Clamp(stage, 0, surfaceColors.Length - 1);
        currentSurfaceColor = surfaceColors[currentStage];
        currentDeepColor = deepColors[currentStage];
        currentMurkiness = murkiness[currentStage];
        currentPollution = pollution[currentStage];
        currentOpacity = opacity[currentStage];
        ApplyWaterProperties(runtimeWaterMaterial);
        UpdateDeadFish();
    }

    private void ApplyPreviewStage(int stage)
    {
        Material material = waterRenderer != null ? waterRenderer.sharedMaterial : null;
        if (material == null)
            return;

        currentSurfaceColor = surfaceColors[stage];
        currentDeepColor = deepColors[stage];
        currentMurkiness = murkiness[stage];
        currentPollution = pollution[stage];
        currentOpacity = opacity[stage];
        ApplyWaterProperties(material);
    }

    private void ApplyWaterProperties(Material material)
    {
        material.SetColor(BaseColorId, currentSurfaceColor);
        material.SetColor(DeepColorId, currentDeepColor);
        material.SetFloat(MurkyId, currentMurkiness);
        material.SetFloat(PollutionId, currentPollution);
        material.SetFloat(OpacityId, currentOpacity);
    }

    private void UpdateDeadFish()
    {
        if (deadFish == null || deadFishBaseScales == null || deadFishBasePositions == null)
            return;

        float visibility = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.52f, 0.95f, currentPollution));
        for (int i = 0; i < deadFish.Length; i++)
        {
            Transform fish = deadFish[i];
            if (fish == null || i >= deadFishBaseScales.Length || i >= deadFishBasePositions.Length)
                continue;

            fish.localScale = deadFishBaseScales[i] * visibility;
            Vector3 position = deadFishBasePositions[i];
            position.y += Mathf.Sin(Time.time * 1.2f + i * 1.7f) * 0.12f * visibility;
            fish.localPosition = position;
            fish.Rotate(Vector3.up, (4f + i) * Time.deltaTime * visibility, Space.World);
        }
    }
}
