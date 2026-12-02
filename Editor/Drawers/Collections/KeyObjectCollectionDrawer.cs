using System;
using System.Collections.Generic;
using System.Linq.Expressions;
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
    [CustomPropertyDrawer(typeof(KeyObjectCollection<>), useForChildren: true)]
    public class KeyObjectCollectionDrawer : PropertyDrawer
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
                state.SetModelDirty(true);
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
            var target = property.serializedObject.targetObject;
            var rawColl = ReflectionUtils.ResolveValue(target, property.propertyPath);

            if (rawColl == null)
            {
                EditorGUILayout.HelpBox("Could not resolve KeyObjectCollection.", MessageType.Error);
                return;
            }

            DrawTyped(property, rawColl, target, state);
        }

        private void DrawTyped(SerializedProperty property, object rawColl, UnityEngine.Object owner, DrawerState state)
        {
            var collBase = (KeyCollectionBase)rawColl;
            var adapter = state.GetAdapter(rawColl);

            DrawDiagnostics(property, collBase, adapter, owner, state);

            if (KeyWidgetGenerateButton.DrawButton())
            {
                KeyCollectionCodeGenerator.Generate();
            }

            KeyWidgetPathRoot.Draw(
                collBase,
                state.ModelPath,
                (undoName, mutate) =>
                {
                    KeyCollectionSaveHelper.RecordAndCommit(property, collBase, owner, undoName, mutate);
                    state.ModelPath.SetIsDirty(true);
                },
                () => state.ModelPath.SetIsDirty(true));

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            if (KeyWidgetItemHeader.Draw(adapter.Count))
            {
                ClearViaAdapter(property, collBase, owner, adapter, state);
            }

            KeyWidgetBase.DrawSpaceSmall();
            DrawSearchBar(adapter, state);
            KeyWidgetBase.DrawSpaceSmall();

            DrawInlineAddBar(property, collBase, owner, adapter, state);

            KeyWidgetBase.DrawSpaceSmall();

            if (adapter.ModelIsDirty)
            {
                adapter.RebuildFilteredItems();
                adapter.SetModelDirty(false);
            }

            DrawListViaAdapter(property, collBase, owner, adapter, state);

            EditorGUILayout.EndVertical();
        }

        private static void DrawDiagnostics(
            SerializedProperty property,
            KeyCollectionBase collBase,
            ICollectionAdapter adapter,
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
            foreach (var k in collBase.GetAllKeys())
            {
                if (KeyCollectionOwnerIndexer.IsDuplicate(k.Id))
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
                    KeyCollectionSaveHelper.RecordAndCommit(property, collBase, owner, "Regenerate Duplicate KeyIds", () =>
                    {
                        adapter.RegenerateDuplicateIds();
                    });
                    state.SetModelDirty(true);
                }
                EditorGUILayout.EndVertical();
                KeyWidgetBase.DrawSpaceSmall();
            }
        }

        private static void DrawSearchBar(ICollectionAdapter adapter, DrawerState state)
        {
            var textSearch = KeyWidgetItemSearchBar.DrawSearchBar(adapter.ModelText);

            if (textSearch != adapter.ModelText)
            {
                adapter.SetModelText(textSearch);
                state.SetModelDirty(true);
            }
        }

        private static void DrawInlineAddBar(
            SerializedProperty property,
            KeyCollectionBase collBase,
            UnityEngine.Object owner,
            ICollectionAdapter adapter,
            DrawerState state)
        {
            EditorGUILayout.BeginHorizontal();

            var e = Event.current;
            bool enterPressed = e.type == EventType.KeyDown &&
                                (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) &&
                                GUI.GetNameOfFocusedControl() == "KeyObjectCollectionInlineAdd";

            GUI.SetNextControlName("KeyObjectCollectionInlineAdd");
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

                var parts = state.QuickAddText.Split(',');
                var toAdd = new List<string>();
                for (int i = 0; i < parts.Length; i++)
                {
                    var formatted = KeyTagUtils.Format(parts[i].Trim());
                    if (string.IsNullOrEmpty(formatted))
                    {
                        continue;
                    }

                    if (adapter.HasKeyName(formatted) || toAdd.Contains(formatted))
                    {
                        Debug.LogWarning($"[Keys] Skipped duplicate key '{formatted}'.");
                        continue;
                    }

                    toAdd.Add(formatted);
                }

                if (toAdd.Count > 0)
                {
                    KeyCollectionSaveHelper.RecordAndCommit(property, collBase, owner, "Add Keys", () =>
                    {
                        for (int i = 0; i < toAdd.Count; i++)
                        {
                            adapter.Add(toAdd[i]);
                        }
                    });
                    state.SetModelDirty(true);
                }

                state.QuickAddText = string.Empty;
                GUI.FocusControl("KeyObjectCollectionInlineAdd");
            }

            EditorGUILayout.EndHorizontal();
        }

        private static void DrawListViaAdapter(
            SerializedProperty property,
            KeyCollectionBase collBase,
            UnityEngine.Object owner,
            ICollectionAdapter adapter,
            DrawerState state)
        {
            if (adapter.FilteredCount == 0)
            {
                KeyWidgetItemList.DrawEmptyHelpBox(adapter.Count > 0, adapter.ModelText);
                return;
            }

            var valuesArraySP = property
                .FindPropertyRelative("_keys")
                ?.FindPropertyRelative("Values");

            var result = adapter.DrawList(valuesArraySP, state);

            if (adapter.ConsumeValueDirty())
            {
                adapter.InvalidateCache();
                CommandKeyCollectionSaveAsset.Execute(owner);
            }

            if (result.HasItemToRemove)
            {
                KeyCollectionSaveHelper.RecordAndCommit(property, collBase, owner, "Remove Key", () =>
                {
                    adapter.RemoveAt(result.Index);
                });
                state.SetModelDirty(true);
            }

            if (result.HasItemToRename)
            {
                adapter.BeginRename(result.Index, state);
            }

            if (result.HasItemRenameCommitted)
            {
                var newName = KeyTagUtils.Format((result.CommittedName ?? string.Empty).Trim());
                var oldKeyId = state.RenamingKeyId;
                state.RenamingKeyId = KeyId.Empty;

                if (!string.IsNullOrEmpty(newName) && !oldKeyId.IsEmpty)
                {
                    if (adapter.HasOtherKeyWithName(newName, oldKeyId))
                    {
                        KeyWidgetDialogDuplicate.Draw();
                    }
                    else
                    {
                        KeyCollectionSaveHelper.RecordAndCommit(property, collBase, owner, "Rename Key", () =>
                        {
                            adapter.RenameById(oldKeyId, newName);
                        });
                        state.SetModelDirty(true);
                    }
                }
            }
        }

        private static void ClearViaAdapter(
            SerializedProperty property,
            KeyCollectionBase collBase,
            UnityEngine.Object owner,
            ICollectionAdapter adapter,
            DrawerState state)
        {
            if (!KeyWidgetDialogClear.Draw(adapter.Count))
            {
                return;
            }

            KeyCollectionSaveHelper.RecordAndCommit(property, collBase, owner, "Clear All Keys", () =>
            {
                adapter.Clear();
            });
            state.SetModelDirty(true);
        }

        private interface ICollectionAdapter
        {
            int Count { get; }
            int FilteredCount { get; }
            string ModelText { get; }
            bool ModelIsDirty { get; }

            void SetModelText(string text);
            void SetModelDirty(bool value);
            void RebuildFilteredItems();

            KeyWidgetItemListResult DrawList(SerializedProperty valuesArraySP, DrawerState state);
            bool ConsumeValueDirty();
            void InvalidateCache();

            bool HasKeyName(string name);
            bool HasOtherKeyWithName(string name, KeyId excludeId);
            void RemoveAt(int filteredIndex);
            void BeginRename(int filteredIndex, DrawerState state);
            void RenameById(KeyId keyId, string newName);
            void Add(string tag);
            void Clear();
            void RegenerateDuplicateIds();
        }

        private sealed class CollectionAdapter<T> : ICollectionAdapter
        {
            private readonly KeyObjectCollection<T> _collection;
            private readonly ModelKeyItems<KeyObjectEntry<T>> _model;
            private bool _valueDirty;

            public CollectionAdapter(
                KeyObjectCollection<T> collection,
                ModelKeyItems<KeyObjectEntry<T>> model)
            {
                _collection = collection;
                _model = model;
            }

            public int Count => _collection.Keys.Count;
            public int FilteredCount => _model.FilteredItems.Count;
            public string ModelText => _model.Text;
            public bool ModelIsDirty => _model.IsDirty;

            public void SetModelText(string text) => _model.SetTextSearch(text);
            public void SetModelDirty(bool value) => _model.SetDirty(value);

            public void RebuildFilteredItems()
            {
                CommandKeyItemUpdateFilteredItems.Execute(_collection.Keys, _model);
            }

            public KeyWidgetItemListResult DrawList(SerializedProperty valuesArraySP, DrawerState state)
            {
                return KeyWidgetItemList.DrawList(_model, (entry, filteredIdx) =>
                {
                    SerializedProperty valueSP = null;

                    if (valuesArraySP != null && filteredIdx < _model.FilteredIndices.Count)
                    {
                        var srcIndex = _model.FilteredIndices[filteredIdx];
                        if (srcIndex >= 0 && srcIndex < valuesArraySP.arraySize)
                        {
                            valueSP = valuesArraySP
                                .GetArrayElementAtIndex(srcIndex)
                                .FindPropertyRelative("Value");
                        }
                    }

                    EditorGUI.BeginChangeCheck();

                    bool isRenaming = !state.RenamingKeyId.IsEmpty && state.RenamingKeyId == entry.Key.Id;
                    var raw = KeyWidgetItemRawObject.Draw(
                        entry,
                        valueSP,
                        isRenaming,
                        state.RenameBuffer,
                        next => state.RenameBuffer = next,
                        () => state.RenamingKeyId = KeyId.Empty);

                    if (EditorGUI.EndChangeCheck())
                    {
                        _valueDirty = true;
                    }

                    return raw;
                });
            }

            public bool ConsumeValueDirty()
            {
                var dirty = _valueDirty;
                _valueDirty = false;
                return dirty;
            }

            public void InvalidateCache() => _collection.InvalidateCache();

            public bool HasKeyName(string name) => _collection.TryGetKeyByName(name, out _);

            public bool HasOtherKeyWithName(string name, KeyId excludeId)
            {
                return _collection.TryGetKeyByName(name, out var existing) && existing.Id != excludeId;
            }

            public void RemoveAt(int filteredIndex)
            {
                var entry = _model.FilteredItems[filteredIndex];
                _collection.RemoveEntry(entry);
            }

            public void BeginRename(int filteredIndex, DrawerState state)
            {
                var entry = _model.FilteredItems[filteredIndex];
                state.RenamingKeyId = entry.Key.Id;
                state.RenameBuffer = entry.Key.Value;
            }

            public void RenameById(KeyId keyId, string newName)
            {
                for (int i = 0; i < _collection.Keys.Count; i++)
                {
                    var k = _collection.Keys[i];
                    if (k.Key.Id == keyId)
                    {
                        k.Key = k.Key.WithValue(newName);
                        _collection.InvalidateCache();
                        break;
                    }
                }
            }

            public void Add(string tag) => _collection.AddEntry(tag);
            public void Clear() => _collection.ClearEntries();

            public void RegenerateDuplicateIds()
            {
                for (int i = 0; i < _collection.Keys.Count; i++)
                {
                    var entry = _collection.Keys[i];
                    if (KeyCollectionOwnerIndexer.IsDuplicate(entry.Key.Id))
                    {
                        entry.Key = KeyTag.Create(entry.Key.Value);
                    }
                }
                _collection.InvalidateCache();
            }
        }

        private sealed class DrawerState
        {
            public readonly ModelKeyWidgetPathRoot ModelPath = new();
            public string QuickAddText = string.Empty;
            public KeyId RenamingKeyId = KeyId.Empty;
            public string RenameBuffer = string.Empty;

            private ICollectionAdapter _adapter;
            private object _lastCollection;

            public ICollectionAdapter GetAdapter(object rawColl)
            {
                if (_adapter != null && ReferenceEquals(_lastCollection, rawColl))
                {
                    return _adapter;
                }

                _adapter = CreateAdapter(rawColl);
                _lastCollection = rawColl;
                return _adapter;
            }

            public void SetModelDirty(bool value) => _adapter?.SetModelDirty(value);

            private static ICollectionAdapter CreateAdapter(object rawColl)
            {
                var genericCollType = FindGenericBase(rawColl.GetType(), typeof(KeyObjectCollection<>));
                var typeArg = genericCollType.GetGenericArguments()[0];

                var entryType = typeof(KeyObjectEntry<>).MakeGenericType(typeArg);
                var modelType = typeof(ModelKeyItems<>).MakeGenericType(entryType);
                var keyExtractorType = typeof(Func<,>).MakeGenericType(entryType, typeof(KeyTag));

                var entryParam = Expression.Parameter(entryType, "entry");
                var keyField = Expression.Field(entryParam, "Key");
                var lambda = Expression.Lambda(keyExtractorType, keyField, entryParam);
                var keyExtractor = lambda.Compile();

                var model = Activator.CreateInstance(modelType, keyExtractor);

                var adapterType = typeof(CollectionAdapter<>).MakeGenericType(typeArg);
                return (ICollectionAdapter)Activator.CreateInstance(adapterType, rawColl, model);
            }

            private static Type FindGenericBase(Type type, Type genericDefinition)
            {
                var t = type;
                while (t != null && t != typeof(object))
                {
                    if (t.IsGenericType && t.GetGenericTypeDefinition() == genericDefinition)
                    {
                        return t;
                    }

                    t = t.BaseType;
                }

                return type;
            }
        }
    }
}
