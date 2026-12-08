#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using static LocalizationUtility;

/// <summary>
/// VRChatToolsの全ツールを一覧表示し、選択すると簡単な説明が表示されるハブウィンドウ。
/// メニューの `Tools/VRChatTools` をクリックするとこのハブウィンドウが開く。
/// 「ツールを開く」を押すと、対応するツールのShowWindow()を直接呼び出してそのツール本体の
/// ウィンドウを開く（各ツールは個別のMenuItemを持たない）。
/// </summary>
public class VRChatToolsHub : EditorWindow
{
    private class ToolInfo
    {
        public readonly string name;
        public readonly Action open;
        public readonly string descriptionJapanese;
        public readonly string descriptionEnglish;

        public ToolInfo(string name, Action open, string descriptionJapanese, string descriptionEnglish)
        {
            this.name = name;
            this.open = open;
            this.descriptionJapanese = descriptionJapanese;
            this.descriptionEnglish = descriptionEnglish;
        }
    }

    private static readonly ToolInfo[] Tools =
    {
        new ToolInfo(
            "Armature Scale Copier",
            ArmatureScaleCopier.ShowWindow,
            "同一構造のArmature間で、各ボーンのlocalScaleとMA Scale Adjusterをコピーします。\n" +
            "A: コピー元（アバター本体）、B: コピー先（衣装・髪など）。",
            "Copies each bone's localScale and MA Scale Adjuster between Armatures with the same structure.\n" +
            "A: source (avatar body), B: target (outfit, hair, etc.)."),
        new ToolInfo(
            "Scale Resetter",
            ScaleResetter.ShowWindow,
            "指定したTransformとその配下すべてのlocalScaleを(1, 1, 1)にリセットします。",
            "Resets the localScale of the specified Transform and all of its descendants to (1, 1, 1)."),
        new ToolInfo(
            "Blend Shape Resetter",
            BlendShapeResetter.ShowWindow,
            "指定したTransformとその配下すべてのSkinnedMeshRendererについて、\n" +
            "全BlendShapeのWeightを0にリセットします。",
            "Resets every BlendShape weight to 0 on all SkinnedMeshRenderers\n" +
            "in the specified Transform and all of its descendants."),
        new ToolInfo(
            "Armature Component Cleaner",
            ArmatureComponentCleaner.ShowWindow,
            "指定したTransformとその配下すべてから、Transform以外の全コンポーネントを再帰的に削除します。",
            "Recursively removes every component except Transform from the specified Transform and all of its descendants."),
        new ToolInfo(
            "LilToon Property Copier",
            LilToonPropertyCopier.ShowWindow,
            "1つのマテリアルから、選択したシェーダープロパティのみを複数のマテリアルへ一括コピーします。\n" +
            "lilToonに限らず、同じシェーダーであれば利用できます。",
            "Copies only the selected shader properties from one material to multiple materials at once.\n" +
            "Works with any shader, not just lilToon, as long as the materials use the same shader."),
        new ToolInfo(
            "Write Defaults Batch Setter",
            WriteDefaultsBatchSetter.ShowWindow,
            "アバターが使う全Animator ControllerのWrite Defaultsを集計し、一括でON/OFFに変更します。",
            "Counts the Write Defaults settings in every Animator Controller the avatar uses, and turns them all ON or OFF at once."),
        new ToolInfo(
            "Avatar Menu Organizer",
            AvatarMenuOrganizer.ShowWindow,
            "Expressions Menuと全Animator Controllerのレイヤー・パラメータをまとめて一覧表示し、\n" +
            "選択したものを一括削除できます。",
            "Lists the Expressions Menu and the layers and parameters of every Animator Controller in one place,\n" +
            "and deletes the selected items at once."),
        new ToolInfo(
            "Quick Prefab Placer",
            QuickPrefabPlacer.ShowWindow,
            "登録した複数のプレハブを、ヒエラルキーの右クリックメニューから選んでワンクリック配置します。",
            "Places any of your registered prefabs in one click from the Hierarchy right-click menu."),
        new ToolInfo(
            "Texture Compression Batch Setter",
            TextureCompressionBatchSetter.ShowWindow,
            "アバターが使う全テクスチャの圧縮品質を、一括で高品質に変更します。",
            "Changes the compression quality of every texture the avatar uses to High Quality at once."),
    };

    private int selectedIndex;
    private Vector2 listScroll;

    [MenuItem("Tools/VRChatTools")]
    private static void ShowWindow()
    {
        VRChatToolsHub window = GetWindow<VRChatToolsHub>("VRChatTools Hub");
        window.minSize = new Vector2(560, 340);
    }

    private void OnGUI()
    {
        DrawLanguageSelector();

        EditorGUILayout.BeginHorizontal();
        DrawToolList();
        GUILayout.Space(8);
        DrawDescription();
        EditorGUILayout.EndHorizontal();
    }

    private static void DrawLanguageSelector()
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        // Not translated, so that the selector can still be found when the current language can't be read.
        GUILayout.Label("Language", GUILayout.ExpandWidth(false));

        EditorGUI.BeginChangeCheck();
        int selected = EditorGUILayout.Popup(
            (int)LocalizationUtility.CurrentLanguage, LocalizationUtility.LanguageDisplayNames, GUILayout.Width(100));
        if (EditorGUI.EndChangeCheck())
        {
            LocalizationUtility.SetLanguage((LocalizationUtility.Language)selected);
        }

        EditorGUILayout.EndHorizontal();
    }

    private void DrawToolList()
    {
        EditorGUILayout.BeginVertical(GUILayout.Width(220));
        EditorGUILayout.LabelField(Tr("ツール一覧", "Tools"), EditorStyles.boldLabel);

        listScroll = EditorGUILayout.BeginScrollView(listScroll);

        for (int i = 0; i < Tools.Length; i++)
        {
            Color previousColor = GUI.backgroundColor;
            GUI.backgroundColor = i == selectedIndex ? Color.cyan : previousColor;

            if (GUILayout.Button(Tools[i].name, GUILayout.Height(24)))
            {
                selectedIndex = i;
            }

            GUI.backgroundColor = previousColor;

            GUILayout.Space(2);
        }

        EditorGUILayout.EndScrollView();
        EditorGUILayout.EndVertical();
    }

    private void DrawDescription()
    {
        EditorGUILayout.BeginVertical();

        ToolInfo tool = Tools[selectedIndex];
        EditorGUILayout.LabelField(tool.name, EditorStyles.boldLabel);
        EditorGUILayout.Space();
        EditorGUILayout.LabelField(Tr(tool.descriptionJapanese, tool.descriptionEnglish), EditorStyles.wordWrappedLabel);

        GUILayout.FlexibleSpace();

        if (GUILayout.Button(Tr("ツールを開く", "Open Tool")))
        {
            tool.open();
        }

        EditorGUILayout.EndVertical();
    }
}
#endif