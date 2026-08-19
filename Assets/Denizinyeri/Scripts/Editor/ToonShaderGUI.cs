using UnityEditor;
using UnityEngine;

namespace Denizinyeri.Tools
{
    /// <summary>
    /// RecycleGame/Toon materyal inspector'i.
    /// Varsayilan ozellik listesine ek olarak outline pass'ini materyal
    /// bazinda acip kapatmayi saglar. Outline ayri bir pass oldugu icin
    /// (LightMode = SRPDefaultUnlit) kapatmak dogrudan bir draw call kazandirir.
    /// </summary>
    public sealed class ToonShaderGUI : ShaderGUI
    {
        const string OutlinePassTag = "SRPDefaultUnlit";

        static readonly GUIContent OutlineToggleLabel = new GUIContent(
            "Draw Outline Pass",
            "Kapatirsan bu materyal icin ters kabuk pass'i hic cizilmez. " +
            "Uzakta kalan / cok yogun mesh'lerde kapatmak Quest'te draw call kazandirir.");

        public override void OnGUI(MaterialEditor materialEditor, MaterialProperty[] properties)
        {
            base.OnGUI(materialEditor, properties);

            var target = materialEditor.target as Material;
            if (target == null)
                return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Outline Pass", EditorStyles.boldLabel);

            bool isEnabled = target.GetShaderPassEnabled(OutlinePassTag);

            EditorGUI.BeginChangeCheck();
            bool wanted = EditorGUILayout.Toggle(OutlineToggleLabel, isEnabled);
            if (EditorGUI.EndChangeCheck())
            {
                foreach (Object obj in materialEditor.targets)
                {
                    var material = obj as Material;
                    if (material == null)
                        continue;

                    Undo.RecordObject(material, "Toggle Outline Pass");
                    material.SetShaderPassEnabled(OutlinePassTag, wanted);
                    EditorUtility.SetDirty(material);
                }
            }

            EditorGUILayout.HelpBox(
                "Outline ekran uzayi post-process ile degil, ters kabuk ile ciziliyor. " +
                "Quest'te depth/normals prepass ve MSAA resolve maliyeti olusmuyor. " +
                "Sert kenarli modellerde kabuk kosede yirtiliyorsa once Outline Width'i " +
                "dusur; yetmezse mesh'e yumusatilmis normal bake edilmesi gerekir.",
                MessageType.None);
        }
    }
}
