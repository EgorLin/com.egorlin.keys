using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Search;
using UnityEngine;

namespace EgorLin.Keys.Editor.Widgets.Windows
{
    public class KeyWidgetWindowAddTag : EditorWindow
    {
        private bool _arePassedTagsLocked;
        private bool _needsFocus;
        private string _search = "";
        private Vector2 _scroll;
        private readonly List<string> _results = new();
        private Action<string> _onSelected;
        private List<string> _passedTags = new();
        private Action _onClose;

        private GUIStyle _headerStyle;
        private GUIStyle _tagButtonStyle;

        public static void Open(List<string> passedTags, bool areTagsLocked, Action<string> onSelected, Action onClose = null)
        {
            var window = CreateInstance<KeyWidgetWindowAddTag>();
            window._arePassedTagsLocked = areTagsLocked;
            window._needsFocus = true;

            window.titleContent = new GUIContent(KeyWidgetWindowAddStyles.WindowTitle);
            window.position = new Rect(Screen.width / 2f, Screen.height / 2f,
                KeyWidgetWindowAddStyles.WindowWidth, KeyWidgetWindowAddStyles.WindowHeight);
            window._onSelected = onSelected;
            window._onClose = onClose;

            window._passedTags = passedTags ?? new List<string>();

            window.RefreshResults();
            window.ShowUtility();
        }

        private void OnDestroy()
        {
            _onClose?.Invoke();
        }

        private void OnGUI()
        {
            _headerStyle ??= KeyWidgetWindowAddStyles.GetHeaderStyle();
            _tagButtonStyle ??= KeyWidgetWindowAddStyles.GetTagButtonStyle();

            var e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                Close();
                e.Use();
                return;
            }

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            DrawHeader();
            DrawSearch();

            EditorGUILayout.Space(KeyWidgetWindowAddStyles.SpaceAfterSearch);

            var trimmed = _search.Trim();
            if (!string.IsNullOrEmpty(trimmed))
            {
                if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
                {
                    if (!(_arePassedTagsLocked && HasInPassedTags(trimmed, _passedTags)))
                    {
                        SelectTag(trimmed);
                        e.Use();
                        return;
                    }
                }

                DrawCreateNew(trimmed);
                EditorGUILayout.Space(KeyWidgetWindowAddStyles.SpaceAfterCreateNew);
            }

            DrawResults(trimmed);

            EditorGUILayout.EndVertical();
        }

        private void DrawHeader()
        {
            EditorGUILayout.LabelField(KeyWidgetWindowAddStyles.LabelHeader, _headerStyle);
        }

        private void DrawSearch()
        {
            EditorGUI.BeginChangeCheck();

            GUI.SetNextControlName(KeyWidgetWindowAddStyles.ControlNameSearchField);

            var searchFieldStyle = GUI.skin.FindStyle(KeyWidgetWindowAddStyles.StyleNameToolbarSearch)
                ?? EditorStyles.textField;
            _search = EditorGUILayout.TextField(_search, searchFieldStyle);
            _search = _search.ToLowerInvariant();

            if (EditorGUI.EndChangeCheck())
            {
                RefreshResults();
            }

            if (_needsFocus && Event.current.type == EventType.Repaint)
            {
                EditorGUI.FocusTextInControl(KeyWidgetWindowAddStyles.ControlNameSearchField);
                _needsFocus = false;
            }
        }

        private void DrawResults(string trimmedSearch)
        {
            var resultsLabel = KeyWidgetWindowAddStyles.GetResultsLabel(_arePassedTagsLocked, _results.Count);
            EditorGUILayout.LabelField(resultsLabel, EditorStyles.boldLabel);

            _scroll = EditorGUILayout.BeginScrollView(_scroll,
                KeyWidgetWindowAddStyles.LayoutOptionScrollMaxHeight);

            var isSearchEmpty = string.IsNullOrEmpty(trimmedSearch);
            int shownCount = 0;

            foreach (var tag in _results)
            {
                if (isSearchEmpty || FuzzySearch.FuzzyMatch(trimmedSearch, tag))
                {
                    shownCount++;
                    if (DrawTagButton(tag))
                    {
                        EditorGUILayout.EndScrollView();
                        return;
                    }
                }
            }

            if (shownCount == 0 && !isSearchEmpty)
            {
                var message = string.Format(KeyWidgetWindowAddStyles.MessageNoResults, trimmedSearch);
                EditorGUILayout.HelpBox(message, MessageType.Info);
            }

            EditorGUILayout.EndScrollView();
        }

        private bool DrawTagButton(string tag)
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            var icon = KeyWidgetWindowAddStyles.IconTag;

            if (KeyWidgetWindowAddStyles.DrawTagButton(icon, tag, _arePassedTagsLocked, _tagButtonStyle))
            {
                SelectTag(tag);
                EditorGUILayout.EndHorizontal();
                return true;
            }

            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            return false;
        }

        private static bool HasInPassedTags(string checkValue, List<string> passedValues)
        {
            for (int i = 0; i < passedValues.Count; i++)
            {
                if (string.Equals(checkValue, passedValues[i], StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private void DrawCreateNew(string trimmedSearch)
        {
            if (HasInPassedTags(trimmedSearch, _passedTags))
            {
                if (_arePassedTagsLocked)
                {
                    DrawLockedExistingButton(trimmedSearch);
                }
                else
                {
                    DrawUseExistingButton(trimmedSearch);
                }
            }
            else
            {
                DrawCreateNewButton(trimmedSearch);
            }
        }

        private void DrawLockedExistingButton(string existingTag)
        {
            var label = string.Format(KeyWidgetWindowAddStyles.LabelLockedTag, existingTag);
            KeyWidgetWindowAddStyles.DrawColoredButton(label, KeyWidgetWindowAddStyles.ColorLockedTagButton,
                KeyWidgetWindowAddStyles.LayoutOptionCreateButtonHeight);
        }

        private void DrawUseExistingButton(string existingTag)
        {
            var label = string.Format(KeyWidgetWindowAddStyles.LabelUseExistingTag, existingTag);
            if (KeyWidgetWindowAddStyles.DrawColoredButton(label, KeyWidgetWindowAddStyles.ColorExistingTagButton,
                KeyWidgetWindowAddStyles.LayoutOptionCreateButtonHeight))
            {
                SelectTag(existingTag);
            }
        }

        private void DrawCreateNewButton(string newTag)
        {
            var label = string.Format(KeyWidgetWindowAddStyles.LabelCreateNewTag, newTag);
            if (KeyWidgetWindowAddStyles.DrawColoredButton(label,
                KeyWidgetWindowAddStyles.ColorCreateNewButton,
                KeyWidgetWindowAddStyles.LayoutOptionCreateButtonHeight))
            {
                SelectTag(newTag);
            }
        }

        private void SelectTag(string tag)
        {
            _onSelected?.Invoke(tag);
            Close();
        }

        private void RefreshResults()
        {
            _results.Clear();
            foreach (var keyTag in _passedTags)
            {
                _results.Add(keyTag);
            }
        }
    }
}
