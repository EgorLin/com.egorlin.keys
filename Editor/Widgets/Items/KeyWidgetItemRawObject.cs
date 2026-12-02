using System.Collections.Generic;
using EgorLin.Keys.Backend.Indexers.Collection;
using EgorLin.Keys.Collections.Data;
using EgorLin.Keys.Editor.Widgets.Base;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Widgets.Items
{
    public static class KeyWidgetItemRawObject
    {
        private const float ValueFieldWidth = 200f;
        private static readonly GUIContent LabelValue = new("Value");
        private static readonly Dictionary<int, bool> FoldoutStates = new();

        public static KeyWidgetItemRawResult Draw<T>(
            KeyObjectEntry<T> entry,
            SerializedProperty valueSP,
            bool isRenaming = false,
            string renameBuffer = null,
            System.Action<string> onRenameBufferChanged = null,
            System.Action onRenameCancelled = null)
        {
            var textTag = entry.Key.Value;
            var isObjectType = typeof(Object).IsAssignableFrom(typeof(T));
            var isInlineLeaf = isObjectType || (valueSP != null && !valueSP.hasVisibleChildren);
            var isDuplicate = KeyCollectionOwnerIndexer.IsDuplicate(entry.Key.Id);

            var prevBg = GUI.backgroundColor;
            if (isDuplicate)
            {
                GUI.backgroundColor = new Color(1f, 0.55f, 0.55f);
            }

            if (isInlineLeaf)
            {
                EditorGUILayout.BeginHorizontal();
                GUI.backgroundColor = prevBg;

                var isRemoveClicked = KeyWidgetRemoveButton.Draw();
                var isRenameClicked = KeyWidgetItemRenameButton.Draw();
                DrawCopyButton(entry.Key);

                bool isRenameCommitted = false;
                string committedName = null;

                if (isRenaming)
                {
                    DrawInlineRenameField(textTag, renameBuffer, onRenameBufferChanged, onRenameCancelled, ref isRenameCommitted, ref committedName);
                }
                else
                {
                    KeyWidgetItemTag.Draw(textTag);
                    GUILayout.FlexibleSpace();
                }

                KeyWidgetItemHash.Draw(entry.Key.Id.Hash);

                var valueRect = EditorGUILayout.GetControlRect(
                    GUILayout.Width(ValueFieldWidth),
                    GUILayout.Height(EditorGUIUtility.singleLineHeight));

                if (valueSP != null)
                {
                    EditorGUI.PropertyField(valueRect, valueSP, GUIContent.none);
                }

                EditorGUILayout.EndHorizontal();

                return new KeyWidgetItemRawResult(isRemoveClicked, isRenameClicked, isRenameCommitted, committedName);
            }
            else
            {
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                GUI.backgroundColor = prevBg;

                EditorGUILayout.BeginHorizontal();

                var isRemoveClicked = KeyWidgetRemoveButton.Draw();
                var isRenameClicked = KeyWidgetItemRenameButton.Draw();
                DrawCopyButton(entry.Key);

                bool isRenameCommitted = false;
                string committedName = null;

                if (isRenaming)
                {
                    DrawInlineRenameField(textTag, renameBuffer, onRenameBufferChanged, onRenameCancelled, ref isRenameCommitted, ref committedName);
                }
                else
                {
                    KeyWidgetItemTag.Draw(textTag);
                    GUILayout.FlexibleSpace();
                }

                KeyWidgetItemHash.Draw(entry.Key.Id.Hash);

                EditorGUILayout.EndHorizontal();

                if (valueSP != null)
                {
                    DrawValueFoldout(entry.Key.Id.Hash, valueSP);
                }

                EditorGUILayout.EndVertical();

                return new KeyWidgetItemRawResult(isRemoveClicked, isRenameClicked, isRenameCommitted, committedName);
            }
        }

        private static void DrawInlineRenameField(
            string textTag,
            string renameBuffer,
            System.Action<string> onRenameBufferChanged,
            System.Action onRenameCancelled,
            ref bool isRenameCommitted,
            ref string committedName)
        {
            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                onRenameCancelled?.Invoke();
                e.Use();
            }
            else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
            {
                isRenameCommitted = true;
                committedName = renameBuffer;
                e.Use();
            }

            var next = EditorGUILayout.TextField(renameBuffer ?? textTag, GUILayout.ExpandWidth(true), GUILayout.MinWidth(80));
            if (next != renameBuffer)
            {
                onRenameBufferChanged?.Invoke(next);
            }

            if (GUILayout.Button("✓", GUILayout.Width(24)))
            {
                isRenameCommitted = true;
                committedName = next;
            }

            if (GUILayout.Button("✕", GUILayout.Width(24)))
            {
                onRenameCancelled?.Invoke();
            }
        }

        private static void DrawValueFoldout(int id, SerializedProperty valueSP)
        {
            if (!valueSP.hasVisibleChildren)
            {
                EditorGUILayout.PropertyField(valueSP, LabelValue);
                return;
            }

            FoldoutStates.TryGetValue(id, out var expanded);
            expanded = EditorGUILayout.Foldout(expanded, LabelValue, true);
            FoldoutStates[id] = expanded;

            if (!expanded)
            {
                return;
            }

            EditorGUI.indentLevel++;

            var child = valueSP.Copy();
            var end = valueSP.GetEndProperty();
            var enterChildren = true;

            while (child.NextVisible(enterChildren) && !SerializedProperty.EqualContents(child, end))
            {
                EditorGUILayout.PropertyField(child, true);
                enterChildren = false;
            }

            EditorGUI.indentLevel--;
        }

        private static void DrawCopyButton(Tags.Data.KeyTag tag)
        {
            var rect = GUILayoutUtility.GetRect(new GUIContent("📋", "Left-click: Copy name | Right-click: Copy Hash / Code"), GUI.skin.button, GUILayout.Width(25));
            var e = Event.current;

            if (e.type == EventType.MouseDown && e.button == 1 && rect.Contains(e.mousePosition))
            {
                KeyWidgetItemRaw.ShowCopyMenu(tag);
                e.Use();
                return;
            }

            if (GUI.Button(rect, new GUIContent("📋", "Left-click: Copy name | Right-click: Copy Hash / Code")))
            {
                EditorGUIUtility.systemCopyBuffer = tag.Value;
                Debug.Log(string.Format(KeyWidgetItemCopyButton.TextDebug, tag.Value));
            }
        }
    }
}
