#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using static LocalizationUtility;

/// <summary>
/// アバターを指定すると、使用している全Animator Controller
/// （VRCAvatarDescriptorの各Playable Layer、および配下のAnimatorコンポーネント）の
/// 全State（サブステートマシン含む）についてWrite Defaultsの現在値を集計し、
/// 一括でON/OFFに変更するエディタ拡張。
/// VRCSDKへの直接参照は持たせず、SerializedObject経由でVRCAvatarDescriptorのフィールドを読む。
/// </summary>
public class WriteDefaultsBatchSetter : EditorWindow
{
    private class ControllerSummary
    {
        public AnimatorController controller;
        public int totalStates;
        public int onCount;
        public int offCount;
    }

    private Transform avatarRoot;
    private readonly List<ControllerSummary> summaries = new List<ControllerSummary>();
    private bool hasScanned;

    internal static void ShowWindow()
    {
        GetWindow<WriteDefaultsBatchSetter>("Write Defaults Batch Setter");
    }

    private void OnGUI()
    {
        EditorGUILayout.HelpBox(
            Tr("アバターを指定すると、使用している全Animator Controllerの全State（サブステート\n" +
               "マシン含む）についてWrite Defaultsの現在値を集計し、一括でON/OFFに変更できます。",
               "Set an avatar to count the current Write Defaults setting of every State (including\n" +
               "sub-state machines) in all the Animator Controllers it uses, and turn them all ON or OFF at once."),
            MessageType.Info);

        EditorGUI.BeginChangeCheck();
        EditorGUILayout.LabelField(Tr("アバタールート", "Avatar Root"));
        avatarRoot = (Transform)EditorGUILayout.ObjectField(avatarRoot, typeof(Transform), true);
        if (EditorGUI.EndChangeCheck())
        {
            summaries.Clear();
            hasScanned = false;
        }

        EditorGUI.BeginDisabledGroup(avatarRoot == null);
        if (GUILayout.Button(Tr("スキャン", "Scan")))
        {
            Scan();
        }
        EditorGUI.EndDisabledGroup();

        if (!hasScanned) return;

        EditorGUILayout.Space();

        if (summaries.Count == 0)
        {
            EditorGUILayout.HelpBox(Tr("Animator Controllerが見つかりませんでした。", "No Animator Controllers were found."), MessageType.Warning);
            return;
        }

        int totalOn = 0, totalOff = 0, totalStates = 0;
        foreach (ControllerSummary s in summaries)
        {
            EditorGUILayout.LabelField(Tr(
                $"{s.controller.name}: State数 {s.totalStates} / ON {s.onCount} / OFF {s.offCount}",
                $"{s.controller.name}: States {s.totalStates} / ON {s.onCount} / OFF {s.offCount}"));
            totalOn += s.onCount;
            totalOff += s.offCount;
            totalStates += s.totalStates;
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField(
            Tr($"合計: State数 {totalStates} / ON {totalOn} / OFF {totalOff}",
               $"Total: States {totalStates} / ON {totalOn} / OFF {totalOff}"),
            EditorStyles.boldLabel);

        if (totalOn > 0 && totalOff > 0)
        {
            EditorGUILayout.HelpBox(
                Tr("ON/OFFが混在しています。VRChatでは意図しない挙動の原因になるため統一を推奨します。",
                   "ON and OFF are mixed. This can cause unexpected behavior in VRChat, so making them consistent is recommended."),
                MessageType.Warning);
        }

        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button(Tr("全StateをONにする", "Set All States ON"))) SetAll(true);
        if (GUILayout.Button(Tr("全StateをOFFにする", "Set All States OFF"))) SetAll(false);
        EditorGUILayout.EndHorizontal();
    }

    private void Scan()
    {
        summaries.Clear();

        HashSet<AnimatorController> controllers = AvatarUtility.CollectAnimatorControllers(avatarRoot.gameObject);

        foreach (AnimatorController controller in controllers)
        {
            ControllerSummary summary = new ControllerSummary { controller = controller };

            foreach (AnimatorControllerLayer layer in controller.layers)
            {
                if (layer.stateMachine != null) CountStates(layer.stateMachine, summary);
            }

            summaries.Add(summary);
        }

        hasScanned = true;
        Debug.Log("[WriteDefaultsBatchSetter] " + Tr(
            $"スキャン完了: Animator Controller {summaries.Count}件",
            $"Scan complete: {summaries.Count} Animator Controllers"));
    }

    private static void CountStates(AnimatorStateMachine sm, ControllerSummary summary)
    {
        foreach (ChildAnimatorState childState in sm.states)
        {
            summary.totalStates++;
            if (childState.state.writeDefaultValues) summary.onCount++;
            else summary.offCount++;
        }

        foreach (ChildAnimatorStateMachine childSM in sm.stateMachines)
        {
            CountStates(childSM.stateMachine, summary);
        }
    }

    private void SetAll(bool value)
    {
        int changedCount = 0;

        Undo.SetCurrentGroupName("Set Write Defaults");
        int undoGroup = Undo.GetCurrentGroup();

        foreach (ControllerSummary summary in summaries)
        {
            foreach (AnimatorControllerLayer layer in summary.controller.layers)
            {
                if (layer.stateMachine != null) changedCount += ApplyToStateMachine(layer.stateMachine, value);
            }
        }

        Undo.CollapseUndoOperations(undoGroup);

        string onOff = value ? "ON" : "OFF";
        Debug.Log("[WriteDefaultsBatchSetter] " + Tr(
            $"完了: {changedCount}件のStateのWrite Defaultsを{onOff}に変更しました",
            $"Done: set Write Defaults to {onOff} on {changedCount} States"));

        Scan();
    }

    private static int ApplyToStateMachine(AnimatorStateMachine sm, bool value)
    {
        int count = 0;

        foreach (ChildAnimatorState childState in sm.states)
        {
            AnimatorState state = childState.state;
            if (state.writeDefaultValues != value)
            {
                Undo.RecordObject(state, "Set Write Defaults");
                state.writeDefaultValues = value;
                EditorUtility.SetDirty(state);
                count++;
            }
        }

        foreach (ChildAnimatorStateMachine childSM in sm.stateMachines)
        {
            count += ApplyToStateMachine(childSM.stateMachine, value);
        }

        return count;
    }
}
#endif