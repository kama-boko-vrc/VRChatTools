# VRChatTools

English | [日本語](README.ja.md)

A collection of Unity editor extensions for modifying VRChat avatars.

## Installation

### VCC / ALCOM (recommended)

Add the repository from the link below.

[Add to VCC](https://kama-boko-vrc.github.io/VRChatTools/)

Alternatively, you can add the following URL directly from "Settings > Packages > Add Repository" in VCC/ALCOM.

```
https://kama-boko-vrc.github.io/VRChatTools/index.json
```

After adding it, add the `VRChatTools` package from your project's "Manage Project" screen to install all of the tools below at once.

### Manual installation

If you don't use VCC/ALCOM, you can also copy this repository's entire `Editor` folder anywhere under your Unity project's `Assets` folder (the code is wrapped in `#if UNITY_EDITOR`, so it is not included in builds). Every tool uses the shared code in `Editor/Common/`, so copying a single tool's `.cs` file on its own will not work.

## VRChatToolsHub

A hub window that lists all the tools and lets you open them while reading a short description of the selected one. Use it as the starting point when you forget which tool does what. The tools have no menu items of their own; they can only be opened from this hub.

### Usage

1. Open `Tools > VRChatTools` from the menu
2. Select a tool from the list on the left to see a short description on the right
3. Click "Open Tool" to open that tool's window

### Display language

You can switch the display language of all the tools (日本語 / English) from "Language" at the top right of the hub window. By default, the tools are shown in Japanese if your OS language is Japanese, and in English otherwise. Your choice is kept after restarting Unity (per machine and user).

## ArmatureScaleCopier

An editor extension that copies each bone's `localScale` and `MA Scale Adjuster` (components whose type name contains "ScaleAdjuster") between Armatures with the same structure.

- A: source (the avatar body's Armature)
- B: target (the Armature of an outfit, hair, etc., which may be missing some bones)

### Usage

1. Open `Tools > VRChatTools` from the menu, then select "Armature Scale Copier" from the list and open it
2. Drag and drop the Transform of each Armature into A (Source) and B (Target)
3. Click "Copy" to walk the bones recursively and copy `localScale` and `MA Scale Adjuster` wherever the bone names match
   - Bones that don't exist in B are skipped, and their count is shown in the log afterward

## ScaleResetter

An editor extension that resets the `localScale` of the specified Transform and all of its descendants to `(1, 1, 1)`.

### Usage

1. Open `Tools > VRChatTools` from the menu, then select "Scale Resetter" from the list and open it
2. Drag and drop the root Transform of the hierarchy you want to reset into "Target"
3. Click "Reset Scale to 1.0" to reset the `localScale` of the target and every Transform under it to `(1,1,1)`

## BlendShapeResetter

An editor extension that resets every BlendShape weight to 0 on all SkinnedMeshRenderers in the specified Transform and all of its descendants.

### Usage

1. Open `Tools > VRChatTools` from the menu, then select "Blend Shape Resetter" from the list and open it
2. Drag and drop the root Transform of the hierarchy you want to reset into "Target"
3. Click "Reset BlendShapes to 0" to reset the BlendShape weights of every SkinnedMeshRenderer in the target and under it to 0 (supports Undo; press Ctrl+Z to restore)

## ArmatureComponentCleaner

An editor extension that recursively removes every component except Transform from the specified Transform and all of its descendants.

### Usage

1. Open `Tools > VRChatTools` from the menu, then select "Armature Component Cleaner" from the list and open it
2. Drag and drop the root Transform of the hierarchy you want to process into "Target"
3. Click "Remove All Except Transform" to recursively remove every component except Transform from the target and all GameObjects under it (supports Undo; press Ctrl+Z to restore)

## LilToonPropertyCopier

An editor extension that copies only the selected shader properties from one material (the source) to multiple materials (the targets) at once. It isn't limited to lilToon: it works with any shader, as long as the source and targets use the same shader.

### Usage

1. Open `Tools > VRChatTools` from the menu, then select "LilToon Property Copier" from the list and open it
2. Set your avatar's root in "Avatar" to list the materials it uses
3. For each material, check "From" (the source, only one) or "To" (the targets, one or more)
4. The source's shader properties are listed with checkboxes; check the ones you want to copy ("Select All" / "Deselect All" buttons are available)
5. Click "Copy" to apply only the selected properties to all target materials at once (supports Undo)

## WriteDefaultsBatchSetter

An editor extension that, given just your avatar's root, counts the current Write Defaults setting of every State (including sub-state machines) in all the Animator Controllers the avatar uses (each Playable Layer of the VRCAvatarDescriptor and every Animator component under the avatar), and turns them all ON or OFF at once. A warning is shown when ON and OFF are mixed.

### Usage

1. Open `Tools > VRChatTools` from the menu, then select "Write Defaults Batch Setter" from the list and open it
2. Set your avatar's root in "Avatar Root"
3. Click "Scan" to show the number of States and the ON/OFF counts for each Controller and in total
4. Click "Set All States ON" / "Set All States OFF" to apply the setting to every State in every Controller (supports Undo)

## AvatarMenuOrganizer

An editor extension that, given just your avatar's root, lists the Expressions Menu (radial menu, including submenus) together with the layers and parameters of all the Animator Controllers the avatar uses (each Playable Layer of the VRCAvatarDescriptor and every Animator component under the avatar). Every menu control, layer, and parameter has a checkbox, and you can delete the selected ones at once.

Checking a menu control automatically checks the parameters it references (parameter/subParameters) as well, so you can delete radial menu items together with the parameters they used (you can still uncheck the parameters manually).

What is marked as "Unused" (this is only a rough hint; it doesn't check or uncheck anything automatically):

- Menu controls: the referenced parameter exists in neither the VRCExpressionParameters nor any Animator Controller, or the SubMenu reference is empty or missing
- Layers: the layer has no States
- Parameters: not referenced by any regular Transition / Any State Transition / Entry Transition condition (parameter), any State's Motion Time / Speed / Cycle Offset / Mirror parameter, any BlendTree's (including Direct) Blend Parameter, or the Expressions Menu's parameter/subParameters

It has no direct reference to the VRCSDK; it reads the fields of the VRCAvatarDescriptor and Expressions Menu through SerializedObject.

### Usage

1. Open `Tools > VRChatTools` from the menu, then select "Avatar Menu Organizer" from the list and open it
2. Set your avatar's root in "Avatar Root"
3. Click "Scan" to show the Expressions Menu tree and the layers and parameters of all Animator Controllers as checklists (everything is unchecked by default, and each list has "Select All" / "Deselect All" buttons)
4. Click "Delete Selected Menus, Layers, and Parameters" to delete only the selected items at once (supports Undo)

## QuickPrefabPlacer

An editor extension that lets you register multiple prefabs and place any of them in one click by choosing it from the Hierarchy right-click menu (GameObject menu). Registrations are saved to EditorPrefs and persist (per machine and user).

### Usage

1. Open `Tools > VRChatTools` from the menu, then select "Quick Prefab Placer" from the list and open it
2. Click "+ Add Prefab" to register the prefabs you want to place (you can register several; click `-` to remove one)
3. Right-click in the Hierarchy (or open the GameObject menu) and hover over "Place Prefab" to see a submenu listing the registered prefabs
4. Choose one from the submenu to place it as a child of the selected object (at the scene root if nothing is selected; supports Undo)
   - If an object with the same name already exists there, `(1)`, `(2)`... is appended automatically, following Unity's duplicate naming rule, so that names don't collide

## TextureCompressionBatchSetter

An editor extension that, given just your avatar's root, collects the texture properties of every material the avatar uses and changes their compression quality to High Quality at once. Other import settings such as resolution (Max Size) are not touched.

Because this changes import settings (.meta), unlike the other tools it cannot be undone with Ctrl+Z. It is strongly recommended to back up your project before using it.

### Usage

1. Open `Tools > VRChatTools` from the menu, then select "Texture Compression Batch Setter" from the list and open it
2. Set your avatar's root in "Avatar" to list the textures it uses along with their current compression quality
3. Click "Set Compression to High Quality" to change the compression quality of all listed textures to High Quality and reimport them

## Disclaimer

The tools in this repository are mainly implemented by Claude Code, with the author involved as a reviewer.

The author accepts no responsibility whatsoever for any corruption or loss of avatar data, unintended modifications, or any other damage resulting from the use of these tools. Use them entirely at your own risk. It is strongly recommended to back up your project before using tools that perform operations that are hard to undo, especially deleting layers, parameters, or menus, or changing Write Defaults in bulk.

## License

[MIT License](LICENSE)
