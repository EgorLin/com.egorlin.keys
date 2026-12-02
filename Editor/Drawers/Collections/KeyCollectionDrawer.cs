using System;
using System.Collections.Generic;
using EgorLin.Keys.Backend;
using EgorLin.Keys.Backend.Indexers.Collection;
using EgorLin.Keys.Base.Commands;
using EgorLin.Keys.Base.Models;
using EgorLin.Keys.Collections.Data;
using EgorLin.Keys.Editor.CodeGeneration;
using EgorLin.Keys.Editor.Drawers.Utils;
using EgorLin.Keys.Editor.Widgets.Base;
using EgorLin.Keys.Editor.Widgets.Dialogs;
using EgorLin.Keys.Editor.Widgets.Items;
using EgorLin.Keys.Editor.Widgets.Paths;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Tags.Data;
using EgorLin.Keys.Utils;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Drawers.Collections
{
    [CustomPropertyDrawer(typeof(KeyCollection))]
    public class KeyCollectionDrawer : PropertyDrawer
    {
        private readonly Dictionary<(int instanceId, string path), DrawerState> _stateMap = new();
        private bool _undoHooked;

        private void EnsureUndoHooked()
        {
            if (_undoHooked)
            {
                return;
            }

            _undoHooked = true;
            Undo.undoRedoPerformed += HandleUndoRedo;
        }

        private void HandleUndoRedo()
        {
            foreach (var state in _stateMap.Values)
            {
                state.ModelKeys.SetDirty(true);
                state.ModelPath.SetIsDirty(true);
                state.RenamingKeyId = KeyId.Empty;
            }

            KeysBackend.Rebuild();
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EnsureUndoHooked();
            KeysBackend.EnsureInitialized();
            DrawLayout(property);
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label) => 0f;

        private DrawerState GetState(SerializedProperty property)
        {
            var id = (property.serializedObject.targetObject.GetInstanceID(), property.propertyPath);

            if (!_stateMap.TryGetValue(id, out var state))
            {
                state = new DrawerState();
                _stateMap[id] = state;
            }

            return state;
        }

        private void DrawLayout(SerializedProperty property)
        {
            var state = GetState(property);
            var collection = GetCollection(property);

            if (collection == null)
            {
                EditorGUILayout.HelpBox("Could not resolve KeyCollection.", MessageType.Error);
                return;
            }

            var owner = property.serializedObject.targetObject;

            DrawDiagnostics(property, collection, owner, state);

            if (KeyWidgetGenerateButton.DrawButton())
            {
                KeyCollectionCodeGenerator.Generate();
            }

            KeyWidgetPathRoot.Draw(
                collection,
                state.ModelPath,
                (undoName, mutate) =>
                {
                    KeyCollectionSaveHelper.RecordAndCommit(property, collection, owner, undoName, mutate);
                    state.ModelPath.SetIsDirty(true);
                },
                () => state.ModelPath.SetIsDirty(true));

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (KeyWidgetItemHeader.Draw(collection.Keys.Count))
            {
                Clear(property, collection, owner, state);
            }

            KeyWidgetBase.DrawSpaceSmall();
            DrawSearchBar(state);
            KeyWidgetBase.DrawSpaceSmall();

            DrawInlineAddBar(property, collection, owner, state);

            KeyWidgetBase.DrawSpaceSmall();

            if (state.ModelKeys.IsDirty)
            {
                CommandKeyItemUpdateFilteredItems.Execute(collection.Keys, state.ModelKeys);
                state.ModelKeys.SetDirty(false);
            }

            DrawList(property, collection, owner, state);

            EditorGUILayout.EndVertical();
        }

        private static void DrawDiagnostics(
            SerializedProperty property,
            KeyCollection collection,
            UnityEngine.Object owner,
            DrawerState state)
        {
            if (owner is Component comp && comp.gameObject.scene.IsValid())
            {
                EditorGUILayout.HelpBox(
                    "Keys on scene GameObjects are not indexed globally. Prefer ScriptableObject assets or Prefabs.",
                    MessageType.Warning);
            }

            int dupCount = 0;
            var keys = collection.Keys;
            for (int i = 0; i < keys.Count; i++)
            {
                if (KeyCollectionOwnerIndexer.IsDuplicate(keys[i].Id))
                {
                    dupCount++;
                }
            }

            if (dupCount > 0)
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.HelpBox(
                    $"{dupCount} key(s) share duplicate KeyIds with another collection (often caused by duplicating an asset).",
                    MessageType.Error);
                if (GUILayout.Button("Regenerate Duplicate IDs"))
                {
                    KeyCollectionSaveHelper.RecordAndCommit(property, collection, owner, "Regenerate Duplicate KeyIds", () =>
                    {
                        for (int i = 0; i < collection.Keys.Count; i++)
                        {
                            var k = collection.Keys[i];
                            if (KeyCollectionOwnerIndexer.IsDuplicate(k.Id))
                            {
                                collection.Keys[i] = KeyTag.Create(k.Value);
                            }
                        }
                    });
                    state.ModelKeys.SetDirty(true);
                }
                EditorGUILayout.EndVertical();
                KeyWidgetBase.DrawSpaceSmall();
            }
        }

        private static void DrawSearchBar(DrawerState state)
        {
            var textSearch = KeyWidgetItemSearchBar.DrawSearchBar(state.ModelKeys.Text);

            if (textSearch != state.ModelKeys.Text)
            {
                state.ModelKeys.SetTextSearch(textSearch);
                state.ModelKeys.SetDirty(true);
            }
        }

        private static void DrawInlineAddBar(
            SerializedProperty property,
            KeyCollection collection,
            UnityEngine.Object owner,
            DrawerState state)
        {
            EditorGUILayout.BeginHorizontal();

            var e = Event.current;
            bool enterPressed = e.type == EventType.KeyDown &&
                                (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) &&
                                GUI.GetNameOfFocusedControl() == "KeyCollectionInlineAdd";

            GUI.SetNextControlName("KeyCollectionInlineAdd");
            state.QuickAddText = EditorGUILayout.TextField(state.QuickAddText);

            var prevBg = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.4f, 0.8f, 0.4f);
            bool clickedAdd = GUILayout.Button(new GUIContent("+ Add", "Add key (comma-separated for bulk add)"), GUILayout.Width(65));
            GUI.backgroundColor = prevBg;

            if ((clickedAdd || enterPressed) && !string.IsNullOrWhiteSpace(state.QuickAddText))
            {
                if (enterPressed)
                {
                    e.Use();
                }

                AddBulkKeys(property, collection, owner, state, state.QuickAddText);
                state.QuickAddText = string.Empty;
                GUI.FocusControl("KeyCollectionInlineAdd");
            }

            EditorGUILayout.EndHorizontal();
        }

        private static void AddBulkKeys(
            SerializedProperty property,
            KeyCollection collection,
            UnityEngine.Object owner,
            DrawerState state,
            string rawInput)
        {
            var parts = rawInput.Split(',');
            var toAdd = new List<string>();

            for (int i = 0; i < parts.Length; i++)
            {
                var formatted = KeyTagUtils.Format(parts[i].Trim());
                if (string.IsNullOrEmpty(formatted))
                {
                    continue;
                }

                if (collection.TryGetKeyByName(formatted, out _) || toAdd.Contains(formatted))
                {
                    Debug.LogWarning($"[Keys] Skipped duplicate key '{formatted}'.");
                    continue;
                }

                toAdd.Add(formatted);
            }

            if (toAdd.Count == 0)
            {
                return;
            }

            KeyCollectionSaveHelper.RecordAndCommit(property, collection, owner, "Add Keys", () =>
            {
                for (int i = 0; i < toAdd.Count; i++)
                {
                    collection.Keys.Add(KeyTag.Create(toAdd[i]));
                }
            });

            state.ModelKeys.SetDirty(true);
        }

        private void DrawList(
            SerializedProperty property,
            KeyCollection collection,
            UnityEngine.Object owner,
            DrawerState state)
        {
            if (state.ModelKeys.FilteredItems.Count == 0)
            {
                KeyWidgetItemList.DrawEmptyHelpBox(collection.Keys.Count > 0, state.ModelKeys.Text);
                return;
            }

            var result = KeyWidgetItemList.DrawList(
                state.ModelKeys,
                keyItem =>
                {
                    bool isRenaming = !state.RenamingKeyId.IsEmpty && state.RenamingKeyId == keyItem.Id;
                    return KeyWidgetItemRaw.Draw(
                        keyItem,
                        keyItem.Id,
                        isRenaming,
                        state.RenameBuffer,
                        next => state.RenameBuffer = next,
                        () => state.RenamingKeyId = KeyId.Empty);
                });

            if (result.HasItemToRemove)
            {
                var targetKey = state.ModelKeys.FilteredItems[result.Index];
                KeyCollectionSaveHelper.RecordAndCommit(property, collection, owner, "Remove Key", () =>
                {
                    collection.Keys.Remove(targetKey);
                });
                state.ModelKeys.SetDirty(true);
            }

            if (result.HasItemToRename)
            {
                var targetKey = state.ModelKeys.FilteredItems[result.Index];
                state.RenamingKeyId = targetKey.Id;
                state.RenameBuffer = targetKey.Value;
            }

            if (result.HasItemRenameCommitted)
            {
                CommitRename(property, collection, owner, state, state.ModelKeys.FilteredItems[result.Index], result.CommittedName);
            }
        }

        private static void CommitRename(
            SerializedProperty property,
            KeyCollection collection,
            UnityEngine.Object owner,
            DrawerState state,
            KeyTag targetKey,
            string newNameRaw)
        {
            var newName = KeyTagUtils.Format((newNameRaw ?? string.Empty).Trim());
            state.RenamingKeyId = KeyId.Empty;

            if (string.IsNullOrEmpty(newName) || string.Equals(newName, targetKey.Value, StringComparison.Ordinal))
            {
                return;
            }

            if (collection.TryGetKeyByName(newName, out var existing) && existing.Id != targetKey.Id)
            {
                KeyWidgetDialogDuplicate.Draw();
                return;
            }

            KeyCollectionSaveHelper.RecordAndCommit(property, collection, owner, "Rename Key", () =>
            {
                for (int i = 0; i < collection.Keys.Count; i++)
                {
                    if (collection.Keys[i].Id == targetKey.Id)
                    {
                        collection.Keys[i] = collection.Keys[i].WithValue(newName);
                        break;
                    }
                }
            });

            state.ModelKeys.SetDirty(true);
        }

        private static void Clear(
            SerializedProperty property,
            KeyCollection collection,
            UnityEngine.Object owner,
            DrawerState state)
        {
            if (!KeyWidgetDialogClear.Draw(collection.Keys.Count))
            {
                return;
            }

            KeyCollectionSaveHelper.RecordAndCommit(property, collection, owner, "Clear All Keys", () =>
            {
                collection.Keys.Clear();
            });
            state.ModelKeys.SetDirty(true);
        }

        private static KeyCollection GetCollection(SerializedProperty property)
        {
            var target = property.serializedObject.targetObject;
            return ReflectionUtils.ResolveValue(target, property.propertyPath) as KeyCollection;
        }

        private sealed class DrawerState
        {
            public readonly ModelKeyWidgetPathRoot ModelPath = new();
            public readonly ModelKeyItems<KeyTag> ModelKeys = new(item => item);
            public string QuickAddText = string.Empty;
            public KeyId RenamingKeyId = KeyId.Empty;
            public string RenameBuffer = string.Empty;
        }
    }
}
