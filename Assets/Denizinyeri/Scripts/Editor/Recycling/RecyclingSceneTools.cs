using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Recycling.Editor
{
    /// <summary>
    /// Sahne kurulum araclari: kutu ekleme, cop spawn noktasi ekleme ve model
    /// degistirildikten sonra kutuyu yeniden olculendirme.
    ///
    /// Kutular hazir prefabtan degil, koddan kurulur; boylece gorsel model
    /// "Gorsel" cocugunda tek basina durur ve istedigin zaman degistirilebilir.
    /// </summary>
    public static class RecyclingSceneTools
    {
        // ==================================================================
        // Kutu ekleme
        // ==================================================================

        [MenuItem("GameObject/Denizinyeri/Kutu Ekle/Organik", false, 10)]
        static void AddOrganicBin() => CreateBinFromMenu(WasteCategory.Organic);

        [MenuItem("GameObject/Denizinyeri/Kutu Ekle/Plastik", false, 11)]
        static void AddPlasticBin() => CreateBinFromMenu(WasteCategory.Plastic);

        [MenuItem("GameObject/Denizinyeri/Kutu Ekle/Cam", false, 12)]
        static void AddGlassBin() => CreateBinFromMenu(WasteCategory.Glass);

        [MenuItem("GameObject/Denizinyeri/Kutu Ekle/Metal", false, 13)]
        static void AddMetalBin() => CreateBinFromMenu(WasteCategory.Metal);

        [MenuItem("GameObject/Denizinyeri/Kutu Ekle/Kâğıt", false, 14)]
        static void AddPaperBin() => CreateBinFromMenu(WasteCategory.Paper);

        [MenuItem("GameObject/Denizinyeri/Kutu Ekle/Evsel", false, 15)]
        static void AddHouseholdBin() => CreateBinFromMenu(WasteCategory.Household);

        static void CreateBinFromMenu(WasteCategory category)
        {
            GameObject bin = CreateBin(category, SceneViewPivot());
            Undo.RegisterCreatedObjectUndo(bin, "Kutu ekle");
            Selection.activeGameObject = bin;
            EditorGUIUtility.PingObject(bin);
        }

        /// <summary>
        /// Calisir durumda bir kutu kurar: kok objede trigger + RecycleBin,
        /// "Gorsel" cocugunda degistirilebilir model, "Fizik" altinda ic duvarlar.
        /// </summary>
        public static GameObject CreateBin(WasteCategory category, Vector3 position, Transform parent = null)
        {
            var root = new GameObject($"Kutu_{category}");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            root.AddComponent<BoxCollider>().isTrigger = true;
            RecycleBin bin = root.AddComponent<RecycleBin>();
            bin.SetCategory(category);

            GameObject visualPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(category.ToBinPrefabPath());
            if (visualPrefab != null)
            {
                var visual = (GameObject)PrefabUtility.InstantiatePrefab(visualPrefab, root.transform);
                visual.name = RecycleBin.VisualChildName;
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
            }
            else
            {
                Debug.LogWarning(
                    $"[Denizinyeri] {category.ToTurkishName()} kutusunun modeli bulunamadı " +
                    $"({category.ToBinPrefabPath()}). Kendi modelini \"{RecycleBin.VisualChildName}\" " +
                    "adıyla altına sürükle, sonra Inspector'dan \"Modeli yeniden ölçülendir\"e bas.",
                    root);
            }

            bin.FitToVisual();
            return root;
        }

        // ==================================================================
        // Spawn noktasi ekleme
        // ==================================================================

        [MenuItem("GameObject/Denizinyeri/Çöp Spawn Noktası", false, 30)]
        static void AddSpawnPointFromMenu()
        {
            GameObject point = CreateSpawnPoint(SceneViewPivot());
            Undo.RegisterCreatedObjectUndo(point, "Spawn noktası ekle");
            Selection.activeGameObject = point;
            EditorGUIUtility.PingObject(point);
        }

        /// <summary>
        /// Secili spawn noktalarini cogaltir — bir tanesini ayarlayip
        /// haritaya hizlica dagitmak icin.
        /// </summary>
        [MenuItem("Tools/Denizinyeri/Spawn/Seçili Noktayı 5 Kopyala", false, 61)]
        static void DuplicateSelectedSpawnPoints()
        {
            var created = new List<GameObject>();
            foreach (GameObject selected in Selection.gameObjects)
            {
                if (selected.GetComponent<WasteSpawnPoint>() == null)
                    continue;

                for (int i = 1; i <= 5; i++)
                {
                    GameObject copy = Object.Instantiate(selected, selected.transform.parent);
                    copy.name = $"{selected.name}_{i:00}";
                    copy.transform.position = selected.transform.position + new Vector3(i * 0.45f, 0f, 0f);
                    Undo.RegisterCreatedObjectUndo(copy, "Spawn noktası kopyala");
                    created.Add(copy);
                }
            }

            if (created.Count == 0)
                Debug.LogWarning("[Denizinyeri] Seçimde çöp spawn noktası yok.");
            else
                Selection.objects = created.ToArray();
        }

        public static GameObject CreateSpawnPoint(Vector3 position, Transform parent = null)
        {
            var point = new GameObject("CopSpawn");
            point.transform.SetParent(parent, false);
            point.transform.position = position;
            point.AddComponent<WasteSpawnPoint>();
            return point;
        }

        // ==================================================================
        // Bakim
        // ==================================================================

        /// <summary>Model degistirildikten sonra secili kutulari yeniden olculendirir.</summary>
        [MenuItem("Tools/Denizinyeri/Kutu/Seçili Kutuları Modele Göre Ölçülendir", false, 60)]
        static void RefitSelectedBins()
        {
            int count = 0;
            foreach (GameObject selected in Selection.gameObjects)
            {
                RecycleBin bin = selected.GetComponent<RecycleBin>();
                if (bin == null)
                    continue;

                Undo.RegisterFullObjectHierarchyUndo(bin.gameObject, "Kutuyu ölçülendir");
                bin.FitToVisual();
                EditorUtility.SetDirty(bin);
                count++;
            }

            Debug.Log(count == 0
                ? "[Denizinyeri] Seçimde geri dönüşüm kutusu yok."
                : $"[Denizinyeri] {count} kutu modeline göre yeniden ölçülendirildi.");
        }

        [MenuItem("Tools/Denizinyeri/Kutu/Sahnedeki Tüm Kutuları Ölçülendir", false, 61)]
        static void RefitAllBins()
        {
            RecycleBin[] bins = Object.FindObjectsByType<RecycleBin>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (RecycleBin bin in bins)
            {
                Undo.RegisterFullObjectHierarchyUndo(bin.gameObject, "Kutuyu ölçülendir");
                bin.FitToVisual();
                EditorUtility.SetDirty(bin);
            }

            Debug.Log($"[Denizinyeri] {bins.Length} kutu yeniden ölçülendirildi.");
        }

        // ==================================================================

        /// <summary>Sahne penceresinin baktigi nokta; yoksa orijin.</summary>
        static Vector3 SceneViewPivot()
        {
            SceneView view = SceneView.lastActiveSceneView;
            return view != null ? view.pivot : Vector3.zero;
        }
    }
}
