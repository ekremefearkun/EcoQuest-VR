using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Recycling.Editor
{
    /// <summary>
    /// Kutu Inspector'i: kategori rengi ve modeli degistirdikten sonra
    /// olculeri yeniden hesaplayan dugme.
    /// </summary>
    [CustomEditor(typeof(RecycleBin))]
    [CanEditMultipleObjects]
    public sealed class RecycleBinInspector : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var bin = (RecycleBin)target;

            EditorGUILayout.Space(6f);

            if (!serializedObject.isEditingMultipleObjects)
            {
                Rect row = EditorGUILayout.GetControlRect(false, 20f);
                EditorGUI.DrawRect(new Rect(row.x, row.y + 2f, 18f, 16f), bin.AcceptedCategory.ToDisplayColor());
                EditorGUI.LabelField(
                    new Rect(row.x + 24f, row.y, row.width - 24f, row.height),
                    $"{bin.AcceptedCategory.ToTurkishName()} atıklarını kabul eder");

                if (bin.Visual == bin.transform)
                {
                    EditorGUILayout.HelpBox(
                        $"Görsel model yok. Kendi modelini bu objenin altına sürükle ve adını " +
                        $"\"{RecycleBin.VisualChildName}\" yap, sonra aşağıdaki düğmeye bas.",
                        MessageType.Warning);
                }
            }

            EditorGUILayout.Space(4f);

            if (!GUILayout.Button("Modeli yeniden ölçülendir", GUILayout.Height(26f)))
                return;

            foreach (Object selected in targets)
            {
                var target = (RecycleBin)selected;
                Undo.RegisterFullObjectHierarchyUndo(target.gameObject, "Kutuyu ölçülendir");
                target.FitToVisual();
                EditorUtility.SetDirty(target);
            }
        }
    }
}
