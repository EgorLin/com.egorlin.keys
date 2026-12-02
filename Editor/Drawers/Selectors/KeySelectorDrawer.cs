using System.Collections.Generic;
using System.Reflection;
using EgorLin.Keys.Attributes;
using EgorLin.Keys.Backend;
using EgorLin.Keys.Backend.Indexers.Collection;
using EgorLin.Keys.Backend.Indexers.Items;
using EgorLin.Keys.Editor.Widgets.Windows;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Owners;
using EgorLin.Keys.Selectors.Assets;
using EgorLin.Keys.Utils;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Drawers.Selectors
{
    [CustomPropertyDrawer(typeof(KeySelector))]
    public class KeySelectorDrawer : PropertyDrawer
    {
        private static readonly Dictionary<(int instanceId, string path), bool> FilterExpandedMap = new();

        private static GUIStyle _keyPathStyle;
        private static GUIStyle _keyPathEmptyStyle;
        private static GUIStyle _keyPathMissingStyle;
        private static GUIStyle _iconStyle;

        private static void EnsureStyles()
        {
            if (_keyPathStyle != null)
            {
                return;
            }

            _keyPathStyle = KeySelectorDrawerStyles.CreateKeyPathStyle();
            _keyPathEmptyStyle = KeySelectorDrawerStyles.CreateKeyPathEmptyStyle();
            _keyPathMissingStyle = KeySelectorDrawerStyles.CreateKeyPathMissingStyle();
            _iconStyle = KeySelectorDrawerStyles.CreateIconStyle();
        }

        private static bool IsFilterExpanded(SerializedProperty property, bool hasAttributeFilter, bool isSpecificWithNull)
        {
            if (hasAttributeFilter)
            {
                return false;
            }

            var key = (property.serializedObject.targetObject.GetInstanceID(), property.propertyPath);
            if (FilterExpandedMap.TryGetValue(key, out var expanded))
            {
                return expanded;
            }

            return isSpecificWithNull;
        }

        private static void SetFilterExpanded(SerializedProperty property, bool expanded)
        {
            var key = (property.serializedObject.targetObject.GetInstanceID(), property.propertyPath);
            FilterExpandedMap[key] = expanded;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var filterAttr = fieldInfo?.GetCustomAttribute<KeyFilterAttribute>();
            var propIsSpecific = property.FindPropertyRelative(nameof(KeySelector.isSpecificCollection));
            var propCollection = property.FindPropertyRelative(nameof(KeySelector.specificCollection));

            bool isSpecificWithNull = propIsSpecific != null && propIsSpecific.boolValue &&
                                      (propCollection == null || propCollection.objectReferenceValue == null);

            bool showFilterRow = IsFilterExpanded(property, filterAttr != null, isSpecificWithNull);

            return showFilterRow
                ? KeySelectorDrawerStyles.RowHeight + KeySelectorDrawerStyles.RowGap + KeySelectorDrawerStyles.FilterRowHeight
                : KeySelectorDrawerStyles.RowHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EnsureStyles();
            KeysBackend.EnsureInitialized();

            EditorGUI.BeginProperty(position, label, property);

            var propIsSpecific = property.FindPropertyRelative(nameof(KeySelector.isSpecificCollection));
            var propCollection = property.FindPropertyRelative(nameof(KeySelector.specificCollection));
            var propId = property.FindPropertyRelative("id");
            var propKeyHash = propId.FindPropertyRelative(nameof(KeyId.Hash));
            var keyId = KeyId.Create(propKeyHash.intValue);

            var filterAttr = fieldInfo?.GetCustomAttribute<KeyFilterAttribute>();
            bool hasAttr = filterAttr != null;
            bool isSpecificWithNull = propIsSpecific.boolValue && propCollection.objectReferenceValue == null;
            bool showFilterRow = IsFilterExpanded(property, hasAttr, isSpecificWithNull);

            var mainRowRect = new Rect(position.x, position.y, position.width, KeySelectorDrawerStyles.RowHeight);

            Rect contentRect = mainRowRect;
            if (label != null && !string.IsNullOrEmpty(label.text))
            {
                contentRect = EditorGUI.PrefixLabel(mainRowRect, label);
            }

            int prevIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            float gearWidth = hasAttr ? 0f : KeySelectorDrawerStyles.GearButtonWidth + 2f;
            var keyPillRect = new Rect(contentRect.x, contentRect.y, Mathf.Max(40f, contentRect.width - gearWidth), contentRect.height);

            var containerFilter = propIsSpecific.boolValue
                ? propCollection.objectReferenceValue as IKeyCollectionContainer
                : null;

            var searchOptions = new KeySelectorSearchOptions
            {
                CollectionFilter = containerFilter,
                PathPrefixFilter = filterAttr?.PathPrefix,
                ContainerTypeFilter = filterAttr?.ContainerType,
                CurrentKey = keyId
            };

            DrawCompactKeyButton(
                keyPillRect,
                propKeyHash,
                keyId,
                searchOptions,
                allowFilterToggle: !hasAttr,
                onToggleFilter: () => SetFilterExpanded(property, !showFilterRow));

            if (!hasAttr)
            {
                var gearRect = new Rect(keyPillRect.xMax + 2f, contentRect.y, KeySelectorDrawerStyles.GearButtonWidth, contentRect.height);
                var prevColor = GUI.color;
                if (propIsSpecific.boolValue || showFilterRow)
                {
                    GUI.color = KeySelectorDrawerStyles.ColorGearActive;
                }

                var tooltip = propIsSpecific.boolValue && propCollection.objectReferenceValue != null
                    ? $"Filtered to: {propCollection.objectReferenceValue.name}\nClick to configure collection filter"
                    : "Configure collection filter";

                if (GUI.Button(gearRect, new GUIContent(KeySelectorDrawerStyles.IconGear, tooltip)))
                {
                    SetFilterExpanded(property, !showFilterRow);
                }

                GUI.color = prevColor;
            }

            if (showFilterRow)
            {
                var filterRowRect = new Rect(
                    contentRect.x,
                    mainRowRect.yMax + KeySelectorDrawerStyles.RowGap,
                    contentRect.width,
                    KeySelectorDrawerStyles.FilterRowHeight);

                DrawFilterRow(filterRowRect, propIsSpecific, propCollection);
            }

            EditorGUI.indentLevel = prevIndent;
            EditorGUI.EndProperty();
        }

        private static void DrawFilterRow(Rect rect, SerializedProperty propIsSpecific, SerializedProperty propCollection)
        {
            var toggleRect = new Rect(
                rect.x,
                rect.y + (rect.height - KeySelectorDrawerStyles.ToggleHeight) / 2f,
                KeySelectorDrawerStyles.ToggleWidth,
                KeySelectorDrawerStyles.ToggleHeight);

            bool isOn = propIsSpecific.boolValue;
            bool newToggle = DrawTogglePill(toggleRect, isOn);
            if (newToggle != isOn)
            {
                propIsSpecific.boolValue = newToggle;
                propIsSpecific.serializedObject.ApplyModifiedProperties();
            }

            var fieldRect = new Rect(toggleRect.xMax + 6f, rect.y, Mathf.Max(40f, rect.width - KeySelectorDrawerStyles.ToggleWidth - 6f), rect.height);

            if (propIsSpecific.boolValue)
            {
                EditorGUI.BeginChangeCheck();
                var newAsset = EditorGUI.ObjectField(fieldRect, propCollection.objectReferenceValue, typeof(IKeyCollectionContainer), true);
                if (EditorGUI.EndChangeCheck())
                {
                    propCollection.objectReferenceValue = newAsset;
                    propCollection.serializedObject.ApplyModifiedProperties();
                }
            }
            else
            {
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUI.TextField(fieldRect, KeySelectorDrawerStyles.LabelAnyCollection);
                }
            }
        }

        public static void DrawCompactKeyButton(
            Rect rect,
            SerializedProperty propKeyHash,
            KeyId keyId,
            KeySelectorSearchOptions searchOptions,
            bool allowFilterToggle = false,
            System.Action onToggleFilter = null)
        {
            EnsureStyles();

            bool isEmpty = keyId.IsEmpty;
            string fullPath = null;
            bool isValid = !isEmpty && KeyItemIndexer.TryGetFullPath(keyId, out fullPath, KeySelectorDrawerStyles.PathArrow);
            bool isMissing = !isEmpty && !isValid;

            var e = Event.current;
            bool isHovered = rect.Contains(e.mousePosition);

            EditorGUI.DrawRect(rect, isHovered ? KeySelectorDrawerStyles.ColorRowBackgroundHover : KeySelectorDrawerStyles.ColorRowBackground);
            DrawThinBorder(rect, isMissing ? KeySelectorDrawerStyles.ColorRowBorderMissing : KeySelectorDrawerStyles.ColorRowBorder);

            var iconRect = new Rect(rect.x, rect.y, KeySelectorDrawerStyles.IconColumnWidth, rect.height);
            var iconBg = isEmpty
                ? KeySelectorDrawerStyles.ColorIconBgEmpty
                : (isMissing ? KeySelectorDrawerStyles.ColorIconBgMissing : KeySelectorDrawerStyles.ColorIconBgSet);

            EditorGUI.DrawRect(iconRect, iconBg);
            EditorGUI.DrawRect(new Rect(iconRect.xMax - 1f, rect.y, 1f, rect.height), KeySelectorDrawerStyles.ColorRowBorder);

            _iconStyle.normal.textColor = isEmpty
                ? KeySelectorDrawerStyles.ColorIconFgEmpty
                : (isMissing ? KeySelectorDrawerStyles.ColorIconFgMissing : KeySelectorDrawerStyles.ColorIconFgSet);

            GUI.Label(iconRect, isEmpty || isMissing ? KeySelectorDrawerStyles.IconWarning : KeySelectorDrawerStyles.IconKey, _iconStyle);

            float clearWidth = !isEmpty ? KeySelectorDrawerStyles.ClearButtonWidth : 0f;
            var clearRect = new Rect(rect.xMax - clearWidth, rect.y, clearWidth, rect.height);
            var pathRect = new Rect(iconRect.xMax, rect.y, Mathf.Max(20f, rect.width - iconRect.width - clearWidth), rect.height);

            if (isEmpty)
            {
                GUI.Label(pathRect, KeySelectorDrawerStyles.LabelNoKeySelected, _keyPathEmptyStyle);
            }
            else if (isMissing)
            {
                GUI.Label(pathRect, $"MISSING ({keyId.Hash})", _keyPathMissingStyle);
            }
            else
            {
                GUI.Label(pathRect, fullPath, _keyPathStyle);
            }

            if (!isEmpty)
            {
                bool clearHovered = clearRect.Contains(e.mousePosition);
                if (clearHovered)
                {
                    EditorGUI.DrawRect(clearRect, new Color(
                        KeySelectorDrawerStyles.ColorIconBgMissing.r,
                        KeySelectorDrawerStyles.ColorIconBgMissing.g,
                        KeySelectorDrawerStyles.ColorIconBgMissing.b, 0.45f));
                }

                _iconStyle.normal.textColor = clearHovered
                    ? KeySelectorDrawerStyles.ColorClearHover
                    : KeySelectorDrawerStyles.ColorTextHint;

                GUI.Label(clearRect, "✕", _iconStyle);

                if (e.type == EventType.MouseDown && e.button == 0 && clearHovered)
                {
                    SetKeyHashSafe(propKeyHash.serializedObject.targetObject, propKeyHash.propertyPath, KeyId.Empty);
                    e.Use();
                    return;
                }
            }

            if (rect.Contains(e.mousePosition))
            {
                if (e.type == EventType.MouseDown && e.button == 0 && (isEmpty || !clearRect.Contains(e.mousePosition)))
                {
                    var targetObj = propKeyHash.serializedObject.targetObject;
                    var hashPropPath = propKeyHash.propertyPath;

                    searchOptions.AnchorScreenRect = GUIUtility.GUIToScreenRect(rect);
                    searchOptions.CurrentKey = keyId;

                    KeyWidgetWindowSelectorSearch.Open(newKeyId =>
                    {
                        SetKeyHashSafe(targetObj, hashPropPath, newKeyId);
                    }, searchOptions);

                    e.Use();
                }
                else if (e.type == EventType.MouseDown && e.button == 1)
                {
                    ShowContextMenu(propKeyHash, keyId, allowFilterToggle, onToggleFilter);
                    e.Use();
                }
            }
        }

        private static bool DrawTogglePill(Rect rect, bool isOn)
        {
            EditorGUI.DrawRect(rect, isOn
                ? KeySelectorDrawerStyles.ColorToggleOn
                : KeySelectorDrawerStyles.ColorToggleOff);

            float thumbSize = rect.height - 4f;
            float thumbX = isOn ? rect.xMax - thumbSize - 2f : rect.x + 2f;
            EditorGUI.DrawRect(
                new Rect(thumbX, rect.y + 2f, thumbSize, thumbSize),
                KeySelectorDrawerStyles.ColorToggleThumb);

            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == 0 && rect.Contains(e.mousePosition))
            {
                GUI.changed = true;
                e.Use();
                return !isOn;
            }

            return isOn;
        }

        private static void SetKeyHashSafe(Object targetObj, string hashPropertyPath, KeyId keyId)
        {
            if (targetObj == null || string.IsNullOrEmpty(hashPropertyPath))
            {
                return;
            }

            var so = new SerializedObject(targetObj);
            var prop = so.FindProperty(hashPropertyPath);
            if (prop != null)
            {
                prop.intValue = keyId.Hash;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(targetObj);
                GUI.changed = true;
            }
        }

        private static void DrawThinBorder(Rect rect, Color color)
        {
            const float t = 1f;
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, t), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - t, rect.width, t), color);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, t, rect.height), color);
            EditorGUI.DrawRect(new Rect(rect.xMax - t, rect.y, t, rect.height), color);
        }

        private static void ShowContextMenu(SerializedProperty propKeyHash, KeyId keyId, bool allowFilterToggle, System.Action onToggleFilter)
        {
            var menu = new GenericMenu();
            var targetObj = propKeyHash.serializedObject.targetObject;
            var hashPath = propKeyHash.propertyPath;

            if (!keyId.IsEmpty)
            {
                if (KeyItemIndexer.TryGetValue(keyId, out var tag))
                {
                    menu.AddItem(new GUIContent(KeySelectorDrawerStyles.MenuItemCopyName), false, () =>
                    {
                        EditorGUIUtility.systemCopyBuffer = tag.Value;
                    });
                }

                menu.AddItem(new GUIContent(KeySelectorDrawerStyles.MenuItemCopyHash), false, () =>
                {
                    EditorGUIUtility.systemCopyBuffer = keyId.Hash.ToString();
                    Debug.Log(string.Format(KeySelectorDrawerStyles.LogCopiedHash, keyId.Hash));
                });

                if (KeyItemIndexer.TryGetFullPath(keyId, out var path, KeySelectorDrawerStyles.PathArrow))
                {
                    menu.AddItem(new GUIContent(KeySelectorDrawerStyles.MenuItemCopyPath), false, () =>
                    {
                        EditorGUIUtility.systemCopyBuffer = path;
                        Debug.Log(string.Format(KeySelectorDrawerStyles.LogCopiedPath, path));
                    });
                }

                var codeId = KeysEditorUtility.GetGeneratedIdentifier(keyId);
                if (!string.IsNullOrEmpty(codeId))
                {
                    menu.AddItem(new GUIContent(KeySelectorDrawerStyles.MenuItemCopyCodeId), false, () =>
                    {
                        EditorGUIUtility.systemCopyBuffer = codeId;
                    });
                }

                menu.AddSeparator("");

                menu.AddItem(new GUIContent(KeySelectorDrawerStyles.MenuItemShowInProject), false, () =>
                {
                    var owner = KeyCollectionOwnerIndexer.Get(keyId);
                    var asset = owner?.GetOwner();
                    if (asset != null)
                    {
                        EditorGUIUtility.PingObject(asset);
                        Selection.activeObject = asset;
                    }
                });

                menu.AddItem(new GUIContent(KeySelectorDrawerStyles.MenuItemInfo), false, () => ShowKeyInfo(keyId));
                menu.AddSeparator("");

                menu.AddItem(new GUIContent(KeySelectorDrawerStyles.MenuItemClear), false, () =>
                    SetKeyHashSafe(targetObj, hashPath, KeyId.Empty));
            }
            else
            {
                menu.AddDisabledItem(new GUIContent(KeySelectorDrawerStyles.MenuItemNoKeySelected));
            }

            if (allowFilterToggle && onToggleFilter != null)
            {
                menu.AddSeparator("");
                menu.AddItem(new GUIContent(KeySelectorDrawerStyles.MenuItemToggleFilter), false, () => onToggleFilter());
            }

            menu.ShowAsContext();
        }

        private static void ShowKeyInfo(KeyId keyId)
        {
            var keyValue = KeyItemIndexer.GetValue(keyId);
            KeyItemIndexer.TryGetFullPath(keyId, out var path, KeySelectorDrawerStyles.PathArrow);
            EditorUtility.DisplayDialog(
                KeySelectorDrawerStyles.DialogTitleKeyInfo,
                string.Format(KeySelectorDrawerStyles.DialogMessageKeyInfo,
                    string.IsNullOrEmpty(keyValue.Value) ? "MISSING" : keyValue.Value,
                    keyId.Hash,
                    string.IsNullOrEmpty(path) ? $"MISSING ({keyId.Hash})" : path),
                KeySelectorDrawerStyles.DialogButtonOK);
        }
    }
}
