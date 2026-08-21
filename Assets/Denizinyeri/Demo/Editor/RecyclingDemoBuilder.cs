using System;
using System.Collections.Generic;
using Denizinyeri.Recycling;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Climbing;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

namespace Denizinyeri.Recycling.Editor
{
    public static class RecyclingDemoBuilder
    {
        private const string DemoRoot = "Assets/Denizinyeri/Demo";
        private const string MaterialRoot = DemoRoot + "/Materials";
        private const string FontRoot = DemoRoot + "/Fonts";
        private const string DemoFontPath = FontRoot + "/F_Demo_TurkishDynamic.asset";
        private const string SourceFontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string ScenePath = DemoRoot + "/RecyclingDemo.unity";
        private const string XrRigPath = "Assets/VRTemplateAssets/Prefabs/Setup/Complete XR Origin Set Up Variant.prefab";

        private static readonly Dictionary<WasteCategory, string> BinPrefabPaths = new()
        {
            { WasteCategory.Paper, "Assets/Denizinyeri/Prefabs/P_Kutu_Kagit.prefab" },
            { WasteCategory.Plastic, "Assets/Denizinyeri/Prefabs/P_Kutu_Plastik.prefab" },
            { WasteCategory.Glass, "Assets/Denizinyeri/Prefabs/P_Kutu_Cam.prefab" },
            { WasteCategory.Metal, "Assets/Denizinyeri/Prefabs/P_Kutu_Metal.prefab" }
        };

        private static TMP_FontAsset demoFont;

        private readonly struct WasteDefinition
        {
            public WasteDefinition(string prefabPath, WasteCategory category, string displayName, float mass)
            {
                PrefabPath = prefabPath;
                Category = category;
                DisplayName = displayName;
                Mass = mass;
            }

            public string PrefabPath { get; }
            public WasteCategory Category { get; }
            public string DisplayName { get; }
            public float Mass { get; }
        }

        private static readonly WasteDefinition[] WasteDefinitions =
        {
            new("Assets/Denizinyeri/Prefabs/P_Cop_Kagit.prefab", WasteCategory.Paper, "Kâğıt topu", 0.06f),
            new("Assets/Denizinyeri/Prefabs/P_Cop_Karton.prefab", WasteCategory.Paper, "Karton parçası", 0.10f),
            new("Assets/Denizinyeri/Prefabs/P_Meshy_PetSise.prefab", WasteCategory.Plastic, "PET şişe", 0.12f),
            new("Assets/Denizinyeri/Prefabs/P_Meshy_PetSise.prefab", WasteCategory.Plastic, "Ezilmiş PET şişe", 0.12f),
            new("Assets/Denizinyeri/Prefabs/P_Cop_Sise.prefab", WasteCategory.Glass, "Cam şişe", 0.28f),
            new("Assets/Denizinyeri/Prefabs/P_Cop_Sise.prefab", WasteCategory.Glass, "İçecek şişesi", 0.28f),
            new("Assets/Denizinyeri/Prefabs/P_Cop_TenekeKutu.prefab", WasteCategory.Metal, "Teneke kutu", 0.18f),
            new("Assets/Denizinyeri/Prefabs/P_Cop_TenekeKutu.prefab", WasteCategory.Metal, "Metal içecek kutusu", 0.18f)
        };

        public static void BuildBatch()
        {
            BuildScene();
            ValidateScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Denizinyeri] VR recycling demo created: {ScenePath}");
        }

        public static void ValidateBatch()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateScene(scene);
            Debug.Log("[Denizinyeri] Recycling demo validation passed.");
        }

        public static void CapturePreviewBatch()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            const string previewFolder = DemoRoot + "/Preview";
            const string previewPath = previewFolder + "/RecyclingDemoPreview.png";
            EnsureFolder(previewFolder);

            GameObject cameraObject = new("Demo Preview Camera");
            Camera previewCamera = cameraObject.AddComponent<Camera>();
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color(0.035f, 0.05f, 0.065f);
            previewCamera.fieldOfView = 58f;
            previewCamera.nearClipPlane = 0.05f;
            previewCamera.farClipPlane = 50f;
            cameraObject.transform.position = new Vector3(0f, 2.15f, -6.15f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.15f, 1.15f));

            RenderTexture renderTexture = new(1280, 720, 24, RenderTextureFormat.ARGB32);
            Texture2D image = new(1280, 720, TextureFormat.RGB24, false);
            RenderTexture previousActive = RenderTexture.active;
            previewCamera.targetTexture = renderTexture;
            RenderTexture.active = renderTexture;
            previewCamera.Render();
            image.ReadPixels(new Rect(0f, 0f, 1280f, 720f), 0, 0);
            image.Apply();

            System.IO.File.WriteAllBytes(previewPath, image.EncodeToPNG());
            previewCamera.targetTexture = null;
            RenderTexture.active = previousActive;
            Object.DestroyImmediate(renderTexture);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(cameraObject);

            AssetDatabase.ImportAsset(previewPath, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(previewPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.maxTextureSize = 1280;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }

            Debug.Log($"[Denizinyeri] Recycling demo preview created: {previewPath}");
        }

        private static void BuildScene()
        {
            EnsureFolder(DemoRoot);
            EnsureFolder(MaterialRoot);
            EnsureFolder(FontRoot);
            demoFont = GetOrCreateDemoFont();

            Material floorMaterial = GetOrCreateMaterial("M_Demo_Floor", new Color(0.12f, 0.15f, 0.18f));
            Material wallMaterial = GetOrCreateMaterial("M_Demo_Wall", new Color(0.70f, 0.74f, 0.72f));
            Material accentMaterial = GetOrCreateMaterial("M_Demo_Accent", new Color(0.05f, 0.12f, 0.16f));
            Material tableMaterial = GetOrCreateMaterial("M_Demo_Table", new Color(0.28f, 0.16f, 0.08f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new("Denizinyeri_RecyclingDemo");

            GameObject environment = CreateGroup("01_Environment", root.transform);
            GameObject gameplay = CreateGroup("02_Gameplay", root.transform);
            GameObject xr = CreateGroup("03_XR", root.transform);
            GameObject ui = CreateGroup("04_WorldUI", root.transform);

            GameObject floor = CreateCube(
                "TeleportationFloor",
                environment.transform,
                new Vector3(0f, -0.06f, 0f),
                new Vector3(8f, 0.12f, 8f),
                floorMaterial);
            TeleportationArea teleportationArea = floor.AddComponent<TeleportationArea>();
            teleportationArea.interactionLayers = InteractionLayerMask.GetMask("Teleport");
            teleportationArea.colliders.Add(floor.GetComponent<Collider>());

            CreateCube("BackWall", environment.transform, new Vector3(0f, 1.6f, 4f), new Vector3(8f, 3.2f, 0.12f), wallMaterial);
            CreateCube("LeftWall", environment.transform, new Vector3(-4f, 1.6f, 0f), new Vector3(0.12f, 3.2f, 8f), wallMaterial);
            CreateCube("RightWall", environment.transform, new Vector3(4f, 1.6f, 0f), new Vector3(0.12f, 3.2f, 8f), wallMaterial);

            CreateCube("WasteTable_A", environment.transform, new Vector3(0f, 0.68f, -0.65f), new Vector3(6.4f, 0.10f, 0.62f), tableMaterial);
            CreateCube("WasteTable_A_Leg", environment.transform, new Vector3(-2.7f, 0.33f, -0.65f), new Vector3(0.12f, 0.68f, 0.50f), tableMaterial);
            CreateCube("WasteTable_A_Leg_2", environment.transform, new Vector3(2.7f, 0.33f, -0.65f), new Vector3(0.12f, 0.68f, 0.50f), tableMaterial);
            CreateCube("WasteTable_B", environment.transform, new Vector3(0f, 0.68f, 0.45f), new Vector3(6.4f, 0.10f, 0.62f), tableMaterial);
            CreateCube("WasteTable_B_Leg", environment.transform, new Vector3(-2.7f, 0.33f, 0.45f), new Vector3(0.12f, 0.68f, 0.50f), tableMaterial);
            CreateCube("WasteTable_B_Leg_2", environment.transform, new Vector3(2.7f, 0.33f, 0.45f), new Vector3(0.12f, 0.68f, 0.50f), tableMaterial);

            CreateLighting(environment.transform);
            RecyclingGameManager manager = gameplay.AddComponent<RecyclingGameManager>();
            CreateScoreboard(ui.transform, accentMaterial, manager);
            CreateBins(gameplay.transform, ui.transform, manager);
            CreateWasteItems(gameplay.transform);
            CreateResetZone(gameplay.transform);
            SetupXr(xr.transform);

            MarkEnvironmentStatic(environment);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }

        private static void CreateBins(Transform gameplayRoot, Transform uiRoot, RecyclingGameManager manager)
        {
            GameObject bins = CreateGroup("RecycleBins", gameplayRoot);
            WasteCategory[] categories =
            {
                WasteCategory.Paper,
                WasteCategory.Plastic,
                WasteCategory.Glass,
                WasteCategory.Metal
            };

            float[] xPositions = { -2.25f, -0.75f, 0.75f, 2.25f };
            for (int index = 0; index < categories.Length; index++)
            {
                WasteCategory category = categories[index];
                GameObject prefab = LoadRequiredPrefab(BinPrefabPaths[category]);
                GameObject binVisual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, bins.transform);
                binVisual.name = $"Bin_{category}";
                binVisual.transform.SetPositionAndRotation(new Vector3(xPositions[index], 0f, 2.55f), Quaternion.identity);

                foreach (Collider sourceCollider in binVisual.GetComponentsInChildren<Collider>(true))
                    sourceCollider.enabled = false;

                Bounds bounds = CalculateRendererBounds(binVisual);
                AddOpenBinColliders(binVisual.transform, bounds);

                GameObject triggerObject = new($"Trigger_{category}");
                triggerObject.transform.SetParent(binVisual.transform, true);
                triggerObject.transform.position = new Vector3(bounds.center.x, bounds.center.y + bounds.extents.y * 0.22f, bounds.center.z);
                BoxCollider trigger = triggerObject.AddComponent<BoxCollider>();
                trigger.isTrigger = true;
                trigger.size = new Vector3(
                    Mathf.Max(0.25f, bounds.size.x * 0.68f),
                    Mathf.Max(0.30f, bounds.size.y * 0.72f),
                    Mathf.Max(0.25f, bounds.size.z * 0.68f));

                GameObject destination = new($"AcceptDestination_{category}");
                destination.transform.SetParent(binVisual.transform, true);
                destination.transform.position = bounds.center - Vector3.up * bounds.extents.y * 0.15f;

                RecycleBin recycleBin = triggerObject.AddComponent<RecycleBin>();
                recycleBin.Configure(category, manager, destination.transform, binVisual.GetComponentsInChildren<Renderer>(true));

                CreateText(
                    $"Label_{category}",
                    uiRoot,
                    category.ToTurkishName().ToUpperInvariant(),
                    new Vector3(xPositions[index], bounds.max.y + 0.22f, 2.62f),
                    new Vector2(1.2f, 0.3f),
                    3.1f,
                    category.ToDisplayColor(),
                    TextAlignmentOptions.Center,
                    Quaternion.identity);
            }
        }

        private static void CreateWasteItems(Transform gameplayRoot)
        {
            GameObject wasteRoot = CreateGroup("WasteItems", gameplayRoot);
            float[] xPositions = { -2.45f, -0.82f, 0.82f, 2.45f };

            for (int index = 0; index < WasteDefinitions.Length; index++)
            {
                WasteDefinition definition = WasteDefinitions[index];
                GameObject prefab = LoadRequiredPrefab(definition.PrefabPath);
                GameObject item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, wasteRoot.transform);
                item.name = $"Waste_{index + 1:00}_{definition.Category}";
                item.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(0f, index * 31f, 0f));

                foreach (Collider sourceCollider in item.GetComponentsInChildren<Collider>(true))
                    Object.DestroyImmediate(sourceCollider);

                Bounds visualBounds = CalculateRendererBounds(item);
                BoxCollider itemCollider = item.AddComponent<BoxCollider>();
                itemCollider.center = item.transform.InverseTransformPoint(visualBounds.center);
                itemCollider.size = new Vector3(
                    Mathf.Max(0.08f, visualBounds.size.x),
                    Mathf.Max(0.08f, visualBounds.size.y),
                    Mathf.Max(0.08f, visualBounds.size.z));

                Rigidbody body = item.GetComponent<Rigidbody>();
                if (body == null)
                    body = item.AddComponent<Rigidbody>();
                body.mass = definition.Mass;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                body.maxLinearVelocity = 8f;
                body.maxAngularVelocity = 16f;
                body.solverIterations = 12;
                body.solverVelocityIterations = 4;

                XRGrabInteractable grab = item.GetComponent<XRGrabInteractable>();
                if (grab == null)
                    grab = item.AddComponent<XRGrabInteractable>();
                grab.throwOnDetach = true;
                grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
                grab.velocityDamping = 1f;
                grab.velocityScale = 1f;
                grab.angularVelocityDamping = 1f;
                grab.angularVelocityScale = 1f;
                grab.useDynamicAttach = true;

                WasteItem wasteItem = item.GetComponent<WasteItem>();
                if (wasteItem == null)
                    wasteItem = item.AddComponent<WasteItem>();
                wasteItem.Configure(definition.Category, definition.DisplayName);

                int row = index / 4;
                int column = index % 4;
                float tableTop = 0.74f;
                float z = row == 0 ? -0.65f : 0.45f;
                item.transform.position = new Vector3(xPositions[column], tableTop - visualBounds.min.y + 0.015f, z);
                wasteItem.CaptureSpawnPose();
            }
        }

        private static void CreateScoreboard(Transform uiRoot, Material boardMaterial, RecyclingGameManager manager)
        {
            CreateCube("ScoreBoard", uiRoot, new Vector3(0f, 2.32f, 3.84f), new Vector3(5.8f, 1.15f, 0.08f), boardMaterial);
            Quaternion facingPlayer = Quaternion.identity;

            CreateText(
                "TitleText",
                uiRoot,
                "GERİ DÖNÜŞÜM VR DEMO",
                new Vector3(0f, 2.69f, 3.78f),
                new Vector2(5.4f, 0.25f),
                4.4f,
                new Color(0.25f, 0.95f, 0.72f),
                TextAlignmentOptions.Center,
                facingPlayer);

            TextMeshPro score = CreateText(
                "ScoreText",
                uiRoot,
                "PUAN  0000     KALAN  8/8",
                new Vector3(0f, 2.40f, 3.78f),
                new Vector2(5.2f, 0.34f),
                3.2f,
                Color.white,
                TextAlignmentOptions.Center,
                facingPlayer);

            TextMeshPro status = CreateText(
                "StatusText",
                uiRoot,
                "Atıkları doğru kutulara bırak.",
                new Vector3(0f, 2.10f, 3.78f),
                new Vector2(5.2f, 0.28f),
                3.2f,
                Color.white,
                TextAlignmentOptions.Center,
                facingPlayer);

            TextMeshPro instruction = CreateText(
                "InstructionText",
                uiRoot,
                "Tut veya uzaktan çek • Kutunun içine bırak",
                new Vector3(0f, 1.88f, 3.78f),
                new Vector2(5.2f, 0.22f),
                2.4f,
                new Color(0.72f, 0.78f, 0.82f),
                TextAlignmentOptions.Center,
                facingPlayer);

            manager.Configure(score, status, instruction);
        }

        private static void CreateResetZone(Transform gameplayRoot)
        {
            GameObject resetZone = new("LostWasteResetZone");
            resetZone.transform.SetParent(gameplayRoot, false);
            resetZone.transform.position = new Vector3(0f, -2f, 0f);
            BoxCollider trigger = resetZone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(20f, 1f, 20f);
            resetZone.AddComponent<WasteResetZone>();
        }

        private static void SetupXr(Transform xrRoot)
        {
            GameObject rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrRigPath);
            if (rigPrefab != null)
            {
                GameObject rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, xrRoot);
                rig.name = "XR Origin - Recycling Demo";
                rig.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, -2.75f), Quaternion.identity);
                foreach (Transform child in rig.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name.StartsWith("Affordance Callout", StringComparison.Ordinal))
                        child.gameObject.SetActive(false);
                }

                foreach (NearFarInteractor interactor in rig.GetComponentsInChildren<NearFarInteractor>(true))
                {
                    if (interactor.interactionAttachController is not InteractionAttachController attachController)
                        continue;

                    attachController.useDistanceBasedVelocityScaling = false;
                    attachController.useManipulationInput = true;
                    attachController.manipulationYAxisMode = InteractionAttachController.ManipulationYAxisMode.Translate;
                }

                DisableLocomotionExceptTeleport(rig);
            }
            else
            {
                GameObject cameraObject = new("Main Camera");
                cameraObject.tag = "MainCamera";
                cameraObject.transform.SetParent(xrRoot, false);
                cameraObject.transform.localPosition = new Vector3(0f, 1.65f, -2.75f);
                cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
                Debug.LogWarning("[Denizinyeri] XR rig prefab missing. A fallback camera was created.");
            }

            GameObject manager = new("XR Interaction Manager");
            manager.transform.SetParent(xrRoot, false);
            manager.AddComponent<XRInteractionManager>();
        }

        private static void DisableLocomotionExceptTeleport(GameObject rig)
        {
            DisableComponents<ContinuousMoveProvider>(rig);
            DisableComponents<JumpProvider>(rig);
            DisableComponents<ClimbProvider>(rig);
            DisableComponents<GrabMoveProvider>(rig);
            DisableComponents<TwoHandedGrabMoveProvider>(rig);
            DisableComponents<ClimbTeleportInteractor>(rig);
        }

        private static void DisableComponents<T>(GameObject root) where T : Behaviour
        {
            foreach (T component in root.GetComponentsInChildren<T>(true))
                component.enabled = false;
        }

        private static void CreateLighting(Transform parent)
        {
            GameObject directionalObject = new("Directional Light");
            directionalObject.transform.SetParent(parent, false);
            directionalObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            Light directional = directionalObject.AddComponent<Light>();
            directional.type = LightType.Directional;
            directional.intensity = 1.15f;
            directional.color = new Color(1f, 0.94f, 0.85f);
            directional.shadows = LightShadows.Soft;

            GameObject fillObject = new("Fill Light");
            fillObject.transform.SetParent(parent, false);
            fillObject.transform.position = new Vector3(0f, 2.7f, -0.8f);
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 9f;
            fill.intensity = 650f;
            fill.color = new Color(0.72f, 0.86f, 1f);

            GameObject probeObject = new("Reflection Probe");
            probeObject.transform.SetParent(parent, false);
            probeObject.transform.position = new Vector3(0f, 1.4f, 0f);
            ReflectionProbe probe = probeObject.AddComponent<ReflectionProbe>();
            probe.size = new Vector3(7.5f, 3f, 7.5f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
        }

        private static void AddOpenBinColliders(Transform parent, Bounds bounds)
        {
            float wallThickness = Mathf.Clamp(Mathf.Min(bounds.size.x, bounds.size.z) * 0.10f, 0.035f, 0.07f);
            float wallHeight = Mathf.Max(0.35f, bounds.size.y * 0.92f);
            float centerY = bounds.min.y + wallHeight * 0.5f;

            CreateBoxCollider(parent, "Collider_Bottom", new Vector3(bounds.center.x, bounds.min.y + wallThickness * 0.5f, bounds.center.z), new Vector3(bounds.size.x, wallThickness, bounds.size.z));
            CreateBoxCollider(parent, "Collider_Left", new Vector3(bounds.min.x + wallThickness * 0.5f, centerY, bounds.center.z), new Vector3(wallThickness, wallHeight, bounds.size.z));
            CreateBoxCollider(parent, "Collider_Right", new Vector3(bounds.max.x - wallThickness * 0.5f, centerY, bounds.center.z), new Vector3(wallThickness, wallHeight, bounds.size.z));
            CreateBoxCollider(parent, "Collider_Front", new Vector3(bounds.center.x, centerY, bounds.min.z + wallThickness * 0.5f), new Vector3(bounds.size.x, wallHeight, wallThickness));
            CreateBoxCollider(parent, "Collider_Back", new Vector3(bounds.center.x, centerY, bounds.max.z - wallThickness * 0.5f), new Vector3(bounds.size.x, wallHeight, wallThickness));
        }

        private static void CreateBoxCollider(Transform parent, string name, Vector3 worldPosition, Vector3 worldSize)
        {
            GameObject colliderObject = new(name);
            colliderObject.transform.SetParent(parent, true);
            colliderObject.transform.position = worldPosition;
            BoxCollider collider = colliderObject.AddComponent<BoxCollider>();
            collider.size = worldSize;
        }

        private static TextMeshPro CreateText(
            string name,
            Transform parent,
            string content,
            Vector3 position,
            Vector2 size,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment,
            Quaternion rotation)
        {
            GameObject textObject = new(name);
            textObject.transform.SetParent(parent, false);
            textObject.transform.SetPositionAndRotation(position, rotation);
            TextMeshPro text = textObject.AddComponent<TextMeshPro>();
            text.font = demoFont != null ? demoFont : GetOrCreateDemoFont();
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = size;
            return text;
        }

        private static GameObject CreateCube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.SetPositionAndRotation(position, Quaternion.identity);
            cube.transform.localScale = scale;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            return cube;
        }

        private static GameObject CreateGroup(string name, Transform parent)
        {
            GameObject group = new(name);
            group.transform.SetParent(parent, false);
            return group;
        }

        private static Bounds CalculateRendererBounds(GameObject target)
        {
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                throw new BuildFailedException($"No renderer found on {target.name}.");

            Bounds bounds = renderers[0].bounds;
            for (int index = 1; index < renderers.Length; index++)
                bounds.Encapsulate(renderers[index].bounds);
            return bounds;
        }

        private static GameObject LoadRequiredPrefab(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
                throw new BuildFailedException($"Required prefab not found: {path}");
            return prefab;
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialRoot}/{name}.mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("RecycleGame/Toon") ?? Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                    throw new BuildFailedException("A compatible URP shader could not be found.");
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            else
                material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static TMP_FontAsset GetOrCreateDemoFont()
        {
            TMP_FontAsset fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(DemoFontPath);
            if (fontAsset != null)
                return fontAsset;

            EnsureFolder(FontRoot);
            Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath);
            if (sourceFont == null)
                throw new BuildFailedException($"Turkish-compatible source font could not be loaded: {SourceFontPath}");

            fontAsset = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);
            fontAsset.name = "F_Demo_TurkishDynamic";
            fontAsset.isMultiAtlasTexturesEnabled = true;
            AssetDatabase.CreateAsset(fontAsset, DemoFontPath);
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);

            const string demoCharacters =
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
                "ÇĞİÖŞÜçğıöşüÂâÎîÛû" +
                " .,;:!?%+-/()•";
            if (!fontAsset.TryAddCharacters(demoCharacters, out string missingCharacters))
                Debug.LogWarning($"[Denizinyeri] Demo font is missing characters: {missingCharacters}");

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent ?? "Assets", name);
        }

        private static void MarkEnvironmentStatic(GameObject environment)
        {
            foreach (Transform child in environment.GetComponentsInChildren<Transform>(true))
            {
                if (child.GetComponent<Light>() != null || child.GetComponent<ReflectionProbe>() != null)
                    continue;
                GameObjectUtility.SetStaticEditorFlags(child.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ReflectionProbeStatic);
            }
        }

        private static void ValidateScene()
        {
            ValidateScene(SceneManager.GetActiveScene());
        }

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || scene.path != ScenePath)
                throw new BuildFailedException($"Unexpected active scene: {scene.path}");

            RecyclingGameManager manager = Object.FindFirstObjectByType<RecyclingGameManager>(FindObjectsInactive.Include);
            WasteItem[] items = Object.FindObjectsByType<WasteItem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            RecycleBin[] bins = Object.FindObjectsByType<RecycleBin>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            XRGrabInteractable[] grabs = Object.FindObjectsByType<XRGrabInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            if (manager == null)
                throw new BuildFailedException("RecyclingGameManager is missing.");
            if (items.Length != WasteDefinitions.Length)
                throw new BuildFailedException($"Expected {WasteDefinitions.Length} waste items, found {items.Length}.");
            if (bins.Length != BinPrefabPaths.Count)
                throw new BuildFailedException($"Expected {BinPrefabPaths.Count} bins, found {bins.Length}.");
            if (grabs.Length < WasteDefinitions.Length)
                throw new BuildFailedException("One or more waste items are not grabbable.");
            if (Object.FindFirstObjectByType<XRInteractionManager>(FindObjectsInactive.Include) == null)
                throw new BuildFailedException("XRInteractionManager is missing.");
            if (Object.FindFirstObjectByType<WasteResetZone>(FindObjectsInactive.Include) == null)
                throw new BuildFailedException("WasteResetZone is missing.");

            TeleportationArea teleportationArea = Object.FindFirstObjectByType<TeleportationArea>(FindObjectsInactive.Include);
            int teleportMask = InteractionLayerMask.GetMask("Teleport");
            if (teleportationArea == null || (teleportationArea.interactionLayers.value & teleportMask) == 0)
                throw new BuildFailedException("Teleportation floor is not configured for the Teleport interaction layer.");
            if (teleportationArea.colliders.Count == 0)
                throw new BuildFailedException("Teleportation floor has no registered collider.");

            if (Object.FindFirstObjectByType<RecyclingFeedbackAudio>(FindObjectsInactive.Include) == null)
                throw new BuildFailedException("Correct/incorrect audio feedback is missing.");

            foreach (XRGrabInteractable grab in grabs)
            {
                if (grab.GetComponent<WasteItem>() != null && grab.movementType != XRBaseInteractable.MovementType.VelocityTracking)
                    throw new BuildFailedException($"{grab.name} is not using collision-safe velocity tracking.");
            }

            foreach (NearFarInteractor interactor in Object.FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (interactor.interactionAttachController is not InteractionAttachController attachController)
                    throw new BuildFailedException($"{interactor.name} has no configurable interaction attach controller.");
                if (attachController.useDistanceBasedVelocityScaling)
                    throw new BuildFailedException($"{interactor.name} still applies extra push/pull distance from controller velocity.");
                if (!attachController.useManipulationInput ||
                    attachController.manipulationYAxisMode != InteractionAttachController.ManipulationYAxisMode.Translate)
                {
                    throw new BuildFailedException($"{interactor.name} no longer supports joystick distance manipulation.");
                }
            }

            ValidateDisabledLocomotion<ContinuousMoveProvider>("continuous movement");
            ValidateDisabledLocomotion<JumpProvider>("jumping");
            ValidateDisabledLocomotion<ClimbProvider>("climbing");
            ValidateDisabledLocomotion<GrabMoveProvider>("grab movement");
            ValidateDisabledLocomotion<TwoHandedGrabMoveProvider>("two-handed grab movement");
            ValidateDisabledLocomotion<ClimbTeleportInteractor>("climb teleport movement");

            TeleportationProvider teleportationProvider = Object.FindFirstObjectByType<TeleportationProvider>(FindObjectsInactive.Include);
            if (teleportationProvider == null || !teleportationProvider.enabled || !teleportationProvider.gameObject.activeInHierarchy)
                throw new BuildFailedException("Teleportation provider must remain enabled as the only positional locomotion mode.");
        }

        private static void ValidateDisabledLocomotion<T>(string featureName) where T : Behaviour
        {
            foreach (T component in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (component.enabled && component.gameObject.activeInHierarchy)
                    throw new BuildFailedException($"XR {featureName} is still enabled on {component.name}.");
            }
        }
    }
}
