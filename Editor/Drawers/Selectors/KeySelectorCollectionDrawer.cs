using System;
using System.Collections.Generic;
using EgorLin.Keys.Backend;
using EgorLin.Keys.Backend.Indexers.Items;
using EgorLin.Keys.Collections.Data;
using EgorLin.Keys.Editor.Widgets.Windows;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Owners;
using UnityEditor;
using UnityEditor.Search;
using UnityEditorInternal;
using UnityEngine;

namespace EgorLin.Keys.Editor.Drawers.Selectors
{
    [CustomPropertyDrawer(typeof(KeySelectorCollectionBase), true)]
    public class KeySelectorCollectionDrawer : PropertyDrawer
    {
        private const float HeaderHeight = 22f;
        private const float ToolbarHeight = 22f;
        private const float ToggleWidth = 28f;
        private const float ToggleHeight = 14f;
        private const float RowSpacing = 3f;

        private readonly Dictionary<(int instanceId, string path), ReorderableList> _lists = new();
        private readonly Dictionary<(int instanceId, string path), string> _searchFilters = new();

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            KeysBackend.EnsureInitialized();
            EditorGUI.BeginProperty(position, label, property);

            var propIsSpecific = property.FindPropertyRelative("isSpecificCollection");
            var propSpecific = property.FindPropertyRelative("specificCollection");

            float y = position.y;

            // Header row
            var foldoutRect = new Rect(position.x, y, position.width, HeaderHeight);
            property.isExpanded = EditorGUI.Foldout(
                new Rect(foldoutRect.x, foldoutRect.y, 14f, foldoutRect.height),
                property.isExpanded, GUIContent.none, true);

            var labelRect = new Rect(foldoutRect.x + 14f, y, Mathf.Max(60f, EditorGUIUtility.labelWidth - 14f), HeaderHeight);
            EditorGUI.LabelField(labelRect, label, EditorStyles.boldLabel);

            DrawDefaultCollectionRow(
                new Rect(labelRect.xMax + 4f, y, Mathf.Max(80f, position.width - labelRect.width - 18f), HeaderHeight),
                propIsSpecific, propSpecific);

            y += HeaderHeight + RowSpacing;

            if (property.isExpanded)
            {
                var valuesProp = property.FindPropertyRelative("_keys")?.FindPropertyRelative("Values");
                if (valuesProp != null)
                {
                    var key = (property.serializedObject.targetObject.GetInstanceID(), property.propertyPath);
                    _searchFilters.TryGetValue(key, out var search);
                    search ??= string.Empty;

                    var toolbarRect = new Rect(position.x, y, position.width, ToolbarHeight);
                    DrawToolbar(toolbarRect, key, property, valuesProp, propIsSpecific, propSpecific, ref search);
                    _searchFilters[key] = search;

                    y += ToolbarHeight + RowSpacing;

                    var list = GetList(property, valuesProp);
                    var listRect = new Rect(position.x, y, position.width, list.GetHeight());
                    list.DoList(listRect);
                }
            }

            EditorGUI.EndProperty();
        }

        private static void DrawDefaultCollectionRow(
            Rect rect,
            SerializedProperty propIsSpecific,
            SerializedProperty propSpecific)
        {
            var toggleRect = new Rect(
                rect.x,
                rect.y + (rect.height - ToggleHeight) / 2f,
                ToggleWidth, ToggleHeight);

            bool isOn = propIsSpecific.boolValue;
            EditorGUI.DrawRect(toggleRect, isOn
                ? KeySelectorDrawerStyles.ColorToggleOn
                : KeySelectorDrawerStyles.ColorToggleOff);

            float thumbSize = toggleRect.height - 4f;
            float thumbX = isOn ? toggleRect.xMax - thumbSize - 2f : toggleRect.x + 2f;
            EditorGUI.DrawRect(new Rect(thumbX, toggleRect.y + 2f, thumbSize, thumbSize),
                KeySelectorDrawerStyles.ColorToggleThumb);

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && toggleRect.Contains(e.mousePosition))
            {
                propIsSpecific.boolValue = !isOn;
                GUI.changed = true;
                e.Use();
            }

            var fieldRect = new Rect(toggleRect.xMax + 6f, rect.y, Mathf.Max(40f, rect.width - ToggleWidth - 6f), rect.height);

            using (new EditorGUI.DisabledScope(!propIsSpecific.boolValue))
            {
                var newObj = EditorGUI.ObjectField(fieldRect, propSpecific.objectReferenceValue,
                    typeof(IKeyCollectionContainer), true);
                if (newObj != propSpecific.objectReferenceValue)
                {
                    propSpecific.objectReferenceValue = newObj;
                }
            }
        }

        private void DrawToolbar(
            Rect rect,
            (int instanceId, string path) stateKey,
            SerializedProperty collectionProperty,
            SerializedProperty valuesProp,
            SerializedProperty propIsSpecific,
            SerializedProperty propSpecific,
            ref string search)
        {
            var container = propIsSpecific.boolValue ? propSpecific.objectReferenceValue as IKeyCollectionContainer : null;

            float rightToolsWidth = 0f;
            int totalSourceKeys = 0;
            int mappedCount = 0;
            int duplicateCount = 0;
            var missingKeys = container != null ? new List<KeyId>() : null;

            if (container != null)
            {
                var usedHashes = CollectUsedHashes(valuesProp, out duplicateCount);
                foreach (var col in container.GetCollections())
                {
                    if (col == null) continue;
                    foreach (var k in col.GetAllKeys())
                    {
                        if (k.IsEmpty()) continue;
                        totalSourceKeys++;
                        if (usedHashes.Contains(k.Id))
                        {
                            mappedCount++;
                        }
                        else
                        {
                            missingKeys.Add(k.Id);
                        }
                    }
                }

                rightToolsWidth = missingKeys.Count > 0 ? 205f : 95f;
            }

            float searchWidth = Mathf.Max(80f, rect.width - rightToolsWidth);
            float clearW = string.IsNullOrEmpty(search) ? 0f : 18f;
            var searchRect = new Rect(rect.x, rect.y + 1f, searchWidth - clearW, rect.height - 2f);
            var searchStyle = GUI.skin.FindStyle("ToolbarSearchTextField") ?? EditorStyles.textField;
            search = EditorGUI.TextField(searchRect, search, searchStyle);

            if (!string.IsNullOrEmpty(search))
            {
                if (GUI.Button(new Rect(searchRect.xMax, rect.y + 1f, clearW, rect.height - 2f), "×"))
                {
                    search = string.Empty;
                    GUI.FocusControl(null);
                }
            }

            if (container != null)
            {
                float x = rect.x + searchWidth + 4f;
                var prevColor = GUI.color;
                GUI.color = duplicateCount > 0
                    ? new Color(1f, 0.5f, 0.5f)
                    : (missingKeys.Count > 0 ? new Color(1f, 0.85f, 0.45f) : new Color(0.55f, 0.9f, 0.55f));

                string badge = duplicateCount > 0
                    ? $"{mappedCount}/{totalSourceKeys} ({duplicateCount} dup)"
                    : $"{mappedCount}/{totalSourceKeys} mapped";
                GUI.Label(new Rect(x, rect.y, 90f, rect.height), badge, EditorStyles.miniLabel);
                GUI.color = prevColor;

                if (missingKeys.Count > 0)
                {
                    var btnRect = new Rect(x + 92f, rect.y + 1f, Mathf.Max(60f, rect.xMax - (x + 92f)), rect.height - 2f);
                    if (GUI.Button(btnRect, $"+ Fill Missing ({missingKeys.Count})"))
                    {
                        FillMissingKeys(valuesProp, propIsSpecific, propSpecific, missingKeys);
                    }
                }
            }
        }

        private static void FillMissingKeys(
            SerializedProperty valuesProp,
            SerializedProperty propIsSpecific,
            SerializedProperty propSpecific,
            List<KeyId> missingKeys)
        {
            for (int i = 0; i < missingKeys.Count; i++)
            {
                int idx = valuesProp.arraySize;
                valuesProp.arraySize++;
                var elem = valuesProp.GetArrayElementAtIndex(idx);
                InitializeNewElement(elem, missingKeys[i], propIsSpecific.boolValue, propSpecific.objectReferenceValue);
            }

            valuesProp.serializedObject.ApplyModifiedProperties();
            EditorUtility.SetDirty(valuesProp.serializedObject.targetObject);
        }

        private ReorderableList GetList(SerializedProperty collectionProperty, SerializedProperty valuesProp)
        {
            var key = (collectionProperty.serializedObject.targetObject.GetInstanceID(), collectionProperty.propertyPath);

            if (_lists.TryGetValue(key, out var existing))
            {
                existing.serializedProperty = valuesProp;
                return existing;
            }

            var list = new ReorderableList(valuesProp.serializedObject, valuesProp,
                draggable: true, displayHeader: false, displayAddButton: true, displayRemoveButton: true);

            list.elementHeightCallback = index =>
            {
                var sp = list.serializedProperty;
                if (sp == null || index < 0 || index >= sp.arraySize)
                {
                    return 0f;
                }

                var element = sp.GetArrayElementAtIndex(index);
                if (!MatchesSearch(key, element))
                {
                    return 0f;
                }

                bool isSpecific = IsCollectionSpecific(sp);
                return GetElementHeight(element, isSpecific);
            };

            list.drawElementCallback = (rect, index, active, focused) =>
            {
                var sp = list.serializedProperty;
                if (sp == null || index < 0 || index >= sp.arraySize)
                {
                    return;
                }

                var element = sp.GetArrayElementAtIndex(index);
                if (!MatchesSearch(key, element))
                {
                    return;
                }

                rect.y += 2f;
                var parentProp = GetParentCollectionProperty(sp);
                var propIsSpecific = parentProp?.FindPropertyRelative("isSpecificCollection");
                var propSpecific = parentProp?.FindPropertyRelative("specificCollection");
                bool isSpecific = propIsSpecific != null && propIsSpecific.boolValue;
                var container = isSpecific ? propSpecific?.objectReferenceValue as IKeyCollectionContainer : null;

                var usedHashes = CollectUsedHashes(sp, out _, out var dupSet);
                DrawElement(rect, element, isSpecific, container, usedHashes, dupSet);
            };

            list.onAddCallback = l =>
            {
                var sp = l.serializedProperty;
                int index = sp.arraySize;
                sp.arraySize++;
                var newElement = sp.GetArrayElementAtIndex(index);

                var parentProp = GetParentCollectionProperty(sp);
                var collectionIsSpecific = parentProp?.FindPropertyRelative("isSpecificCollection");
                var collectionSpecific = parentProp?.FindPropertyRelative("specificCollection");

                InitializeNewElement(
                    newElement,
                    KeyId.Empty,
                    collectionIsSpecific != null && collectionIsSpecific.boolValue,
                    collectionSpecific?.objectReferenceValue);

                sp.serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(sp.serializedObject.targetObject);
            };

            list.onRemoveCallback = l =>
            {
                ReorderableList.defaultBehaviours.DoRemoveButton(l);
                l.serializedProperty.serializedObject.ApplyModifiedProperties();
                EditorUtility.SetDirty(l.serializedProperty.serializedObject.targetObject);
            };

            _lists[key] = list;
            return list;
        }

        private bool MatchesSearch((int instanceId, string path) key, SerializedProperty element)
        {
            if (!_searchFilters.TryGetValue(key, out var search) || string.IsNullOrEmpty(search))
            {
                return true;
            }

            var keyProp = element.FindPropertyRelative("Key");
            var idProp = keyProp?.FindPropertyRelative("id");
            var hashProp = idProp?.FindPropertyRelative(nameof(KeyId.Hash));
            if (hashProp == null)
            {
                return true;
            }

            var keyId = KeyId.Create(hashProp.intValue);
            if (keyId.IsEmpty)
            {
                return false;
            }

            if (KeyItemIndexer.TryGetFullPath(keyId, out var fullPath))
            {
                return FuzzySearch.FuzzyMatch(search, fullPath);
            }

            return FuzzySearch.FuzzyMatch(search, keyId.Hash.ToString());
        }

        private static bool IsCollectionSpecific(SerializedProperty valuesProp)
        {
            var parent = GetParentCollectionProperty(valuesProp);
            var prop = parent?.FindPropertyRelative("isSpecificCollection");
            return prop != null && prop.boolValue;
        }

        private static SerializedProperty GetParentCollectionProperty(SerializedProperty valuesProp)
        {
            // valuesProp path is e.g. "Collection._keys.Values"
            var path = valuesProp.propertyPath;
            const string suffix = "._keys.Values";
            if (path.EndsWith(suffix, StringComparison.Ordinal))
            {
                var parentPath = path.Substring(0, path.Length - suffix.Length);
                return valuesProp.serializedObject.FindProperty(parentPath);
            }

            return null;
        }

        private static void InitializeNewElement(
            SerializedProperty element,
            KeyId keyId,
            bool isSpecific,
            UnityEngine.Object specificCollection)
        {
            var keyProp = element.FindPropertyRelative("Key");
            var idProp = keyProp.FindPropertyRelative("id");
            var hashProp = idProp.FindPropertyRelative(nameof(KeyId.Hash));
            hashProp.intValue = keyId.Hash;

            var entryIsSpecific = keyProp.FindPropertyRelative("isSpecificCollection");
            var entrySpecific = keyProp.FindPropertyRelative("specificCollection");
            if (entryIsSpecific != null)
            {
                entryIsSpecific.boolValue = isSpecific;
            }

            if (entrySpecific != null)
            {
                entrySpecific.objectReferenceValue = isSpecific ? specificCollection : null;
            }

            var valueProp = element.FindPropertyRelative("Value");
            if (valueProp != null)
            {
                ResetPropertyValue(valueProp);
            }
        }

        private static void ResetPropertyValue(SerializedProperty prop)
        {
            switch (prop.propertyType)
            {
                case SerializedPropertyType.Integer: prop.intValue = 0; break;
                case SerializedPropertyType.Boolean: prop.boolValue = false; break;
                case SerializedPropertyType.Float: prop.floatValue = 0f; break;
                case SerializedPropertyType.String: prop.stringValue = string.Empty; break;
                case SerializedPropertyType.ObjectReference: prop.objectReferenceValue = null; break;
                case SerializedPropertyType.Enum: prop.enumValueIndex = 0; break;
                case SerializedPropertyType.Vector2: prop.vector2Value = Vector2.zero; break;
                case SerializedPropertyType.Vector3: prop.vector3Value = Vector3.zero; break;
                case SerializedPropertyType.Color: prop.colorValue = Color.white; break;
                case SerializedPropertyType.Generic:
                    if (prop.isArray)
                    {
                        prop.ClearArray();
                    }
                    else
                    {
                        var child = prop.Copy();
                        var end = prop.GetEndProperty();
                        if (child.NextVisible(true))
                        {
                            while (!SerializedProperty.EqualContents(child, end))
                            {
                                ResetPropertyValue(child);
                                if (!child.NextVisible(false))
                                {
                                    break;
                                }
                            }
                        }
                    }
                    break;
            }
        }

        private static HashSet<int> CollectUsedHashes(SerializedProperty valuesProp, out int duplicateCount)
        {
            return CollectUsedHashes(valuesProp, out duplicateCount, out _);
        }

        private static HashSet<int> CollectUsedHashes(SerializedProperty valuesProp, out int duplicateCount, out HashSet<int> duplicates)
        {
            var set = new HashSet<int>();
            duplicates = new HashSet<int>();
            duplicateCount = 0;

            for (int i = 0; i < valuesProp.arraySize; i++)
            {
                var elem = valuesProp.GetArrayElementAtIndex(i);
                var hashProp = elem.FindPropertyRelative("Key")?.FindPropertyRelative("id")?.FindPropertyRelative(nameof(KeyId.Hash));
                if (hashProp == null || hashProp.intValue == 0)
                {
                    continue;
                }

                if (!set.Add(hashProp.intValue))
                {
                    duplicates.Add(hashProp.intValue);
                    duplicateCount++;
                }
            }

            return set;
        }

        private static float GetElementHeight(SerializedProperty element, bool isCollectionSpecific)
        {
            var keyProp = element.FindPropertyRelative("Key");
            var valueProp = element.FindPropertyRelative("Value");

            if (isCollectionSpecific)
            {
                bool singleLineValue = valueProp != null && !valueProp.hasVisibleChildren;
                if (singleLineValue)
                {
                    return KeySelectorDrawerStyles.RowHeight + 6f;
                }

                float vh = valueProp != null ? EditorGUI.GetPropertyHeight(valueProp, true) : 0f;
                return KeySelectorDrawerStyles.RowHeight + vh + 8f;
            }

            float keyHeight = EditorGUI.GetPropertyHeight(keyProp, true);
            float valueHeight = EditorGUI.GetPropertyHeight(valueProp, true) + 2f;
            return keyHeight + valueHeight + 4f;
        }

        private static void DrawElement(
            Rect rect,
            SerializedProperty element,
            bool isCollectionSpecific,
            IKeyCollectionContainer containerFilter,
            HashSet<int> usedHashes,
            HashSet<int> duplicateHashes)
        {
            var keyProp = element.FindPropertyRelative("Key");
            var valueProp = element.FindPropertyRelative("Value");

            if (isCollectionSpecific)
            {
                var idProp = keyProp.FindPropertyRelative("id");
                var hashProp = idProp.FindPropertyRelative(nameof(KeyId.Hash));
                var keyId = KeyId.Create(hashProp.intValue);

                if (duplicateHashes.Contains(keyId.Hash))
                {
                    EditorGUI.DrawRect(new Rect(rect.x - 2f, rect.y - 1f, rect.width + 4f, KeySelectorDrawerStyles.RowHeight + 2f),
                        new Color(0.95f, 0.7f, 0.2f, 0.2f));
                }

                bool singleLineValue = valueProp != null && !valueProp.hasVisibleChildren;
                var searchOpts = new KeySelectorSearchOptions
                {
                    CollectionFilter = containerFilter,
                    CurrentKey = keyId,
                    UsedKeyIds = usedHashes
                };

                if (singleLineValue)
                {
                    float keyW = Mathf.Floor(rect.width * 0.48f);
                    var keyRect = new Rect(rect.x, rect.y, keyW, KeySelectorDrawerStyles.RowHeight);
                    KeySelectorDrawer.DrawCompactKeyButton(keyRect, hashProp, keyId, searchOpts);

                    var valueRect = new Rect(keyRect.xMax + 6f, rect.y + 1f, Mathf.Max(40f, rect.width - keyW - 6f), EditorGUIUtility.singleLineHeight);
                    EditorGUI.PropertyField(valueRect, valueProp, GUIContent.none, false);
                }
                else
                {
                    var keyRect = new Rect(rect.x, rect.y, rect.width, KeySelectorDrawerStyles.RowHeight);
                    KeySelectorDrawer.DrawCompactKeyButton(keyRect, hashProp, keyId, searchOpts);

                    if (valueProp != null)
                    {
                        var valueRect = new Rect(rect.x, keyRect.yMax + 2f, rect.width, EditorGUI.GetPropertyHeight(valueProp, true));
                        EditorGUI.PropertyField(valueRect, valueProp, GUIContent.none, true);
                    }
                }

                return;
            }

            float keyHeight = EditorGUI.GetPropertyHeight(keyProp, true);
            var fullKeyRect = new Rect(rect.x, rect.y, rect.width, keyHeight);
            EditorGUI.PropertyField(fullKeyRect, keyProp, GUIContent.none, true);

            if (valueProp != null)
            {
                var valueRect = new Rect(
                    rect.x, fullKeyRect.yMax + 2f, rect.width,
                    EditorGUI.GetPropertyHeight(valueProp, true));
                EditorGUI.PropertyField(valueRect, valueProp, new GUIContent(""), true);
            }
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float height = HeaderHeight + RowSpacing;

            if (!property.isExpanded)
            {
                return height;
            }

            height += ToolbarHeight + RowSpacing;

            var valuesProp = property.FindPropertyRelative("_keys")?.FindPropertyRelative("Values");
            if (valuesProp == null)
            {
                return height;
            }

            var list = GetList(property, valuesProp);
            height += list.GetHeight();
            return height;
        }
    }
}
