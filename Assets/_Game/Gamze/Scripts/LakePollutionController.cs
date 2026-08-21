using UnityEngine;

public sealed class LakePollutionController : MonoBehaviour
{
    [SerializeField] private Renderer waterRenderer;
    [SerializeField] private Texture2D[] stageTextures;
    [SerializeField] private Transform[] deadFish;
    [SerializeField] private Vector3[] deadFishBaseScales;
    [SerializeField] private Vector3[] deadFishBasePositions;
    [SerializeField] private Quaternion[] deadFishBaseRotations;
    [SerializeField, Min(0)] private int earlyDeadFishCount = 2;
    [SerializeField] private Transform[] pollutionFoliage;
    [SerializeField] private Vector3[] foliageBaseScales;
    [SerializeField] private Vector3[] foliageBasePositions;
    [SerializeField] private Transform[] floatingTrash;
    [SerializeField] private Vector3[] trashBaseScales;
    [SerializeField] private Vector3[] trashBasePositions;
    [SerializeField] private Quaternion[] trashBaseRotations;
    [SerializeField, Min(1f)] private float stageDuration = 16f;
    [SerializeField, Min(0.1f)] private float transitionDuration = 13f;
    [SerializeField, Min(0.1f)] private float externalTransitionDuration = 4f;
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
    private bool externalControl;
    private float displayedEnvironmentPollution;
    private float targetEnvironmentPollution;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");
    private static readonly int StageTextureAId = Shader.PropertyToID("_StageTextureA");
    private static readonly int StageTextureBId = Shader.PropertyToID("_StageTextureB");
    private static readonly int TextureBlendId = Shader.PropertyToID("_TextureBlend");
    private static readonly int MurkyId = Shader.PropertyToID("_Murky");
    private static readonly int PollutionId = Shader.PropertyToID("_Pollution");
    private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

    public int CurrentStage => currentStage;
    public float CurrentEnvironmentPollution => displayedEnvironmentPollution;

    private void Awake()
    {
        if (waterRenderer == null)
            return;

        runtimeWaterMaterial = waterRenderer.material;
        EnsureBaseRotations();
        ApplyStageImmediately(currentStage);
        displayedEnvironmentPollution = currentStage / (float)(surfaceColors.Length - 1);
        targetEnvironmentPollution = displayedEnvironmentPollution;
    }

    private void Update()
    {
        if (externalControl)
        {
            UpdateExternalEnvironment();
            UpdateDeadFish();
            UpdateEnvironmentalGrowth();
            return;
        }

        UpdateTransition();
        UpdateDeadFish();
        UpdateEnvironmentalGrowth();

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
        deadFishBaseRotations = new Quaternion[fish.Length];

        for (int i = 0; i < fish.Length; i++)
        {
            deadFishBaseScales[i] = fish[i].localScale;
            deadFishBasePositions[i] = fish[i].localPosition;
            deadFishBaseRotations[i] = fish[i].localRotation;
            fish[i].localScale = Vector3.zero;
        }

        currentStage = 0;
        ApplyPreviewStage(0);
    }

    public void ConfigureTextures(Texture2D[] textures)
    {
        stageTextures = textures;
        ApplyPreviewTexture(0);
    }

    public void ConfigureEnvironment(Transform[] foliage, Transform[] trash)
    {
        pollutionFoliage = foliage;
        foliageBaseScales = new Vector3[foliage.Length];
        foliageBasePositions = new Vector3[foliage.Length];
        CacheAndHide(foliage, foliageBaseScales, foliageBasePositions);

        floatingTrash = trash;
        trashBaseScales = new Vector3[trash.Length];
        trashBasePositions = new Vector3[trash.Length];
        trashBaseRotations = new Quaternion[trash.Length];
        CacheAndHide(trash, trashBaseScales, trashBasePositions);
        for (int i = 0; i < trash.Length; i++)
            trashBaseRotations[i] = trash[i].localRotation;
    }

    public void SetEnvironmentPollution(float normalizedPollution)
    {
        externalControl = true;
        advanceAutomatically = false;
        targetEnvironmentPollution = Mathf.Clamp01(normalizedPollution);
        isTransitioning = false;
    }

    private void UpdateExternalEnvironment()
    {
        float step = Time.deltaTime / Mathf.Max(0.1f, externalTransitionDuration);
        float nextPollution = Mathf.MoveTowards(
            displayedEnvironmentPollution,
            targetEnvironmentPollution,
            step);
        if (Mathf.Approximately(displayedEnvironmentPollution, nextPollution))
            return;

        displayedEnvironmentPollution = nextPollution;
        ApplyContinuousEnvironment(displayedEnvironmentPollution);
    }

    private void ApplyContinuousEnvironment(float normalizedPollution)
    {
        if (runtimeWaterMaterial == null)
            return;

        float stagePosition = Mathf.Clamp01(normalizedPollution) * (surfaceColors.Length - 1);
        int fromStage = Mathf.FloorToInt(stagePosition);
        int toStage = Mathf.Min(fromStage + 1, surfaceColors.Length - 1);
        float blend = Mathf.SmoothStep(0f, 1f, stagePosition - fromStage);

        currentStage = Mathf.RoundToInt(stagePosition);
        currentSurfaceColor = Color.Lerp(surfaceColors[fromStage], surfaceColors[toStage], blend);
        currentDeepColor = Color.Lerp(deepColors[fromStage], deepColors[toStage], blend);
        currentMurkiness = Mathf.Lerp(murkiness[fromStage], murkiness[toStage], blend);
        currentPollution = Mathf.Lerp(pollution[fromStage], pollution[toStage], blend);
        currentOpacity = Mathf.Lerp(opacity[fromStage], opacity[toStage], blend);
        ApplyWaterProperties(runtimeWaterMaterial);

        if (HasStageTextures())
        {
            int textureFromStage = Mathf.Clamp(fromStage, 0, stageTextures.Length - 1);
            int textureToStage = Mathf.Clamp(toStage, 0, stageTextures.Length - 1);
            runtimeWaterMaterial.SetTexture(StageTextureAId, stageTextures[textureFromStage]);
            runtimeWaterMaterial.SetTexture(StageTextureBId, stageTextures[textureToStage]);
            runtimeWaterMaterial.SetFloat(TextureBlendId, blend);
        }
    }

    private void BeginStage(int stage)
    {
        if (runtimeWaterMaterial == null)
            return;

        int previousStage = currentStage;
        currentStage = Mathf.Clamp(stage, 0, surfaceColors.Length - 1);
        SetTransitionTextures(runtimeWaterMaterial, previousStage, currentStage);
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
        runtimeWaterMaterial.SetFloat(TextureBlendId, easedProgress);

        if (progress >= 1f)
        {
            isTransitioning = false;
            SetImmediateTexture(runtimeWaterMaterial, currentStage);
        }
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
        SetImmediateTexture(runtimeWaterMaterial, currentStage);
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
        SetImmediateTexture(material, stage);
    }

    private void ApplyPreviewTexture(int stage)
    {
        Material material = waterRenderer != null ? waterRenderer.sharedMaterial : null;
        if (material != null)
            SetImmediateTexture(material, stage);
    }

    private void SetTransitionTextures(Material material, int fromStage, int toStage)
    {
        if (!HasStageTextures())
            return;

        material.SetTexture(StageTextureAId, stageTextures[Mathf.Clamp(fromStage, 0, stageTextures.Length - 1)]);
        material.SetTexture(StageTextureBId, stageTextures[Mathf.Clamp(toStage, 0, stageTextures.Length - 1)]);
        material.SetFloat(TextureBlendId, 0f);
    }

    private void SetImmediateTexture(Material material, int stage)
    {
        if (!HasStageTextures())
            return;

        Texture2D texture = stageTextures[Mathf.Clamp(stage, 0, stageTextures.Length - 1)];
        material.SetTexture(StageTextureAId, texture);
        material.SetTexture(StageTextureBId, texture);
        material.SetFloat(TextureBlendId, 0f);
    }

    private bool HasStageTextures()
    {
        return stageTextures != null && stageTextures.Length > 0;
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

        for (int i = 0; i < deadFish.Length; i++)
        {
            Transform fish = deadFish[i];
            if (fish == null || i >= deadFishBaseScales.Length || i >= deadFishBasePositions.Length)
                continue;

            float visibility = i < earlyDeadFishCount
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.32f, 0.58f, currentPollution))
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.66f, 0.95f, currentPollution));
            fish.localScale = deadFishBaseScales[i] * visibility;
            Vector3 position = deadFishBasePositions[i];
            position.y += Mathf.Sin(Time.time * 1.2f + i * 1.7f) * 0.12f * visibility;
            fish.localPosition = position;
            if (deadFishBaseRotations != null && i < deadFishBaseRotations.Length)
            {
                fish.localRotation = deadFishBaseRotations[i] *
                                     Quaternion.Euler(0f, Time.time * (4f + i) * visibility, 0f);
            }
        }
    }

    private void UpdateEnvironmentalGrowth()
    {
        float stageThreeGrowth = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.58f, currentPollution)) * 0.55f;
        float stageFourGrowth = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.58f, 0.95f, currentPollution)) * 0.45f;
        float foliageGrowth = stageThreeGrowth + stageFourGrowth;

        if (pollutionFoliage != null && foliageBaseScales != null)
        {
            for (int i = 0; i < pollutionFoliage.Length; i++)
            {
                if (pollutionFoliage[i] == null || i >= foliageBaseScales.Length)
                    continue;

                pollutionFoliage[i].localScale = foliageBaseScales[i] * foliageGrowth;
            }
        }

        float trashVisibility = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.66f, 0.95f, currentPollution));
        if (floatingTrash == null || trashBaseScales == null || trashBasePositions == null)
            return;

        for (int i = 0; i < floatingTrash.Length; i++)
        {
            Transform trash = floatingTrash[i];
            if (trash == null || i >= trashBaseScales.Length || i >= trashBasePositions.Length)
                continue;

            trash.localScale = trashBaseScales[i] * trashVisibility;
            Vector3 position = trashBasePositions[i];
            position.y += Mathf.Sin(Time.time * 0.9f + i * 1.3f) * 0.07f * trashVisibility;
            trash.localPosition = position;
            if (trashBaseRotations != null && i < trashBaseRotations.Length)
            {
                trash.localRotation = trashBaseRotations[i] *
                                      Quaternion.Euler(0f, Time.time * (2f + i * 0.4f) * trashVisibility, 0f);
            }
        }
    }

    private static void CacheAndHide(Transform[] targets, Vector3[] scales, Vector3[] positions)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            scales[i] = targets[i].localScale;
            positions[i] = targets[i].localPosition;
            targets[i].localScale = Vector3.zero;
        }
    }

    private void EnsureBaseRotations()
    {
        if (deadFish != null && (deadFishBaseRotations == null || deadFishBaseRotations.Length != deadFish.Length))
        {
            deadFishBaseRotations = new Quaternion[deadFish.Length];
            for (int i = 0; i < deadFish.Length; i++)
                deadFishBaseRotations[i] = deadFish[i] != null ? deadFish[i].localRotation : Quaternion.identity;
        }

        if (floatingTrash != null && (trashBaseRotations == null || trashBaseRotations.Length != floatingTrash.Length))
        {
            trashBaseRotations = new Quaternion[floatingTrash.Length];
            for (int i = 0; i < floatingTrash.Length; i++)
                trashBaseRotations[i] = floatingTrash[i] != null ? floatingTrash[i].localRotation : Quaternion.identity;
        }
    }
}
