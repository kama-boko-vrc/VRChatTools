#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static LocalizationUtility;

/// <summary>
/// 指定したTransformとその配下すべてから、Transform以外の全コンポーネントを再帰的に削除するエディタ拡張。
/// </summary>
public class ArmatureComponentCleaner : EditorWindow
{
    private Transform root;
    private int removedCount;

    internal static void ShowWindow()
    {
        GetWindow<ArmatureComponentCleaner>("Armature Component Cleaner");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            Tr("指定したTransformとその配下すべてから、Transform以外の全コンポーネントを再帰的に削除します。\n" +
               "元に戻す場合はCtrl+Zで取り消せます。",
               "Recursively removes every component except Transform from the specified Transform and all of its descendants.\n" +
               "You can undo this with Ctrl+Z."),
            MessageType.Warning);

        EditorGUILayout.LabelField(Tr("対象", "Target"));
        root = (Transform)EditorGUILayout.ObjectField(root, typeof(Transform), true);

        EditorGUI.BeginDisabledGroup(root == null);
        if (GUILayout.Button(Tr("Transform以外を削除", "Remove All Except Transform")))
        {
            Execute();
        }
        EditorGUI.EndDisabledGroup();
    }

    private void Execute()
    {
        removedCount = 0;

        Undo.SetCurrentGroupName("Remove Non-Transform Components");
        int undoGroup = Undo.GetCurrentGroup();

        RemoveRecursive(root);

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log("[ArmatureComponentCleaner] " + Tr(
            $"完了: {removedCount}件のコンポーネントを削除しました",
            $"Done: removed {removedCount} components"));
    }

    private void RemoveRecursive(Transform t)
    {
        foreach (Component c in t.GetComponents<Component>())
        {
            if (c is Transform) continue;
            Undo.DestroyObjectImmediate(c);
            removedCount++;
        }

        foreach (Transform child in t)
        {
            RemoveRecursive(child);
        }
    }
}
#endif