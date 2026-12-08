#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static LocalizationUtility;

/// <summary>
/// アバターを指定すると、Expressions Menu（ラジアルメニュー、サブメニュー含む）と、
/// 使用している全Animator Controller（VRCAvatarDescriptorの各Playable Layer、配下のAnimator）の
/// レイヤー・パラメータをまとめて一覧表示するエディタ拡張。
/// 全メニューコントロール・全レイヤー・全パラメータにチェックボックスがあり、選択したものを一括削除できる。
/// メニューコントロールのチェックをONにすると、そのコントロールが参照するパラメータのチェックも
/// 自動でONになるため、メニューとパラメータを合わせて削除しやすい（パラメータ側は手動で解除可能）。
/// 「未使用」の表示はあくまで目安で、チェックの有効/無効には影響しない。
/// VRCSDKへの直接参照は持たせず、SerializedObject経由でVRCAvatarDescriptor等のフィールドを読む。
/// </summary>
public class AvatarMenuOrganizer : EditorWindow
{
    private class ControlEntry
    {
        public int index;
        public string label;
        public string parameterName;
        public readonly List<string> subParameterNames = new List<string>();
        public bool isUnused;
        public string key;
    }

    private class MenuNode
    {
        public Object menuAsset;
        public string displayPath;
        public readonly List<ControlEntry> controls = new List<ControlEntry>();
    }

    private class ControllerInfo
    {
        public AnimatorController controller;
        public readonly HashSet<string> unusedParameterNames = new HashSet<string>();
        public readonly Dictionary<string, bool> parameterSelected = new Dictionary<string, bool>();
        public readonly HashSet<string> unusedLayerNames = new HashSet<string>();
        public readonly Dictionary<string, bool> layerSelected = new Dictionary<string, bool>();
    }

    private Transform avatarRoot;

    private readonly List<MenuNode> menuNodes = new List<MenuNode>();
    private readonly Dictionary<string, bool> controlSelected = new Dictionary<string, bool>();
    private readonly List<ControllerInfo> scannedControllers = new List<ControllerInfo>();

    private Vector2 scroll;
    private bool hasScanned;

    private static string UnusedSuffix => Tr(" - 未使用", " - Unused");

    internal static void ShowWindow()
    {
        AvatarMenuOrganizer window = GetWindow<AvatarMenuOrganizer>("Avatar Menu Organizer");
        window.minSize = new Vector2(440, 560);
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            Tr("アバターを指定すると、Expressions Menu（ラジアルメニュー）と全Animator Controllerの\n" +
               "レイヤー・パラメータをまとめて表示します。全項目にチェックボックスがあり、\n" +
               "メニューコントロールをチェックすると対応するパラメータも自動でチェックされます\n" +
               "（パラメータ側は手動で解除できます）。「未使用」はあくまで目安表示です。",
               "Set an avatar to list its Expressions Menu (radial menu) together with the layers and\n" +
               "parameters of all its Animator Controllers. Every item has a checkbox. Checking a menu\n" +
               "control also checks the parameters it uses (you can uncheck them manually).\n" +
               "\"Unused\" is only a rough hint."),
            MessageType.Warning);

        EditorGUI.BeginChangeCheck();
        EditorGUILayout.LabelField(Tr("アバタールート", "Avatar Root"));
        avatarRoot = (Transform)EditorGUILayout.ObjectField(avatarRoot, typeof(Transform), true);
        if (EditorGUI.EndChangeCheck())
        {
            ClearResults();
        }

        EditorGUI.BeginDisabledGroup(avatarRoot == null);
        if (GUILayout.Button(Tr("スキャン", "Scan")))
        {
            Scan();
        }
        EditorGUI.EndDisabledGroup();

        if (!hasScanned) return;

        EditorGUILayout.Space();

        scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));

        DrawMenus();
        EditorGUILayout.Space();
        DrawControllers();

        EditorGUILayout.EndScrollView();

        if (GUILayout.Button(Tr("選択したメニュー・レイヤー・パラメータを削除", "Delete Selected Menus, Layers, and Parameters")))
        {
            DeleteSelected();
        }
    }

    private void DrawMenus()
    {
        EditorGUILayout.LabelField("Expressions Menu", EditorStyles.boldLabel);

        if (menuNodes.Count == 0)
        {
            EditorGUILayout.HelpBox(Tr("Expressions Menuが見つかりませんでした。", "No Expressions Menu was found."), MessageType.Info);
            return;
        }

        foreach (MenuNode node in menuNodes)
        {
            EditorGUILayout.LabelField(Tr(
                $"{node.displayPath}（{node.controls.Count}件）",
                $"{node.displayPath} ({node.controls.Count} controls)"));

            foreach (ControlEntry entry in node.controls)
            {
                string suffix = entry.isUnused ? UnusedSuffix : "";
                bool current = controlSelected.TryGetValue(entry.key, out bool v) && v;

                EditorGUI.BeginChangeCheck();
                bool newValue = EditorGUILayout.ToggleLeft($"　{entry.label}{suffix}", current);
                if (EditorGUI.EndChangeCheck())
                {
                    controlSelected[entry.key] = newValue;
                    if (newValue)
                    {
                        SetParameterSelectedAcrossControllers(entry.parameterName, true);
                        foreach (string sub in entry.subParameterNames)
                        {
                            SetParameterSelectedAcrossControllers(sub, true);
                        }
                    }
                }
            }
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(Tr("メニュー全選択", "Select All"), GUILayout.Width(100))) SetAllSelected(controlSelected, true);
        if (GUILayout.Button(Tr("メニュー全解除", "Deselect All"), GUILayout.Width(100))) SetAllSelected(controlSelected, false);
        EditorGUILayout.EndHorizontal();
    }

    private void DrawControllers()
    {
        EditorGUILayout.LabelField("Animator Controller", EditorStyles.boldLabel);

        if (scannedControllers.Count == 0)
        {
            EditorGUILayout.HelpBox(Tr("Animator Controllerが見つかりませんでした。", "No Animator Controllers were found."), MessageType.Info);
            return;
        }

        foreach (ControllerInfo info in scannedControllers)
        {
            DrawController(info);
            EditorGUILayout.Space();
        }
    }

    private void DrawController(ControllerInfo info)
    {
        AnimatorController controller = info.controller;

        EditorGUILayout.LabelField(controller.name, EditorStyles.boldLabel);

        EditorGUILayout.LabelField(Tr(
            $"レイヤー（{controller.layers.Length}件 / 未使用{info.unusedLayerNames.Count}件）",
            $"Layers ({controller.layers.Length} total / {info.unusedLayerNames.Count} unused)"));
        foreach (AnimatorControllerLayer layer in controller.layers)
        {
            int stateCount = layer.stateMachine != null ? layer.stateMachine.states.Length : 0;
            string suffix = info.unusedLayerNames.Contains(layer.name) ? UnusedSuffix : "";
            string details = Tr(
                $"（State数: {stateCount}, Weight: {layer.defaultWeight}）",
                $" (States: {stateCount}, Weight: {layer.defaultWeight})");
            string label = $"　{layer.name}{details}{suffix}";

            bool current = info.layerSelected.TryGetValue(layer.name, out bool v) && v;
            info.layerSelected[layer.name] = EditorGUILayout.ToggleLeft(label, current);
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(Tr("レイヤー全選択", "Select All"), GUILayout.Width(100))) SetAllSelected(info.layerSelected, true);
        if (GUILayout.Button(Tr("レイヤー全解除", "Deselect All"), GUILayout.Width(100))) SetAllSelected(info.layerSelected, false);
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField(Tr(
            $"パラメータ（全{controller.parameters.Length}件 / 未使用{info.unusedParameterNames.Count}件）",
            $"Parameters ({controller.parameters.Length} total / {info.unusedParameterNames.Count} unused)"));

        foreach (AnimatorControllerParameter p in controller.parameters)
        {
            string suffix = info.unusedParameterNames.Contains(p.name) ? UnusedSuffix : "";
            string label = $"　{p.name} ({p.type}){suffix}";

            bool current = info.parameterSelected.TryGetValue(p.name, out bool v) && v;
            info.parameterSelected[p.name] = EditorGUILayout.ToggleLeft(label, current);
        }

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(Tr("パラメータ全選択", "Select All"), GUILayout.Width(100))) SetAllSelected(info.parameterSelected, true);
        if (GUILayout.Button(Tr("パラメータ全解除", "Deselect All"), GUILayout.Width(100))) SetAllSelected(info.parameterSelected, false);
        EditorGUILayout.EndHorizontal();
    }

    private void ClearResults()
    {
        menuNodes.Clear();
        controlSelected.Clear();
        scannedControllers.Clear();
        hasScanned = false;
    }

    private void Scan()
    {
        menuNodes.Clear();
        controlSelected.Clear();
        scannedControllers.Clear();

        GameObject avatar = avatarRoot.gameObject;

        HashSet<AnimatorController> controllers = AvatarUtility.CollectAnimatorControllers(avatar);

        HashSet<string> declaredParameterNames = new HashSet<string>();
        AvatarUtility.CollectExpressionParameterNames(avatar, declaredParameterNames);
        foreach (AnimatorController controller in controllers)
        {
            foreach (AnimatorControllerParameter p in controller.parameters) declaredParameterNames.Add(p.name);
        }

        HashSet<string> usedByExpressionsMenu = new HashSet<string>();

        Object rootMenu = AvatarUtility.FindExpressionsMenu(avatar);
        if (rootMenu != null)
        {
            CollectMenuTree(rootMenu, "Root", declaredParameterNames, usedByExpressionsMenu, new HashSet<Object>());
        }

        foreach (AnimatorController controller in controllers)
        {
            ControllerInfo info = new ControllerInfo { controller = controller };

            HashSet<string> used = new HashSet<string>(usedByExpressionsMenu);
            foreach (AnimatorControllerLayer layer in controller.layers)
            {
                if (layer.stateMachine != null) AnimatorControllerUtility.CollectUsedParameters(layer.stateMachine, used);
            }

            foreach (AnimatorControllerLayer layer in controller.layers)
            {
                bool isEmpty = layer.stateMachine == null || layer.stateMachine.states.Length == 0;
                if (isEmpty) info.unusedLayerNames.Add(layer.name);
                info.layerSelected[layer.name] = false;
            }

            foreach (AnimatorControllerParameter p in controller.parameters)
            {
                if (!used.Contains(p.name)) info.unusedParameterNames.Add(p.name);
                info.parameterSelected[p.name] = false;
            }

            scannedControllers.Add(info);
        }

        hasScanned = true;
        Debug.Log("[AvatarMenuOrganizer] " + Tr(
            $"スキャン完了: メニュー{menuNodes.Count}件 / Animator Controller{scannedControllers.Count}件",
            $"Scan complete: {menuNodes.Count} menus / {scannedControllers.Count} Animator Controllers"));
    }

    private void CollectMenuTree(Object menu, string path, HashSet<string> declaredParams,
        HashSet<string> usedByExpressionsMenu, HashSet<Object> visited)
    {
        if (menu == null || !visited.Add(menu)) return; // サブメニューの循環参照対策

        MenuNode node = new MenuNode { menuAsset = menu, displayPath = path };
        menuNodes.Add(node);

        SerializedObject so = new SerializedObject(menu);
        SerializedProperty controlsProp = so.FindProperty("controls");
        if (controlsProp == null || !controlsProp.isArray) return;

        for (int i = 0; i < controlsProp.arraySize; i++)
        {
            SerializedProperty control = controlsProp.GetArrayElementAtIndex(i);

            string name = control.FindPropertyRelative("name")?.stringValue ?? "";
            SerializedProperty typeProp = control.FindPropertyRelative("type");
            string typeName = "?";
            if (typeProp != null && typeProp.enumValueIndex >= 0 && typeProp.enumValueIndex < typeProp.enumDisplayNames.Length)
            {
                typeName = typeProp.enumDisplayNames[typeProp.enumValueIndex];
            }

            SerializedProperty paramProp = control.FindPropertyRelative("parameter");
            string paramName = paramProp?.FindPropertyRelative("name")?.stringValue ?? "";
            if (!string.IsNullOrEmpty(paramName)) usedByExpressionsMenu.Add(paramName);

            List<string> subParameterNames = new List<string>();
            SerializedProperty subParamsProp = control.FindPropertyRelative("subParameters");
            if (subParamsProp != null && subParamsProp.isArray)
            {
                for (int j = 0; j < subParamsProp.arraySize; j++)
                {
                    SerializedProperty subNameProp = subParamsProp.GetArrayElementAtIndex(j).FindPropertyRelative("name");
                    string subName = subNameProp?.stringValue;
                    if (!string.IsNullOrEmpty(subName))
                    {
                        subParameterNames.Add(subName);
                        usedByExpressionsMenu.Add(subName);
                    }
                }
            }

            SerializedProperty subMenuProp = control.FindPropertyRelative("subMenu");
            Object subMenu = subMenuProp?.objectReferenceValue;

            bool subMenuIsEmpty = false;
            if (typeName == "SubMenu")
            {
                if (subMenu == null)
                {
                    subMenuIsEmpty = true;
                }
                else
                {
                    CollectMenuTree(subMenu, $"{path}/{name}", declaredParams, usedByExpressionsMenu, visited);
                    MenuNode childNode = menuNodes.Find(n => n.menuAsset == subMenu);
                    subMenuIsEmpty = childNode != null && childNode.controls.Count == 0;
                }
            }

            bool isUnusedParam = !string.IsNullOrEmpty(paramName) && !declaredParams.Contains(paramName);
            bool isUnused = isUnusedParam || subMenuIsEmpty;

            string label = string.IsNullOrEmpty(paramName)
                ? $"{name} [{typeName}]"
                : $"{name} [{typeName}] (param: {paramName})";

            string key = $"{menu.GetInstanceID()}_{i}";
            ControlEntry entry = new ControlEntry
            {
                index = i,
                label = label,
                parameterName = paramName,
                isUnused = isUnused,
                key = key
            };
            entry.subParameterNames.AddRange(subParameterNames);
            node.controls.Add(entry);
            controlSelected[key] = false;
        }
    }

    private void SetParameterSelectedAcrossControllers(string paramName, bool value)
    {
        if (string.IsNullOrEmpty(paramName)) return;

        foreach (ControllerInfo info in scannedControllers)
        {
            if (info.parameterSelected.ContainsKey(paramName)) info.parameterSelected[paramName] = value;
        }
    }

    private static void SetAllSelected(Dictionary<string, bool> selection, bool value)
    {
        foreach (string key in new List<string>(selection.Keys))
        {
            selection[key] = value;
        }
    }

    private void DeleteSelected()
    {
        int deletedControlCount = 0;
        int deletedLayerCount = 0;
        int deletedParameterCount = 0;

        Undo.SetCurrentGroupName("Delete Selected Menu/Layers/Parameters");
        int undoGroup = Undo.GetCurrentGroup();

        foreach (MenuNode node in menuNodes)
        {
            List<int> indicesToDelete = new List<int>();
            foreach (ControlEntry entry in node.controls)
            {
                if (controlSelected.TryGetValue(entry.key, out bool v) && v) indicesToDelete.Add(entry.index);
            }

            if (indicesToDelete.Count == 0) continue;

            indicesToDelete.Sort();
            indicesToDelete.Reverse(); // 降順に削除してインデックスのズレを防ぐ

            Undo.RecordObject(node.menuAsset, "Delete Menu Controls");

            SerializedObject so = new SerializedObject(node.menuAsset);
            SerializedProperty controlsProp = so.FindProperty("controls");

            foreach (int index in indicesToDelete)
            {
                controlsProp.DeleteArrayElementAtIndex(index);
                deletedControlCount++;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(node.menuAsset);
        }

        foreach (ControllerInfo info in scannedControllers)
        {
            AnimatorController controller = info.controller;

            List<string> layerNamesToDelete = new List<string>();
            foreach (KeyValuePair<string, bool> kv in info.layerSelected)
            {
                if (kv.Value) layerNamesToDelete.Add(kv.Key);
            }

            List<AnimatorControllerParameter> parametersToDelete = new List<AnimatorControllerParameter>();
            foreach (AnimatorControllerParameter p in controller.parameters)
            {
                if (info.parameterSelected.TryGetValue(p.name, out bool v) && v)
                {
                    parametersToDelete.Add(p);
                }
            }

            if (layerNamesToDelete.Count == 0 && parametersToDelete.Count == 0) continue;

            Undo.RecordObject(controller, "Delete Selected Layers/Parameters");

            foreach (string layerName in layerNamesToDelete)
            {
                int index = System.Array.FindIndex(controller.layers, l => l.name == layerName);
                if (index < 0) continue;

                controller.RemoveLayer(index);
                deletedLayerCount++;
            }

            foreach (AnimatorControllerParameter p in parametersToDelete)
            {
                controller.RemoveParameter(p);
                deletedParameterCount++;
            }

            EditorUtility.SetDirty(controller);
        }

        Undo.CollapseUndoOperations(undoGroup);

        Debug.Log("[AvatarMenuOrganizer] " + Tr(
            $"完了: メニュー{deletedControlCount}件 / " +
            $"レイヤー{deletedLayerCount}件 / パラメータ{deletedParameterCount}件を削除しました",
            $"Done: deleted {deletedControlCount} menu controls / " +
            $"{deletedLayerCount} layers / {deletedParameterCount} parameters"));

        Scan();
    }
}
#endif