#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static LocalizationUtility;

/// <summary>
/// 指定したTransform配下を再帰的に全てlocalScale(1,1,1)にリセットするエディタ拡張。
/// </summary>
public class ScaleResetter : EditorWindow
{
    private Transform root;
    private int resetCount;

    internal static void ShowWindow()
    {
        GetWindow<ScaleResetter>("Scale Resetter");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            Tr("指定したTransformとその配下すべてのlocalScaleを(1, 1, 1)にリセットします。",
               "Resets the localScale of the specified Transform and all of its descendants to (1, 1, 1)."),
            MessageType.Info);

        EditorGUILayout.LabelField(Tr("対象", "Target"));
        root = (Transform)EditorGUILayout.ObjectField(root, typeof(Transform), true);

        EditorGUI.BeginDisabledGroup(root == null);
        if (GUILayout.Button(Tr("スケールを1.0にリセット", "Reset Scale to 1.0")))
        {
            Execute();
        }
        EditorGUI.EndDisabledGroup();
    }

    private void Execute()
    {
        resetCount = 0;

        Undo.SetCurrentGroupName("Reset Scale To One");
        int undoGroup = Undo.GetCurrentGroup();

        ResetRecursive(root);

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log("[ScaleResetter] " + Tr(
            $"完了: {resetCount}件のTransformをスケール1.0にリセットしました",
            $"Done: reset the scale of {resetCount} Transforms to 1.0"));
    }

    private void ResetRecursive(Transform t)
    {
        Undo.RecordObject(t, "Reset Scale");
        t.localScale = Vector3.one;
        resetCount++;

        foreach (Transform child in t)
        {
            ResetRecursive(child);
        }
    }
}
#endif