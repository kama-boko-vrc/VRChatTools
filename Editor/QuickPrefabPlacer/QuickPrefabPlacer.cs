#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using static LocalizationUtility;

/// <summary>
/// 複数のプレハブを登録しておき、ヒエラルキーの右クリックメニュー（GameObjectメニュー）の
/// 「prefabを配置」サブメニューから選んでワンクリック配置できるエディタ拡張。
/// サブメニュー項目は登録内容に応じてMenu.AddMenuItemで動的に生成される。
/// 登録内容はEditorPrefsに保存され、プロジェクト内で永続化される（マシン/ユーザーごと）。
/// </summary>
public class QuickPrefabPlacer : EditorWindow
{
    private const string PrefsKey = "VRChatTools.QuickPrefabPlacer.PrefabGuids";
    private static string MenuRoot => Tr("GameObject/prefabを配置/", "GameObject/Place Prefab/");

    [Serializable]
    private class GuidListWrapper
    {
        public List<string> guids = new List<string>();
    }

    // The submenu registered in this domain, without the trailing slash (null when nothing is registered).
    private static string registeredMenuRoot;

    private readonly List<GameObject> prefabs = new List<GameObject>();

    internal static void ShowWindow()
    {
        GetWindow<QuickPrefabPlacer>("Quick Prefab Placer");
    }

    private void OnEnable()
    {
        prefabs.Clear();
        prefabs.AddRange(LoadPrefabs());
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            Tr("ここで登録したプレハブは、ヒエラルキーを右クリックした際に表示される\n" +
               "「GameObject > prefabを配置」のサブメニューから選んで配置できます\n" +
               "（選択中のオブジェクトの子として配置。未選択時はシーン直下）。",
               "Prefabs registered here can be placed from the \"GameObject > Place Prefab\"\n" +
               "submenu that appears when you right-click in the Hierarchy\n" +
               "(as a child of the selected object, or at the scene root if nothing is selected)."),
            MessageType.Info);

        EditorGUI.BeginChangeCheck();

        for (int i = 0; i < prefabs.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            prefabs[i] = (GameObject)EditorGUILayout.ObjectField(prefabs[i], typeof(GameObject), false);
            if (GUILayout.Button("-", GUILayout.Width(20)))
            {
                prefabs.RemoveAt(i);
                EditorGUILayout.EndHorizontal();
                break;
            }
            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button(Tr("+ プレハブを追加", "+ Add Prefab")))
        {
            prefabs.Add(null);
        }

        if (EditorGUI.EndChangeCheck())
        {
            SavePrefabs(prefabs);
            RebuildMenu();
        }
    }

    private static List<GameObject> LoadPrefabs()
    {
        List<GameObject> result = new List<GameObject>();

        string json = EditorPrefs.GetString(PrefsKey, "");
        if (string.IsNullOrEmpty(json)) return result;

        GuidListWrapper wrapper = JsonUtility.FromJson<GuidListWrapper>(json);
        if (wrapper?.guids == null) return result;

        foreach (string guid in wrapper.guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject prefab = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
            result.Add(prefab);
        }

        return result;
    }

    private static void SavePrefabs(List<GameObject> value)
    {
        GuidListWrapper wrapper = new GuidListWrapper();
        foreach (GameObject prefab in value)
        {
            if (prefab == null) continue;

            string path = AssetDatabase.GetAssetPath(prefab);
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (!string.IsNullOrEmpty(guid)) wrapper.guids.Add(guid);
        }

        EditorPrefs.SetString(PrefsKey, JsonUtility.ToJson(wrapper));
    }

    // 登録中のプレハブ一覧に合わせて、「GameObject/prefabを配置/」（英語表示時は「GameObject/Place Prefab/」）配下の
    // サブメニュー項目を作り直す（起動時・登録内容の変更時・表示言語の切り替え時に呼ばれる）。
    // Menu.AddMenuItem/RemoveMenuItemはUnity内部APIでpublicではないため、リフレクション経由で呼び出す。
    internal static void RebuildMenu()
    {
        // Remove the whole submenu instead of each item: removing only the items may leave the submenu
        // itself behind, empty (e.g. the previous language's one after a language switch).
        // Unity rebuilds its own dynamic menus (e.g. Window/Layouts) the same way.
        if (registeredMenuRoot != null)
        {
            InvokeRemoveMenuItem(registeredMenuRoot);
            registeredMenuRoot = null;
        }

        List<GameObject> registered = LoadPrefabs();
        registered.RemoveAll(p => p == null);
        if (registered.Count == 0) return;

        string menuRoot = MenuRoot;
        int priority = 0;
        foreach (GameObject prefab in registered)
        {
            string menuPath = menuRoot + prefab.name;

            InvokeAddMenuItem(menuPath, priority++, () => PlaceFromSelection(prefab), () => prefab != null);
        }
        registeredMenuRoot = menuRoot.TrimEnd('/');
    }

    private static readonly MethodInfo AddMenuItemMethod =
        typeof(Menu).GetMethod("AddMenuItem", BindingFlags.Static | BindingFlags.NonPublic);

    private static readonly MethodInfo RemoveMenuItemMethod =
        typeof(Menu).GetMethod("RemoveMenuItem", BindingFlags.Static | BindingFlags.NonPublic);

    private static void InvokeAddMenuItem(string name, int priority, Action execute, Func<bool> validate)
    {
        AddMenuItemMethod?.Invoke(null, new object[] { name, "", false, priority, execute, validate });
    }

    private static void InvokeRemoveMenuItem(string name)
    {
        RemoveMenuItemMethod?.Invoke(null, new object[] { name });
    }

    private static void PlaceFromSelection(GameObject prefabAsset)
    {
        GameObject parent = Selection.activeGameObject;

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset);
        instance.name = TransformUtility.GetUniqueSiblingName(parent != null ? parent.transform : null, prefabAsset.name);

        if (parent != null)
        {
            Undo.SetTransformParent(instance.transform, parent.transform, "Place Quick Prefab");
        }

        Undo.RegisterCreatedObjectUndo(instance, "Place Quick Prefab");
        Selection.activeGameObject = instance;
    }
}

// [InitializeOnLoad]の静的コンストラクタからEditorPrefs等のUnity APIを呼ぶと、
// QuickPrefabPlacer（ScriptableObjectを継承するEditorWindow）自身の静的コンストラクタ内では
// 「ScriptableObjectのコンストラクタから呼べない」エラーになるため、
// ScriptableObjectを継承しない別クラスに初期化処理を分離する。
[InitializeOnLoad]
internal static class QuickPrefabPlacerMenuInitializer
{
    static QuickPrefabPlacerMenuInitializer()
    {
        // 起動直後・ドメインリロード直後はUnity側のメニュー構築がまだ済んでおらず、
        // ここでAddMenuItemを呼んでも登録が定着しないことがあるため、
        // delayCallで1フレーム遅らせてから登録する。
        EditorApplication.delayCall += QuickPrefabPlacer.RebuildMenu;

        LocalizationUtility.LanguageChanged += QuickPrefabPlacer.RebuildMenu;
    }
}
#endif