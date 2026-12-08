#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static LocalizationUtility;

/// <summary>
/// 1つのマテリアル(コピー元)から、選択したシェーダープロパティのみを
/// 複数のマテリアル(コピー先)へ一括コピーするエディタ拡張。
/// lilToonに限らず、コピー元・コピー先が同じシェーダーであれば利用可能。
/// </summary>
public class LilToonPropertyCopier : EditorWindow
{
    private Material sourceMaterial;
    private readonly List<Material> targetMaterials = new List<Material>();
    private readonly Dictionary<string, bool> selectedProperties = new Dictionary<string, bool>();
    private Vector2 scroll;

    private Transform avatarRoot;
    private readonly List<Material> avatarMaterials = new List<Material>();

    internal static void ShowWindow()
    {
        LilToonPropertyCopier window = GetWindow<LilToonPropertyCopier>("LilToon Property Copier");
        window.minSize = new Vector2(400, 500);
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            Tr("アバターを指定すると、使用中のマテリアル一覧が表示されます。\n" +
               "「元」（コピー元、1つだけ）「先」（コピー先、複数可）にチェックしてください。\n" +
               "コピー元・コピー先は同じシェーダーである必要があります。",
               "Set an avatar to list the materials it uses.\n" +
               "Check \"From\" for the source (only one) and \"To\" for the targets (one or more).\n" +
               "The source and targets must use the same shader."),
            MessageType.Info);

        EditorGUI.BeginChangeCheck();
        EditorGUILayout.LabelField(Tr("アバター", "Avatar"));
        avatarRoot = (Transform)EditorGUILayout.ObjectField(avatarRoot, typeof(Transform), true);
        if (EditorGUI.EndChangeCheck())
        {
            ScanAvatarMaterials();
        }

        if (avatarRoot != null)
        {
            EditorGUILayout.Space();

            if (avatarMaterials.Count == 0)
            {
                EditorGUILayout.HelpBox(Tr("使用しているマテリアルが見つかりませんでした。", "No materials in use were found."), MessageType.Info);
            }
            else
            {
                foreach (Material mat in avatarMaterials)
                {
                    EditorGUILayout.BeginHorizontal();

                    bool isSource = mat == sourceMaterial;
                    bool newIsSource = EditorGUILayout.ToggleLeft(Tr("元", "From"), isSource, GUILayout.Width(50));
                    if (newIsSource != isSource)
                    {
                        sourceMaterial = newIsSource ? mat : null;
                        RefreshProperties();
                    }

                    bool isTarget = targetMaterials.Contains(mat);
                    bool newIsTarget = EditorGUILayout.ToggleLeft(Tr("先", "To"), isTarget, GUILayout.Width(50));
                    if (newIsTarget && !isTarget) targetMaterials.Add(mat);
                    else if (!newIsTarget && isTarget) targetMaterials.Remove(mat);

                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.ObjectField(mat, typeof(Material), false);
                    EditorGUI.EndDisabledGroup();

                    EditorGUILayout.EndHorizontal();
                }
            }
        }

        if (sourceMaterial == null) return;

        Shader shader = sourceMaterial.shader;
        int propertyCount = shader.GetPropertyCount();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField(
            Tr($"コピーするプロパティ（全{propertyCount}件）", $"Properties to Copy ({propertyCount} total)"),
            EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(Tr("全選択", "Select All"))) SetAllSelected(true);
        if (GUILayout.Button(Tr("全解除", "Deselect All"))) SetAllSelected(false);
        EditorGUILayout.EndHorizontal();

        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
        for (int i = 0; i < propertyCount; i++)
        {
            string propName = shader.GetPropertyName(i);
            string description;
            try
            {
                description = shader.GetPropertyDescription(i);
            }
            catch
            {
                description = propName;
            }

            bool current = selectedProperties.TryGetValue(propName, out bool v) && v;
            selectedProperties[propName] = EditorGUILayout.ToggleLeft($"{description} ({propName})", current);
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space();
        if (GUILayout.Button(Tr("コピー実行", "Copy")))
        {
            Execute();
        }
    }

    private void RefreshProperties()
    {
        selectedProperties.Clear();
    }

    private void ScanAvatarMaterials()
    {
        avatarMaterials.Clear();
        if (avatarRoot == null) return;

        HashSet<Material> seen = new HashSet<Material>();
        foreach (Renderer renderer in avatarRoot.GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material mat in renderer.sharedMaterials)
            {
                if (mat != null && seen.Add(mat)) avatarMaterials.Add(mat);
            }
        }
    }

    private void SetAllSelected(bool value)
    {
        Shader shader = sourceMaterial.shader;
        int propertyCount = shader.GetPropertyCount();
        for (int i = 0; i < propertyCount; i++)
        {
            selectedProperties[shader.GetPropertyName(i)] = value;
        }
    }

    private void Execute()
    {
        Shader shader = sourceMaterial.shader;
        int propertyCount = shader.GetPropertyCount();
        int copiedProperties = 0;

        Undo.SetCurrentGroupName("Copy LilToon Properties");
        int undoGroup = Undo.GetCurrentGroup();

        foreach (Material target in targetMaterials)
        {
            if (target == null) continue;

            Undo.RecordObject(target, "Copy LilToon Properties");

            for (int i = 0; i < propertyCount; i++)
            {
                string propName = shader.GetPropertyName(i);
                if (!selectedProperties.TryGetValue(propName, out bool selected) || !selected) continue;
                if (!target.HasProperty(propName)) continue;

                CopyProperty(shader.GetPropertyType(i), propName, target);
                copiedProperties++;
            }

            EditorUtility.SetDirty(target);
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log("[LilToonPropertyCopier] " + Tr(
            $"完了: {targetMaterials.Count}件のマテリアルへ、計{copiedProperties}件のプロパティをコピーしました",
            $"Done: copied {copiedProperties} properties in total to {targetMaterials.Count} materials"));
    }

    private void CopyProperty(ShaderPropertyType type, string propName, Material target)
    {
        switch (type)
        {
            case ShaderPropertyType.Color:
                target.SetColor(propName, sourceMaterial.GetColor(propName));
                break;
            case ShaderPropertyType.Vector:
                target.SetVector(propName, sourceMaterial.GetVector(propName));
                break;
            case ShaderPropertyType.Float:
            case ShaderPropertyType.Range:
                target.SetFloat(propName, sourceMaterial.GetFloat(propName));
                break;
            case ShaderPropertyType.Texture:
                target.SetTexture(propName, sourceMaterial.GetTexture(propName));
                target.SetTextureOffset(propName, sourceMaterial.GetTextureOffset(propName));
                target.SetTextureScale(propName, sourceMaterial.GetTextureScale(propName));
                break;
            case ShaderPropertyType.Int:
                target.SetInt(propName, sourceMaterial.GetInt(propName));
                break;
        }
    }
}
#endif