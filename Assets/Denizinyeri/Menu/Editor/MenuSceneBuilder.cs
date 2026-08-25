using System;
using System.Collections.Generic;
using System.IO;
using Denizinyeri.Recycling;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.UI;
using Object = UnityEngine.Object;

namespace Denizinyeri.Menu.Editor
{
    /// <summary>
    /// Menu sahnesini sifirdan kurar. Sahne elle dizilmez; tum yerlesim burada,
    /// olculerle birlikte durur — projedeki ClassroomBuilder ve RecyclingDemoBuilder
    /// ile ayni yaklasim.
    ///
    /// Unity kapaliyken proje kokunden:
    /// <code>
    /// Unity.exe -batchmode -quit -projectPath . \
    ///   -executeMethod Denizinyeri.Menu.Editor.MenuSceneBuilder.BuildBatch
    /// </code>
    /// </summary>
    public static class MenuSceneBuilder
    {
        private const string MenuRoot = "Assets/Denizinyeri/Menu";
        private const string ScenePath = MenuRoot + "/Scenes/DenizMenu.unity";
        private const string CatalogPath = MenuRoot + "/LevelCatalog.asset";
        private const string MaterialRoot = MenuRoot + "/Materials";
        private const string PrefabRoot = MenuRoot + "/Prefabs";
        private const string FontRoot = MenuRoot + "/Fonts";
        private const string FontPath = FontRoot + "/F_Menu_TurkishDynamic.asset";
        private const string CardPrefabPath = PrefabRoot + "/P_Menu_LevelCard.prefab";

        /// <summary>Bolum sahnelerine eklenen kopru nesnesinin adi.</summary>
        private const string BridgeName = "Menu Koprusu";

        private const string SceneRootName = "Denizinyeri_Menu";
        private const string EnvironmentGroup = "01_Ortam";
        private const string PropGroup = "02_Nesneler";

        private const string SourceFontPath = "Assets/VRTemplateAssets/Fonts/Inter/Inter-Regular.ttf";
        private const string FallbackFontPath = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
        private const string XrRigPath = "Assets/VRTemplateAssets/Prefabs/Setup/Complete XR Origin Set Up Variant.prefab";
        private const string HoverClipPath = "Assets/VRTemplateAssets/Audio/Button_14_hover.wav";
        private const string ClickClipPath = "Assets/VRTemplateAssets/Audio/Button_22_click.wav";
        private const string SkyboxShaderName = "Skybox/Horizontal Skybox";

        // --- Tuval olculeri (piksel). Sahnedeki metre karsiligi CanvasScale ile. ---
        private const float CanvasWidth = 1400f;
        private const float CanvasHeight = 900f;
        private const float CanvasScale = 0.0012f;
        private const float HeaderHeight = 118f;
        private const float BodyTop = 132f;
        private const float BodyHeight = 648f;
        private const float SideMargin = 36f;
        private const float BodyWidth = CanvasWidth - SideMargin * 2f;
        private const float ColumnWidth = 640f;
        private const float RightColumnX = 688f;

        private static readonly Vector3 PanelPosition = new(0f, 1.42f, 1.62f);

        private static TMP_FontAsset font;

        /// <summary>Menude listelenen bolumlerin varsayilan tanimi.</summary>
        private static readonly LevelEntry[] DefaultLevels =
        {
            new(
                "demo",
                "Geri Dönüşüm Turu",
                "Altı kutu, rastgele doğan atıklar, puan ve yıldız. Oyunun tam turu burada.",
                "RecyclingDemo",
                new Color(0.18f, 0.82f, 0.56f),
                0,
                true),
            new(
                "sinif",
                "Sınıf",
                "Denizinyeri sınıfı: dört kutulu geri dönüşüm köşesi ve serbest keşif.",
                "DenizSinif",
                new Color(0.12f, 0.48f, 0.95f),
                0,
                true),
            new(
                "kantin",
                "Kantin",
                "Organik ve plastik atığın yoğun olduğu okul kantini.",
                "KantinScene",
                new Color(0.98f, 0.72f, 0.08f),
                0,
                true),
            new(
                "gol",
                "Göl",
                "Su kirliliğinin etkisini gösteren açık alan bölümü.",
                "LakeScene",
                new Color(0.30f, 0.75f, 0.92f),
                3,
                true),
            new(
                "dag",
                "Dağ",
                "İklim değişikliği bölümü. Hazırlanıyor.",
                "MountainScene",
                new Color(0.78f, 0.83f, 0.86f),
                0,
                false)
        };

        // --- Giris noktalari --------------------------------------------------

        public static void BuildBatch()
        {
            try
            {
                Build();
                ValidateScene(SceneManager.GetActiveScene());
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"[Denizinyeri] Menü sahnesi kuruldu: {ScenePath}");
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Denizinyeri] Menü kurulum hatası: " + exception);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
            }
        }

        public static void ValidateBatch()
        {
            try
            {
                Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                ValidateScene(scene);
                Debug.Log("[Denizinyeri] Menü doğrulaması geçti.");
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Denizinyeri] Menü doğrulaması başarısız: " + exception);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Menu ve katalogdaki sahneleri Build Settings listesine ekler. Ayri bir
        /// komut: proje ayarlari ekip arkadaslarinin haberi olmadan degismesin.
        /// </summary>
        public static void AddScenesToBuildSettingsBatch()
        {
            try
            {
                AddScenesToBuildSettings();
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Denizinyeri] Build listesi güncellenemedi: " + exception);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Katalogdaki oynanabilir sahnelere menu koprusunu ekler: sonucu kaydeden
        /// <see cref="LevelResultReporter"/> ve konfor ayarlarini uygulayan
        /// <see cref="XrComfortApplier"/>. Var olan nesnelere dokunmaz, yalnizca
        /// eksikse tek bir "Menu Koprusu" nesnesi ekler.
        ///
        /// Sahne yeniden uretilirse (ornegin RecyclingDemoBuilder.BuildBatch) bu
        /// komutu tekrar calistirmak gerekir.
        /// </summary>
        public static void AttachToLevelsBatch()
        {
            try
            {
                AttachToLevels();
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Denizinyeri] Menü köprüsü eklenemedi: " + exception);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
            }
        }

        public static void AttachToLevels()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
                throw new BuildFailedException($"Bölüm listesi yok: {CatalogPath}");

            foreach (LevelEntry entry in catalog.Entries)
            {
                string path = FindScenePath(entry.SceneName);
                if (string.IsNullOrEmpty(path))
                    continue;

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                // Komut birden fazla kez calisabilir: onceki kopru silinip
                // yeniden kurulur, boylece sahnede kopya nesne birikmez.
                foreach (GameObject rootObject in scene.GetRootGameObjects())
                {
                    if (rootObject.name == BridgeName)
                        Object.DestroyImmediate(rootObject);
                }

                var bridge = new GameObject(BridgeName);
                bridge.AddComponent<XrComfortApplier>();
                bridge.AddComponent<ReturnToMenu>();

                // Sonuc kaydi yalnizca puanlamasi olan sahnelerde anlamli.
                if (Object.FindFirstObjectByType<RecyclingGameManager>(FindObjectsInactive.Include) != null)
                {
                    LevelResultReporter reporter = bridge.AddComponent<LevelResultReporter>();
                    var serialized = new SerializedObject(reporter);
                    serialized.FindProperty("levelId").stringValue = entry.Id;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }

                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                Debug.Log($"[Denizinyeri] Menü köprüsü kuruldu: {path}");
            }
        }

        public static void CapturePreviewBatch()
        {
            try
            {
                CapturePreview();
                if (Application.isBatchMode)
                    EditorApplication.Exit(0);
            }
            catch (Exception exception)
            {
                Debug.LogError("[Denizinyeri] Menü önizlemesi alınamadı: " + exception);
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
            }
        }

        // --- Kurulum ----------------------------------------------------------

        public static void Build()
        {
            EnsureFolder(MenuRoot + "/Scenes");
            EnsureFolder(MaterialRoot);
            EnsureFolder(PrefabRoot);
            EnsureFolder(FontRoot);

            MenuUiKit.ClearCache();
            MenuTextureKit.GenerateAll();
            MenuMeshyImporter.Prepare();
            MenuUiKit.Font = GetOrCreateFont();
            GetOrCreateCatalog();
            BuildCardPrefab();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Yeni sahne acilirken Unity kullanilmayan varliklari bellekten atar;
            // bundan once alinan referanslar "yok edilmis nesne" hâline gelir.
            // Bu yuzden varliklar sahne kurulduktan sonra yeniden yuklenir.
            MenuUiKit.ClearCache();
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            MenuUiKit.Font = font;

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            var cardPrefabObject = AssetDatabase.LoadAssetAtPath<GameObject>(CardPrefabPath);
            if (catalog == null || cardPrefabObject == null)
                throw new BuildFailedException("Menü varlıkları yüklenemedi (bölüm listesi / kart prefabı).");

            MenuLevelCard cardPrefab = cardPrefabObject.GetComponent<MenuLevelCard>();
            var root = new GameObject(SceneRootName);

            Transform environment = CreateGroup(EnvironmentGroup, root.transform);
            Transform props = CreateGroup(PropGroup, root.transform);
            Transform ui = CreateGroup("03_Menu", root.transform);
            Transform systems = CreateGroup("04_Sistem", root.transform);
            Transform xr = CreateGroup("05_XR", root.transform);

            BuildEnvironment(environment);
            BuildProps(props);

            ScreenFader fader = BuildFader(systems);
            MenuAudio audio = BuildAudio(systems);
            systems.gameObject.AddComponent<XrComfortApplier>();

            BuildMenu(ui, catalog, cardPrefab, fader);
            BuildXr(xr);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            if (audio == null)
                Debug.LogWarning("[Denizinyeri] Menü sesleri bulunamadı; menü sessiz çalışır.");
        }

        private static void BuildEnvironment(Transform parent)
        {
            RenderSettings.skybox = GetOrCreateSkybox();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.42f, 0.60f, 0.62f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.34f, 0.33f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.14f, 0.13f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.36f, 0.53f, 0.55f);
            RenderSettings.fogStartDistance = 14f;
            RenderSettings.fogEndDistance = 48f;

            var sunObject = new GameObject("Gunes");
            sunObject.transform.SetParent(parent, false);
            sunObject.transform.rotation = Quaternion.Euler(38f, 152f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;

            var fillObject = new GameObject("Dolgu Isigi");
            fillObject.transform.SetParent(parent, false);
            fillObject.transform.position = new Vector3(-1.6f, 2.4f, 0.6f);
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Point;
            fill.range = 9f;
            fill.intensity = 4.5f;
            fill.color = new Color(0.55f, 0.92f, 0.80f);
            fill.shadows = LightShadows.None;

            Material groundMaterial = GetOrCreateMaterial("M_Menu_Zemin", new Color(0.10f, 0.20f, 0.17f));
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "Zemin";
            ground.transform.SetParent(parent, false);
            ground.transform.position = new Vector3(0f, -0.05f, 0.6f);
            ground.transform.localScale = new Vector3(9f, 0.05f, 9f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

            // Zemin sadece gorsel: collider kalirsa isin dugmelere degil yere carpar.
            Object.DestroyImmediate(ground.GetComponent<Collider>());

            Material ringMaterial = GetOrCreateMaterial("M_Menu_Halka", new Color(0.09f, 0.34f, 0.27f));
            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Vurgu Halkasi";
            ring.transform.SetParent(parent, false);
            ring.transform.position = new Vector3(0f, -0.01f, 0.6f);
            ring.transform.localScale = new Vector3(2.9f, 0.02f, 2.9f);
            ring.GetComponent<Renderer>().sharedMaterial = ringMaterial;
            Object.DestroyImmediate(ring.GetComponent<Collider>());
        }

        private static void BuildProps(Transform parent)
        {
            // Kure panelin hemen ustunde durur; maskot ve tabela panelin iki yaninda,
            // gorus alanini kapatmayacak kadar geride. Adalar uzakta, derinlik icin.
            // Prefablarin tabani y=0'dadir: kurenin y degeri alt noktasidir,
            // panelin ust kenari (1.96 m) ile ustuste binmemesi icin buradan verilir.
            PlaceProp(parent, "P_Menu_Kure", new Vector3(0f, 2.00f, 1.80f), Quaternion.Euler(0f, 25f, 0f), 1f, 7f, 0.05f, 0f);
            PlaceProp(parent, "P_Menu_Maskot", new Vector3(-1.95f, 0f, 2.85f), Quaternion.Euler(0f, 34f, 0f), 1f, 0f, 0.018f, 0.35f);
            PlaceProp(parent, "P_Menu_Tabela", new Vector3(2.05f, 0f, 3.15f), Quaternion.Euler(0f, -40f, 0f), 1f, 0f, 0f, 0f);
            PlaceProp(parent, "P_Menu_Ada", new Vector3(-6.4f, -1.9f, 10.5f), Quaternion.Euler(0f, 15f, 0f), 3.2f, 2.5f, 0.09f, 0.2f);
            // Sag ada tabelayla ayni gorus acisina denk gelmesin diye daha uzakta
            // ve daha alcakta: yoksa ikisi ust uste binmis gorunuyor.
            PlaceProp(parent, "P_Menu_Ada", new Vector3(6.8f, -3.6f, 16f), Quaternion.Euler(0f, -40f, 0f), 2.8f, -2f, 0.07f, 0.7f);
        }

        private static void PlaceProp(
            Transform parent,
            string prefabName,
            Vector3 position,
            Quaternion rotation,
            float scale,
            float rotationSpeed,
            float bobHeight,
            float phase)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabRoot}/{prefabName}.prefab");
            if (prefab == null)
            {
                Debug.LogWarning($"[Denizinyeri] Menü modeli bulunamadı: {prefabName}");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.transform.SetLocalPositionAndRotation(position, rotation);
            instance.transform.localScale = Vector3.one * scale;

            if (rotationSpeed != 0f || bobHeight > 0f)
                instance.AddComponent<MenuProp>().Configure(rotationSpeed, bobHeight, 5.5f, phase);
        }

        private static ScreenFader BuildFader(Transform parent)
        {
            var faderObject = new GameObject("Kararma");
            faderObject.transform.SetParent(parent, false);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Yuzey";
            quad.transform.SetParent(faderObject.transform, false);
            quad.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            Object.DestroyImmediate(quad.GetComponent<Collider>());

            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GetOrCreateFadeMaterial();
            renderer.enabled = false;

            ScreenFader fader = faderObject.AddComponent<ScreenFader>();
            var serialized = new SerializedObject(fader);
            serialized.FindProperty("surface").objectReferenceValue = renderer;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return fader;
        }

        private static MenuAudio BuildAudio(Transform parent)
        {
            var audioObject = new GameObject("Menu Sesi");
            audioObject.transform.SetParent(parent, false);
            AudioSource source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;

            audioObject.AddComponent<VolumeChannel>().Configure(AudioChannel.Effects, 1f);

            var hover = AssetDatabase.LoadAssetAtPath<AudioClip>(HoverClipPath);
            var click = AssetDatabase.LoadAssetAtPath<AudioClip>(ClickClipPath);
            MenuAudio audio = audioObject.AddComponent<MenuAudio>();
            audio.Configure(hover, click, click);
            return hover == null && click == null ? null : audio;
        }

        private static void BuildXr(Transform parent)
        {
            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.transform.SetParent(parent, false);
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<XRUIInputModule>();

            var interactionManager = new GameObject("XR Interaction Manager");
            interactionManager.transform.SetParent(parent, false);
            interactionManager.AddComponent<XRInteractionManager>();

            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(XrRigPath);
            if (rigPrefab == null)
            {
                var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
                cameraObject.transform.SetParent(parent, false);
                cameraObject.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                cameraObject.AddComponent<Camera>();
                cameraObject.AddComponent<AudioListener>();
                Debug.LogWarning("[Denizinyeri] XR rig prefabı yok; yerine düz kamera kondu.");
                return;
            }

            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, parent);
            rig.name = "XR Origin - Menu";
            rig.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            foreach (Transform child in rig.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.StartsWith("Affordance Callout", StringComparison.Ordinal))
                    child.gameObject.SetActive(false);
            }

            // Menude arayuz isini sart: kapali kalirsa dugmelere basilamaz.
            foreach (NearFarInteractor interactor in rig.GetComponentsInChildren<NearFarInteractor>(true))
                interactor.enableUIInteraction = true;
        }

        // --- Menu tuvali ------------------------------------------------------

        private static void BuildMenu(Transform parent, LevelCatalog catalog, MenuLevelCard cardPrefab, ScreenFader fader)
        {
            var canvasObject = new GameObject("MenuCanvas", typeof(RectTransform));
            canvasObject.transform.SetParent(parent, false);

            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasObject.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 3f;
            canvasObject.AddComponent<TrackedDeviceGraphicRaycaster>();

            var canvasRect = (RectTransform)canvasObject.transform;
            canvasRect.sizeDelta = new Vector2(CanvasWidth, CanvasHeight);
            canvasRect.localScale = Vector3.one * CanvasScale;
            canvasRect.SetPositionAndRotation(PanelPosition, Quaternion.identity);

            MenuUiKit.MakePanel("Zemin", canvasRect, MenuUiKit.Backdrop).rectTransform.Fill();
            MenuUiKit.MakePanel("Cerceve", canvasRect, MenuUiKit.Stroke, MenuTextureKit.Outline).rectTransform.Fill();

            // Ust serit
            RectTransform header = MenuUiKit.Create("Ust", canvasRect).Place(SideMargin, 0f, BodyWidth, HeaderHeight);

            TextMeshProUGUI brand = MenuUiKit.MakeText("Marka", header, "GERİ DÖNÜŞÜM <color=#2ED18F>VR</color>", 38f, MenuUiKit.TextPrimary, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            brand.rectTransform.Place(0f, 22f, 620f, 46f);

            TextMeshProUGUI brandSub = MenuUiKit.MakeText("Marka Alt", header, "Denizinyeri • okullar için sıfır atık simülasyonu", 19f, MenuUiKit.TextMuted);
            brandSub.rectTransform.Place(2f, 70f, 620f, 26f);

            TextMeshProUGUI pageTitle = MenuUiKit.MakeText("Sayfa Basligi", header, string.Empty, 26f, MenuUiKit.TextMuted, TextAlignmentOptions.Right);
            pageTitle.rectTransform.Place(640f, 40f, 460f, 34f);

            MenuUiKit.ButtonParts backButton = MenuUiKit.MakeButton(
                "Geri",
                header,
                "Geri",
                24f,
                MenuTextureKit.IconBack,
                MenuUiKit.Surface,
                MenuUiKit.Accent,
                MenuUiKit.TextPrimary,
                MenuUiKit.Ink,
                true);
            backButton.Rect.Place(BodyWidth - 176f, 28f, 176f, 60f);

            Image divider = MenuUiKit.MakePanel("Ayrac", canvasRect, new Color(1f, 1f, 1f, 0.09f), MenuTextureKit.Bar);
            divider.rectTransform.Place(SideMargin, HeaderHeight, BodyWidth, 2f);

            // Govde
            RectTransform body = MenuUiKit.Create("Govde", canvasRect).Place(SideMargin, BodyTop, BodyWidth, BodyHeight);

            // Alt serit
            TextMeshProUGUI status = MenuUiKit.MakeText("Durum", canvasRect, string.Empty, 21f, MenuUiKit.Accent);
            status.rectTransform.Place(SideMargin, CanvasHeight - 76f, 900f, 30f);

            TextMeshProUGUI version = MenuUiKit.MakeText(
                "Surum",
                canvasRect,
                $"sürüm {PlayerSettings.bundleVersion} • Unity {Application.unityVersion}",
                18f,
                new Color(1f, 1f, 1f, 0.30f),
                TextAlignmentOptions.Right);
            version.rectTransform.Place(CanvasWidth - SideMargin - 620f, CanvasHeight - 74f, 620f, 26f);

            var loaderObject = new GameObject("Sahne Yukleyici");
            loaderObject.transform.SetParent(parent, false);
            MenuSceneLoader loader = loaderObject.AddComponent<MenuSceneLoader>();
            loader.Configure(fader, status);

            MainMenuController controller = canvasObject.AddComponent<MainMenuController>();

            var pages = new List<MenuPage>
            {
                BuildHomePage(body, controller),
                BuildLevelsPage(body, controller, cardPrefab),
                BuildHowToPage(body),
                BuildSettingsPage(body, controller),
                BuildCreditsPage(body),
                BuildQuitPage(body, controller)
            };

            controller.Configure(pages, catalog, loader, pageTitle, backButton.Rect.gameObject, null, status);
            backButton.Button.onClick.AddListener(controller.Back);

            // Sahne dosyasi da ana sayfa acikken kaydedilsin: editorde sahneyi
            // acan biri ust uste binmis alti sayfa gormesin.
            foreach (MenuPage page in pages)
                page.SetOpen(page.PageId == MainMenuController.HomePageId, true);

            backButton.Rect.gameObject.SetActive(false);
        }

        private static MenuPage CreatePage(Transform body, string id, string title, bool showBack)
        {
            RectTransform rect = MenuUiKit.Create($"Sayfa_{id}", body);
            rect.Fill();
            rect.gameObject.AddComponent<CanvasGroup>();
            MenuPage page = rect.gameObject.AddComponent<MenuPage>();
            page.Configure(id, title, showBack);
            return page;
        }

        private static MenuPage BuildHomePage(Transform body, MainMenuController controller)
        {
            MenuPage page = CreatePage(body, MainMenuController.HomePageId, string.Empty, false);
            Transform root = page.transform;

            TextMeshProUGUI headline = MenuUiKit.MakeText(
                "Baslik",
                root,
                "Atıkları ayır,\ndünyayı temizle.",
                46f,
                MenuUiKit.TextPrimary,
                TextAlignmentOptions.TopLeft,
                FontStyles.Bold);
            headline.rectTransform.Place(0f, 4f, ColumnWidth, 130f);
            headline.lineSpacing = -12f;

            TextMeshProUGUI paragraph = MenuUiKit.MakeText(
                "Aciklama",
                root,
                "Sınıfta, kantinde ve açık alanda dolaş; kâğıdı, plastiği, camı, metali, " +
                "organik ve evsel atığı doğru kutuya at. Doğru ayrıştırma seri yapar, " +
                "seri puanı büyütür.",
                21f,
                MenuUiKit.TextMuted);
            paragraph.rectTransform.Place(0f, 146f, ColumnWidth - 20f, 130f);

            string[] tileLabels = { "TOPLAM YILDIZ", "EN İYİ PUAN", "OYNANAN BÖLÜM" };
            var tileValues = new TextMeshProUGUI[tileLabels.Length];
            for (int index = 0; index < tileLabels.Length; index++)
            {
                Image tile = MenuUiKit.MakePanel($"Kutucuk_{index}", root, MenuUiKit.Surface, MenuTextureKit.Card);
                tile.rectTransform.Place(index * 208f, 292f, 192f, 108f);

                tileValues[index] = MenuUiKit.MakeText("Deger", tile.rectTransform, "—", 34f, MenuUiKit.Accent, TextAlignmentOptions.Center, FontStyles.Bold);
                tileValues[index].rectTransform.Place(0f, 16f, 192f, 44f);

                TextMeshProUGUI caption = MenuUiKit.MakeText("Etiket", tile.rectTransform, tileLabels[index], 15f, MenuUiKit.TextMuted, TextAlignmentOptions.Center);
                caption.rectTransform.Place(0f, 66f, 192f, 24f);
            }

            var summary = page.gameObject.AddComponent<MenuHomeSummary>();
            summary.Configure(controller, tileValues[0], tileValues[1], tileValues[2]);

            TextMeshProUGUI tip = MenuUiKit.MakeText(
                "Ipucu",
                root,
                "İpucu: kumandanın tetiğiyle uzaktan tut, sol çubukla yürü, sağ çubukla dön.",
                18f,
                new Color(1f, 1f, 1f, 0.38f),
                TextAlignmentOptions.TopLeft,
                FontStyles.Italic);
            tip.rectTransform.Place(0f, 424f, ColumnWidth, 48f);

            // Sag sutun: gezinme dugmeleri
            (string label, string icon, string page, bool primary)[] navigation =
            {
                ("OYNA", MenuTextureKit.IconPlay, null, true),
                ("BÖLÜMLER", MenuTextureKit.IconLevels, "levels", false),
                ("NASIL OYNANIR", MenuTextureKit.IconHowTo, "howto", false),
                ("AYARLAR", MenuTextureKit.IconSettings, "settings", false),
                ("EMEĞİ GEÇENLER", MenuTextureKit.IconStar, "credits", false),
                ("ÇIKIŞ", MenuTextureKit.IconExit, "quit", false)
            };

            const float buttonHeight = 88f;
            const float buttonSpacing = 14f;
            for (int index = 0; index < navigation.Length; index++)
            {
                (string label, string icon, string target, bool primary) = navigation[index];
                bool isQuit = target == "quit";

                MenuUiKit.ButtonParts parts = MenuUiKit.MakeButton(
                    $"Dugme_{index}",
                    root,
                    label,
                    primary ? 34f : 27f,
                    icon,
                    primary ? MenuUiKit.Accent : MenuUiKit.Surface,
                    isQuit ? MenuUiKit.Danger : MenuUiKit.Accent,
                    primary ? MenuUiKit.Ink : MenuUiKit.TextPrimary,
                    MenuUiKit.Ink,
                    isQuit);

                parts.Rect.Place(RightColumnX, 6f + index * (buttonHeight + buttonSpacing), BodyWidth - RightColumnX, buttonHeight);

                if (target == null)
                    parts.Button.onClick.AddListener(controller.PlayDefaultLevel);
                else
                {
                    string captured = target;
                    parts.Button.onClick.AddListener(() => controller.ShowPage(captured));
                }
            }

            return page;
        }

        private static MenuPage BuildLevelsPage(Transform body, MainMenuController controller, MenuLevelCard cardPrefab)
        {
            MenuPage page = CreatePage(body, "levels", "BÖLÜMLER", true);

            RectTransform container = MenuUiKit.Create("Kartlar", page.transform);
            container.Place(0f, 0f, BodyWidth, BodyHeight - 8f);

            var grid = container.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2((BodyWidth - 24f) * 0.5f, 150f);
            grid.spacing = new Vector2(24f, 20f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperLeft;

            MenuLevelList list = page.gameObject.AddComponent<MenuLevelList>();
            list.Configure(controller, container, cardPrefab);
            return page;
        }

        private static MenuPage BuildHowToPage(Transform body)
        {
            MenuPage page = CreatePage(body, "howto", "NASIL OYNANIR", true);
            Transform root = page.transform;

            MenuUiKit.MakeText("Baslik1", root, "KONTROLLER", 22f, MenuUiKit.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold)
                .rectTransform.Place(0f, 0f, ColumnWidth, 30f);

            (string title, string detail)[] controls =
            {
                ("Tut ve bırak", "Tetik ile yakından tut, uzaktan ışınla çek."),
                ("Mesafe ayarı", "Uzaktan tutarken çubuğu ileri/geri it."),
                ("Yürü", "Sol çubuk. Ayarlardan kapatılabilir."),
                ("Işınlan", "Çubuğu ileri it, zemine nişan al, bırak."),
                ("Dön", "Sağ çubuk. Snap veya yumuşak dönüş seçilebilir."),
                ("Menü", "Kumanda ışınını panele tut, tetiğe bas.")
            };

            for (int index = 0; index < controls.Length; index++)
            {
                float y = 44f + index * 92f;
                Image row = MenuUiKit.MakePanel($"Kontrol_{index}", root, MenuUiKit.Surface, MenuTextureKit.Card);
                row.rectTransform.Place(0f, y, ColumnWidth - 16f, 80f);

                MenuUiKit.MakeText("Baslik", row.rectTransform, controls[index].title, 24f, MenuUiKit.TextPrimary, TextAlignmentOptions.TopLeft, FontStyles.Bold)
                    .rectTransform.Place(24f, 12f, 560f, 30f);

                MenuUiKit.MakeText("Detay", row.rectTransform, controls[index].detail, 18f, MenuUiKit.TextMuted)
                    .rectTransform.Place(24f, 44f, 560f, 26f);
            }

            MenuUiKit.MakeText("Baslik2", root, "ATIK TÜRLERİ VE KUTU RENKLERİ", 22f, MenuUiKit.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold)
                .rectTransform.Place(RightColumnX, 0f, BodyWidth - RightColumnX, 30f);

            // Kategori adi ve rengi WasteCategoryExtensions'tan gelir; burada
            // tekrar yazilmaz, oyunla menu her zaman ayni sekilde konusur.
            WasteCategory[] categories = WasteCategoryExtensions.DisplayOrder;
            for (int index = 0; index < categories.Length; index++)
            {
                WasteCategory category = categories[index];
                float y = 44f + index * 92f;

                Image row = MenuUiKit.MakePanel($"Kategori_{category}", root, MenuUiKit.Surface, MenuTextureKit.Card);
                row.rectTransform.Place(RightColumnX, y, BodyWidth - RightColumnX, 80f);

                Image chip = MenuUiKit.MakeIcon("Renk", row.rectTransform, MenuTextureKit.Circle, category.ToDisplayColor());
                chip.rectTransform.Place(22f, 22f, 36f, 36f);

                MenuUiKit.MakeText("Ad", row.rectTransform, category.ToTurkishName().ToUpperInvariant(), 24f, MenuUiKit.TextPrimary, TextAlignmentOptions.TopLeft, FontStyles.Bold)
                    .rectTransform.Place(76f, 12f, 300f, 30f);

                MenuUiKit.MakeText("Ornek", row.rectTransform, CategoryExamples(category), 18f, MenuUiKit.TextMuted)
                    .rectTransform.Place(76f, 44f, 520f, 26f);
            }

            return page;
        }

        private static string CategoryExamples(WasteCategory category)
        {
            return category switch
            {
                WasteCategory.Paper => "Kâğıt topu, karton kutu, gazete",
                WasteCategory.Plastic => "PET şişe, poşet, plastik kapak",
                WasteCategory.Glass => "Cam şişe, kavanoz",
                WasteCategory.Metal => "Teneke kutu, konserve, alüminyum",
                WasteCategory.Organic => "Elma çöpü, muz kabuğu, yemek artığı",
                WasteCategory.Household => "Peçete, kırık seramik, süpürge tozu",
                _ => string.Empty
            };
        }

        private static MenuPage BuildSettingsPage(Transform body, MainMenuController controller)
        {
            MenuPage page = CreatePage(body, "settings", "AYARLAR", true);
            Transform root = page.transform;

            const float rowHeight = 58f;
            const float rowGap = 8f;
            const float labelWidth = 196f;

            float leftY = 0f;
            leftY = SectionHeader(root, "SES", 0f, leftY, ColumnWidth);

            Slider master = SliderRow(root, "Ana ses", 0f, leftY, ColumnWidth, labelWidth, rowHeight, 0f, 1f, out TextMeshProUGUI masterValue);
            leftY += rowHeight + rowGap;
            Slider music = SliderRow(root, "Müzik", 0f, leftY, ColumnWidth, labelWidth, rowHeight, 0f, 1f, out TextMeshProUGUI musicValue);
            leftY += rowHeight + rowGap;
            Slider effects = SliderRow(root, "Efektler", 0f, leftY, ColumnWidth, labelWidth, rowHeight, 0f, 1f, out TextMeshProUGUI effectsValue);
            leftY += rowHeight + 28f;

            leftY = SectionHeader(root, "KONFOR", 0f, leftY, ColumnWidth);
            SegmentedControl move = SegmentRow(root, "Hareket", new[] { "Işınlanma", "Yürüme", "İkisi" }, 0f, leftY, ColumnWidth, labelWidth, rowHeight);
            leftY += rowHeight + rowGap;
            SegmentedControl turn = SegmentRow(root, "Dönüş", new[] { "Snap", "Yumuşak" }, 0f, leftY, ColumnWidth, labelWidth, rowHeight);
            leftY += rowHeight + rowGap;
            SegmentedControl snapAngle = SegmentRow(root, "Snap açısı", new[] { "30°", "45°", "60°" }, 0f, leftY, ColumnWidth, labelWidth, rowHeight);
            CanvasGroup snapGroup = snapAngle.transform.parent.parent.gameObject.AddComponent<CanvasGroup>();
            leftY += rowHeight + rowGap;
            SegmentedControl vignette = SegmentRow(root, "Tünel etkisi", new[] { "Kapalı", "Az", "Çok" }, 0f, leftY, ColumnWidth, labelWidth, rowHeight);

            float rightY = 0f;
            float rightWidth = BodyWidth - RightColumnX;
            rightY = SectionHeader(root, "OYUN", RightColumnX, rightY, rightWidth);

            SegmentedControl hand = SegmentRow(root, "El tercihi", new[] { "Sağ", "Sol" }, RightColumnX, rightY, rightWidth, labelWidth, rowHeight);
            rightY += rowHeight + rowGap;
            SegmentedControl difficulty = SegmentRow(root, "Zorluk", new[] { "Kolay", "Normal", "Zor" }, RightColumnX, rightY, rightWidth, labelWidth, rowHeight);
            rightY += rowHeight + rowGap;
            SegmentedControl hints = SegmentRow(root, "İpuçları", new[] { "Açık", "Kapalı" }, RightColumnX, rightY, rightWidth, labelWidth, rowHeight);
            rightY += rowHeight + rowGap;
            SegmentedControl haptics = SegmentRow(root, "Titreşim", new[] { "Açık", "Kapalı" }, RightColumnX, rightY, rightWidth, labelWidth, rowHeight);
            rightY += rowHeight + rowGap;
            Slider height = SliderRow(root, "Boy ayarı", RightColumnX, rightY, rightWidth, labelWidth, rowHeight, MenuSettings.MinHeightOffset, MenuSettings.MaxHeightOffset, out TextMeshProUGUI heightValue);
            rightY += rowHeight + 28f;

            MenuUiKit.ButtonParts reset = MenuUiKit.MakeButton("Varsayilan", root, "Varsayılana dön", 24f, null, MenuUiKit.Surface, MenuUiKit.Accent, MenuUiKit.TextPrimary, MenuUiKit.Ink, false, true);
            reset.Rect.Place(RightColumnX, rightY, rightWidth, 62f);
            rightY += 74f;

            MenuUiKit.ButtonParts resetProgress = MenuUiKit.MakeButton("IlerlemeSifirla", root, "İlerlemeyi sıfırla", 24f, null, MenuUiKit.Surface, MenuUiKit.Danger, MenuUiKit.TextMuted, MenuUiKit.Ink, false, true);
            resetProgress.Rect.Place(RightColumnX, rightY, rightWidth, 62f);
            resetProgress.Button.onClick.AddListener(controller.ResetProgress);

            MenuSettingsPanel panel = page.gameObject.AddComponent<MenuSettingsPanel>();
            panel.Configure(
                master, masterValue,
                music, musicValue,
                effects, effectsValue,
                move, turn, snapAngle, snapGroup,
                vignette, hand, difficulty,
                hints, haptics,
                height, heightValue);

            reset.Button.onClick.AddListener(panel.ResetToDefaults);
            return page;
        }

        private static float SectionHeader(Transform parent, string title, float x, float y, float width)
        {
            MenuUiKit.MakeText($"Bolum_{title}", parent, title, 20f, MenuUiKit.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold)
                .rectTransform.Place(x, y, width, 28f);
            return y + 34f;
        }

        private static Slider SliderRow(
            Transform parent,
            string label,
            float x,
            float y,
            float width,
            float labelWidth,
            float height,
            float min,
            float max,
            out TextMeshProUGUI valueText)
        {
            RectTransform row = MenuUiKit.MakeRow($"Satir_{label}", parent, label, labelWidth, height, out RectTransform control);
            row.Place(x, y, width, height);

            Slider slider = MenuUiKit.MakeSlider("Kaydirici", control, min, max);
            RectTransform sliderRect = slider.GetComponent<RectTransform>();
            sliderRect.Fill();
            sliderRect.offsetMin = new Vector2(0f, 0f);
            sliderRect.offsetMax = new Vector2(-96f, 0f);

            valueText = MenuUiKit.MakeText("Deger", control, "—", 21f, MenuUiKit.TextPrimary, TextAlignmentOptions.Right);
            RectTransform valueRect = valueText.rectTransform;
            valueRect.anchorMin = new Vector2(1f, 0f);
            valueRect.anchorMax = new Vector2(1f, 1f);
            valueRect.pivot = new Vector2(1f, 0.5f);
            valueRect.sizeDelta = new Vector2(90f, 0f);
            valueRect.anchoredPosition = Vector2.zero;
            valueText.alignment = TextAlignmentOptions.Right;
            return slider;
        }

        private static SegmentedControl SegmentRow(
            Transform parent,
            string label,
            IReadOnlyList<string> options,
            float x,
            float y,
            float width,
            float labelWidth,
            float height)
        {
            RectTransform row = MenuUiKit.MakeRow($"Satir_{label}", parent, label, labelWidth, height, out RectTransform control);
            row.Place(x, y, width, height);

            SegmentedControl segmented = MenuUiKit.MakeSegmented("Secenekler", control, options, height - 8f);
            RectTransform rect = segmented.GetComponent<RectTransform>();
            rect.Fill();
            rect.offsetMin = new Vector2(0f, 4f);
            rect.offsetMax = new Vector2(0f, -4f);
            return segmented;
        }

        private static MenuPage BuildCreditsPage(Transform body)
        {
            MenuPage page = CreatePage(body, "credits", "EMEĞİ GEÇENLER", true);
            Transform root = page.transform;

            MenuUiKit.MakeText("Baslik1", root, "EKİP", 22f, MenuUiKit.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold)
                .rectTransform.Place(0f, 0f, ColumnWidth, 30f);

            string[] team = { "Deniz", "Ekrem", "Gamze", "Muhammed" };
            for (int index = 0; index < team.Length; index++)
            {
                Image row = MenuUiKit.MakePanel($"Uye_{index}", root, MenuUiKit.Surface, MenuTextureKit.Card);
                row.rectTransform.Place(0f, 42f + index * 78f, ColumnWidth - 16f, 66f);

                MenuUiKit.MakeText("Ad", row.rectTransform, team[index], 26f, MenuUiKit.TextPrimary, TextAlignmentOptions.TopLeft, FontStyles.Bold)
                    .rectTransform.Place(24f, 18f, 400f, 32f);
            }

            MenuUiKit.MakeText("Baslik2", root, "KULLANILAN TEKNOLOJİLER", 22f, MenuUiKit.Accent, TextAlignmentOptions.TopLeft, FontStyles.Bold)
                .rectTransform.Place(RightColumnX, 0f, BodyWidth - RightColumnX, 30f);

            MenuUiKit.MakeText(
                    "Teknoloji",
                    root,
                    "• Unity 6 — Universal Render Pipeline\n" +
                    "• XR Interaction Toolkit — OpenXR\n" +
                    "• TextMesh Pro — Inter yazı tipi\n" +
                    "• Meshy — menüdeki 3B modeller\n" +
                    "• Prosedürel mesh, doku ve arayüz üretimi",
                    21f,
                    MenuUiKit.TextMuted)
                .rectTransform.Place(RightColumnX, 42f, BodyWidth - RightColumnX, 200f);

            MenuUiKit.MakeText(
                    "Not",
                    root,
                    "Bu menü sahnesi Assets/Denizinyeri/Menu altında kendi klasöründe durur; " +
                    "ekip arkadaşlarının sahneleri ve varlıkları değiştirilmez.",
                    18f,
                    new Color(1f, 1f, 1f, 0.35f))
                .rectTransform.Place(RightColumnX, 262f, BodyWidth - RightColumnX, 110f);

            return page;
        }

        private static MenuPage BuildQuitPage(Transform body, MainMenuController controller)
        {
            MenuPage page = CreatePage(body, "quit", "ÇIKIŞ", true);

            Image card = MenuUiKit.MakePanel("Onay", page.transform, MenuUiKit.SurfaceStrong, MenuTextureKit.Card);
            card.rectTransform.Place((BodyWidth - 760f) * 0.5f, 150f, 760f, 300f);

            MenuUiKit.MakeText("Soru", card.rectTransform, "Oyundan çıkılsın mı?", 34f, MenuUiKit.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold)
                .rectTransform.Place(0f, 52f, 760f, 44f);

            MenuUiKit.MakeText("Aciklama", card.rectTransform, "Ayarlar ve bölüm ilerlemesi kayıtlı kalır.", 20f, MenuUiKit.TextMuted, TextAlignmentOptions.Center)
                .rectTransform.Place(0f, 104f, 760f, 30f);

            MenuUiKit.ButtonParts yes = MenuUiKit.MakeButton("Evet", card.rectTransform, "ÇIK", 26f, null, MenuUiKit.Surface, MenuUiKit.Danger, MenuUiKit.TextPrimary, MenuUiKit.Ink, false, true);
            yes.Rect.Place(120f, 176f, 240f, 72f);
            yes.Button.onClick.AddListener(controller.QuitGame);

            MenuUiKit.ButtonParts no = MenuUiKit.MakeButton("Hayir", card.rectTransform, "VAZGEÇ", 26f, null, MenuUiKit.Accent, MenuUiKit.Accent, MenuUiKit.Ink, MenuUiKit.Ink, true, true);
            no.Rect.Place(400f, 176f, 240f, 72f);
            no.Button.onClick.AddListener(controller.Back);

            return page;
        }

        // --- Bolum karti prefabi ---------------------------------------------

        private static MenuLevelCard BuildCardPrefab()
        {
            var canvasObject = new GameObject("TempCanvas", typeof(RectTransform), typeof(Canvas));
            RectTransform cardRect = MenuUiKit.Create("P_Menu_LevelCard", canvasObject.transform);
            cardRect.Place(0f, 0f, 652f, 150f);

            var background = cardRect.gameObject.AddComponent<Image>();
            background.sprite = MenuUiKit.LoadSprite(MenuTextureKit.Card);
            background.type = Image.Type.Sliced;
            background.pixelsPerUnitMultiplier = 1f;
            background.color = MenuUiKit.Surface;

            var button = cardRect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            var behaviour = cardRect.gameObject.AddComponent<MenuButton>();
            behaviour.Configure(
                background,
                null,
                null,
                MenuUiKit.Surface,
                MenuUiKit.AccentDim,
                MenuUiKit.TextPrimary,
                MenuUiKit.TextPrimary,
                false);

            Image stripe = MenuUiKit.MakePanel("Serit", cardRect, MenuUiKit.Accent, MenuTextureKit.Bar);
            stripe.rectTransform.Place(18f, 22f, 8f, 106f);

            TextMeshProUGUI title = MenuUiKit.MakeText("Baslik", cardRect, "Bölüm", 27f, MenuUiKit.TextPrimary, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            title.rectTransform.Place(44f, 18f, 420f, 34f);

            TextMeshProUGUI description = MenuUiKit.MakeText("Aciklama", cardRect, string.Empty, 18f, MenuUiKit.TextMuted);
            description.rectTransform.Place(44f, 54f, 430f, 56f);

            TextMeshProUGUI record = MenuUiKit.MakeText("Kayit", cardRect, string.Empty, 17f, MenuUiKit.Accent);
            record.rectTransform.Place(44f, 112f, 380f, 26f);

            TextMeshProUGUI state = MenuUiKit.MakeText("Durum", cardRect, string.Empty, 17f, MenuUiKit.Danger, TextAlignmentOptions.Right);
            state.rectTransform.Place(400f, 112f, 232f, 26f);

            var stars = new Image[3];
            for (int index = 0; index < stars.Length; index++)
            {
                stars[index] = MenuUiKit.MakeIcon($"Yildiz_{index}", cardRect, MenuTextureKit.IconStar, new Color(1f, 1f, 1f, 0.16f));
                stars[index].rectTransform.Place(524f + index * 38f, 22f, 32f, 32f);
            }

            MenuLevelCard card = cardRect.gameObject.AddComponent<MenuLevelCard>();
            card.Configure(title, description, record, state, stripe, button, behaviour, stars);

            EnsureFolder(PrefabRoot);
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(cardRect.gameObject, CardPrefabPath);
            Object.DestroyImmediate(canvasObject);
            return saved.GetComponent<MenuLevelCard>();
        }

        // --- Varliklar --------------------------------------------------------

        private static LevelCatalog GetOrCreateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog != null)
                return catalog;

            catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            catalog.SetEntries(DefaultLevels);
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static Material GetOrCreateSkybox()
        {
            const string path = MaterialRoot + "/M_Menu_Gokyuzu.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find(SkyboxShaderName) ?? Shader.Find("Skybox/Procedural");
                if (shader == null)
                    throw new BuildFailedException("Gökyüzü için uygun bir shader bulunamadı.");

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_Color1"))
            {
                material.SetColor("_Color1", new Color(0.09f, 0.30f, 0.36f));
                material.SetColor("_Color2", new Color(0.66f, 0.87f, 0.80f));
                material.SetColor("_Color3", new Color(0.05f, 0.11f, 0.11f));
                material.SetFloat("_Exponent1", 3.5f);
                material.SetFloat("_Exponent2", 5f);
                material.SetFloat("_Intensity", 1f);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material GetOrCreateFadeMaterial()
        {
            const string path = MaterialRoot + "/M_Menu_Kararma.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null)
                    throw new BuildFailedException("URP Unlit shader bulunamadı.");

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            // Saydam ayari: kararma alfasi 0'dan 1'e gidebilsin.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Overlay;
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetColor("_BaseColor", new Color(0f, 0f, 0f, 0f));
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Ortam malzemesi. Zemin ve halka gibi genis duz yuzeylerde GI
        /// kademelendirmesi ve outline kapali tutulur: birincisi lekelenmeye,
        /// ikincisi zeminin cevresinde kalin siyah bir halkaya yol aciyor.
        /// </summary>
        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialRoot}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = MenuToonMaterial.FindShader();
            if (shader == null)
                throw new BuildFailedException("Toon ya da URP Lit shader bulunamadı.");

            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else if (material.shader != shader)
            {
                material.shader = shader;
            }

            material.SetColor("_BaseColor", color);
            MenuToonMaterial.ApplyPalette(material, 0f, outline: false);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static TMP_FontAsset GetOrCreateFont()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (existing != null)
                return existing;

            var source = AssetDatabase.LoadAssetAtPath<Font>(SourceFontPath)
                         ?? AssetDatabase.LoadAssetAtPath<Font>(FallbackFontPath);
            if (source == null)
                throw new BuildFailedException($"Yazı tipi bulunamadı: {SourceFontPath}");

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(
                source,
                90,
                9,
                GlyphRenderMode.SDFAA,
                1024,
                1024,
                AtlasPopulationMode.Dynamic,
                true);

            fontAsset.name = "F_Menu_TurkishDynamic";
            fontAsset.isMultiAtlasTexturesEnabled = true;
            AssetDatabase.CreateAsset(fontAsset, FontPath);
            AssetDatabase.AddObjectToAsset(fontAsset.material, fontAsset);
            AssetDatabase.AddObjectToAsset(fontAsset.atlasTexture, fontAsset);

            const string characters =
                "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
                "ÇĞİÖŞÜçğıöşüÂâÎîÛû" +
                " .,;:!?%+-–/()•★°“”'";
            if (!fontAsset.TryAddCharacters(characters, out string missing))
                Debug.LogWarning($"[Denizinyeri] Menü yazı tipinde eksik karakterler: {missing}");

            EditorUtility.SetDirty(fontAsset);
            AssetDatabase.SaveAssets();
            return fontAsset;
        }

        // --- Build listesi ----------------------------------------------------

        public static void AddScenesToBuildSettings()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var added = new List<string>();

            void Add(string path)
            {
                if (string.IsNullOrEmpty(path))
                    return;

                foreach (EditorBuildSettingsScene existing in scenes)
                {
                    if (existing.path == path)
                        return;
                }

                scenes.Add(new EditorBuildSettingsScene(path, true));
                added.Add(path);
            }

            // Menu her zaman ilk sirada olmali: oyun menuden acilsin.
            scenes.RemoveAll(scene => scene.path == ScenePath);
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));

            if (catalog != null)
            {
                foreach (LevelEntry entry in catalog.Entries)
                    Add(FindScenePath(entry.SceneName));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"[Denizinyeri] Build listesi güncellendi. Menü ilk sırada, eklenen sahneler: " +
                      (added.Count == 0 ? "yok" : string.Join(", ", added)));
        }

        private static string FindScenePath(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return null;

            foreach (string guid in AssetDatabase.FindAssets($"t:Scene {sceneName}"))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == sceneName)
                    return path;
            }

            Debug.LogWarning($"[Denizinyeri] Sahne bulunamadı: {sceneName}");
            return null;
        }

        // --- Onizleme ---------------------------------------------------------

        /// <summary>
        /// Her sayfayi tek tek acip PNG alir. Sayfalar calisma zamaninda gorunur
        /// oldugu icin burada elle acilir; ayrica listeler ve ayar degerleri de
        /// tazelenir, boylece onizleme oyundaki hâliyle ayni olur.
        /// </summary>
        private static void CapturePreview()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            const string previewFolder = MenuRoot + "/Preview";
            EnsureFolder(previewFolder);

            MenuPage[] pages = Object.FindObjectsByType<MenuPage>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var controller = Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);
            GameObject backButton = null;
            if (controller != null)
            {
                var serialized = new SerializedObject(controller);
                backButton = serialized.FindProperty("backButton").objectReferenceValue as GameObject;
            }

            foreach (MenuPage target in pages)
            {
                foreach (MenuPage page in pages)
                    page.SetOpen(page == target, true);

                if (backButton != null)
                    backButton.SetActive(target.ShowBackButton);

                foreach (MenuLevelList list in target.GetComponentsInChildren<MenuLevelList>(true))
                    list.Rebuild();
                foreach (MenuSettingsPanel panel in target.GetComponentsInChildren<MenuSettingsPanel>(true))
                    panel.Refresh();
                foreach (MenuHomeSummary summary in target.GetComponentsInChildren<MenuHomeSummary>(true))
                    summary.Refresh();

                Capture($"{previewFolder}/Menu_{target.PageId}.png");
            }

            // Sahne onizleme icin degistirildi; kaydetmeden kapat.
            foreach (MenuPage page in pages)
                page.SetOpen(page.PageId == MainMenuController.HomePageId, true);
        }

        private static void Capture(string previewPath)
        {
            var cameraObject = new GameObject("Preview Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 62f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 60f;
            cameraObject.transform.position = new Vector3(0f, 1.6f, -0.35f);
            cameraObject.transform.LookAt(PanelPosition + new Vector3(0f, 0.08f, 0f));

            const int width = 1600;
            const int height = 900;
            var renderTexture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture previous = RenderTexture.active;

            camera.targetTexture = renderTexture;
            RenderTexture.active = renderTexture;
            camera.Render();
            image.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            image.Apply();

            File.WriteAllBytes(ToSystemPath(previewPath), image.EncodeToPNG());

            camera.targetTexture = null;
            RenderTexture.active = previous;
            Object.DestroyImmediate(renderTexture);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(cameraObject);

            AssetDatabase.ImportAsset(previewPath, ImportAssetOptions.ForceUpdate);
            Debug.Log($"[Denizinyeri] Menü önizlemesi: {previewPath}");
        }

        // --- Dogrulama --------------------------------------------------------

        private static void ValidateScene(Scene scene)
        {
            if (!scene.IsValid() || scene.path != ScenePath)
                throw new BuildFailedException($"Beklenmeyen sahne: {scene.path}");

            var controller = Object.FindFirstObjectByType<MainMenuController>(FindObjectsInactive.Include);
            if (controller == null)
                throw new BuildFailedException("MainMenuController yok.");
            if (controller.Catalog == null)
                throw new BuildFailedException("Menüye bölüm listesi bağlanmamış.");
            if (controller.SceneLoader == null)
                throw new BuildFailedException("Menüye sahne yükleyici bağlanmamış.");

            MenuPage[] pages = Object.FindObjectsByType<MenuPage>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (pages.Length != 6)
                throw new BuildFailedException($"6 sayfa bekleniyordu, {pages.Length} bulundu.");

            var ids = new HashSet<string>();
            foreach (MenuPage page in pages)
            {
                if (!ids.Add(page.PageId))
                    throw new BuildFailedException($"Aynı sayfa kimliği iki kez kullanılmış: {page.PageId}");
            }

            if (!ids.Contains(MainMenuController.HomePageId))
                throw new BuildFailedException("Ana sayfa yok.");

            // XR rig'in kendi tuvalleri de sahnede: menu tuvalini kontrolcunun
            // uzerinden buluyoruz, rastgele bir Canvas'i dogrulamak yaniltir.
            Canvas canvas = controller.GetComponent<Canvas>();
            if (canvas == null || canvas.renderMode != RenderMode.WorldSpace)
                throw new BuildFailedException("Menü tuvali dünya uzayında değil.");
            if (canvas.GetComponent<TrackedDeviceGraphicRaycaster>() == null)
                throw new BuildFailedException("Tuvalde TrackedDeviceGraphicRaycaster yok; VR ışını menüye değmez.");

            if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
                throw new BuildFailedException("EventSystem yok.");
            if (Object.FindFirstObjectByType<XRUIInputModule>(FindObjectsInactive.Include) == null)
                throw new BuildFailedException("XRUIInputModule yok.");
            if (Object.FindFirstObjectByType<XRInteractionManager>(FindObjectsInactive.Include) == null)
                throw new BuildFailedException("XRInteractionManager yok.");
            if (Object.FindFirstObjectByType<ScreenFader>(FindObjectsInactive.Include) == null)
                throw new BuildFailedException("Sahne geçişi için kararma yok.");
            if (Object.FindFirstObjectByType<MenuSettingsPanel>(FindObjectsInactive.Include) == null)
                throw new BuildFailedException("Ayar sayfası bağlanmamış.");
            if (Object.FindFirstObjectByType<XrComfortApplier>(FindObjectsInactive.Include) == null)
                throw new BuildFailedException("Konfor ayarlarını uygulayan bileşen yok.");

            var list = Object.FindFirstObjectByType<MenuLevelList>(FindObjectsInactive.Include);
            if (list == null)
                throw new BuildFailedException("Bölüm listesi yok.");

            if (Camera.main == null)
                throw new BuildFailedException("Sahnede MainCamera etiketli kamera yok.");

            // Menunun kendi yuzeyleri projenin ortak toon shader'ini kullanmali;
            // yoksa menu, oyunun geri kalanindan baska bir dunya gibi duruyor.
            // Yalnizca bizim kurdugumuz iki grup denetlenir: XR rig'in kendi
            // kumanda modelleri ve kararma yuzeyi bu kuralin disinda.
            if (Shader.Find(MenuToonMaterial.ShaderName) != null)
            {
                foreach (string groupName in new[] { EnvironmentGroup, PropGroup })
                {
                    Transform group = FindGroup(scene, groupName);
                    if (group == null)
                        throw new BuildFailedException($"Sahnede {groupName} grubu yok.");

                    foreach (MeshRenderer renderer in group.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            if (material != null && material.shader != null && material.shader.name != MenuToonMaterial.ShaderName)
                                throw new BuildFailedException($"{renderer.name} toon shader kullanmıyor: {material.shader.name}");
                        }
                    }
                }
            }

            // Menu nesneleri isini kesmemeli: tuvalin onunde collider olmamali.
            foreach (Collider collider in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (collider.isTrigger || collider.GetComponentInParent<Canvas>() != null)
                    continue;

                Vector3 point = collider.bounds.ClosestPoint(PanelPosition);
                if (Vector3.Distance(point, PanelPosition) < 0.4f)
                    throw new BuildFailedException($"{collider.name} menü panelinin önünü kapatıyor.");
            }
        }

        // --- Yardimcilar ------------------------------------------------------

        /// <summary>Sahne kokunun altindaki bir grubu adiyla bulur.</summary>
        private static Transform FindGroup(Scene scene, string groupName)
        {
            foreach (GameObject rootObject in scene.GetRootGameObjects())
            {
                if (rootObject.name != SceneRootName)
                    continue;

                return rootObject.transform.Find(groupName);
            }

            return null;
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            var group = new GameObject(name);
            group.transform.SetParent(parent, false);
            return group.transform;
        }

        private static string ToSystemPath(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            return Path.Combine(projectRoot, assetPath.Replace('/', Path.DirectorySeparatorChar));
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent))
                EnsureFolder(parent);

            AssetDatabase.CreateFolder(parent ?? "Assets", name);
        }
    }
}
