using System;
using System.Collections.Generic;
using EgorLin.Keys.Backend;
using EgorLin.Keys.Backend.Indexers.Collection;
using EgorLin.Keys.Base.Commands;
using EgorLin.Keys.Collections.Data;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Owners;
using EgorLin.Keys.Tags.Data;
using EgorLin.Keys.Utils;
using UnityEditor;
using UnityEditor.Search;
using UnityEngine;
using UnityEngine.Pool;

namespace EgorLin.Keys.Editor.Widgets.Windows
{
	public struct KeySelectorSearchOptions
	{
		public IKeyCollectionContainer CollectionFilter;
		public string PathPrefixFilter;
		public Type ContainerTypeFilter;
		public KeyId CurrentKey;
		public HashSet<int> UsedKeyIds;
		public Rect? AnchorScreenRect;
	}

	public class KeyWidgetWindowSelectorSearch : EditorWindow
	{
		private const string SessionRecentKey = "EgorLin.Keys.RecentKeyIds";

		private string _search = "";
		private Vector2 _scroll;
		private readonly List<FlatEntry> _allEntries = new();
		private readonly List<FlatEntry> _filteredEntries = new();
		private readonly List<FlatEntry> _recentEntries = new();

		private Action<KeyId> _onSelected;
		private KeySelectorSearchOptions _options;
		private bool _needsFocus;
		private int _highlightIndex = -1;
		private float _scrollViewportHeight = 300f;
		private bool _scrollToHighlight;

		// Cached styles
		private GUIStyle _titleStyle;
		private GUIStyle _groupHeaderStyle;
		private GUIStyle _iconStyle;
		private GUIStyle _entryNameStyle;
		private GUIStyle _pathStyle;
		private GUIStyle _hashStyle;
		private GUIStyle _usedBadgeStyle;

		private struct FlatEntry
		{
			public KeyTag Tag;
			public string FullPath;
			public string SearchCandidate;
			public string DisplayPath;
			public IKeyCollectionOwner Owner;
			public long Score;
			public bool IsUsed;
		}

		public static void Open(Action<KeyId> onSelected, IKeyCollectionContainer collectionFilter = null)
		{
			Open(onSelected, new KeySelectorSearchOptions
			{
				CollectionFilter = collectionFilter
			});
		}

		public static void Open(Action<KeyId> onSelected, KeySelectorSearchOptions options)
		{
			KeysBackend.EnsureInitialized();

			var window = CreateInstance<KeyWidgetWindowSelectorSearch>();
			window.titleContent = new GUIContent(KeyWidgetWindowSelectorSearchStyles.WindowTitle);
			window._onSelected = onSelected;
			window._options = options;
			window._needsFocus = true;
			window.wantsMouseMove = true;

			window.RebuildSourceEntries();
			window.FilterResults();

			if (options.AnchorScreenRect.HasValue)
			{
				var anchor = options.AnchorScreenRect.Value;
				var width = Mathf.Clamp(anchor.width, 320f, KeyWidgetWindowSelectorSearchStyles.DropDownMaxWidth);
				window.ShowAsDropDown(anchor, new Vector2(width, KeyWidgetWindowSelectorSearchStyles.WindowHeight));
			}
			else
			{
				window.position = new Rect(
					Mathf.Max(40f, Screen.width / 2f - KeyWidgetWindowSelectorSearchStyles.WindowWidth / 2f),
					Mathf.Max(40f, Screen.height / 2f - KeyWidgetWindowSelectorSearchStyles.WindowHeight / 2f),
					KeyWidgetWindowSelectorSearchStyles.WindowWidth,
					KeyWidgetWindowSelectorSearchStyles.WindowHeight);
				window.ShowUtility();
			}
		}

		private void EnsureStyles()
		{
			if (_titleStyle != null)
			{
				return;
			}

			_titleStyle = KeyWidgetWindowSelectorSearchStyles.CreateTitleStyle();
			_groupHeaderStyle = KeyWidgetWindowSelectorSearchStyles.CreateGroupHeaderStyle();
			_iconStyle = KeyWidgetWindowSelectorSearchStyles.CreateIconStyle();
			_entryNameStyle = KeyWidgetWindowSelectorSearchStyles.CreateEntryNameStyle();
			_pathStyle = KeyWidgetWindowSelectorSearchStyles.CreatePathStyle();
			_hashStyle = KeyWidgetWindowSelectorSearchStyles.CreateHashStyle();
			_usedBadgeStyle = KeyWidgetWindowSelectorSearchStyles.CreateUsedBadgeStyle();
		}

		private void OnGUI()
		{
			EnsureStyles();

			if (HandleKeyboard())
			{
				return;
			}

			DrawHeader();
			DrawSearch();

			EditorGUILayout.Space(KeyWidgetWindowSelectorSearchStyles.SpaceAfterSearchBar);

			DrawResults();
			DrawQuickCreateFooter();
		}

		private bool HandleKeyboard()
		{
			var e = Event.current;
			if (e.type != EventType.KeyDown)
			{
				return false;
			}

			if (e.keyCode == KeyCode.Escape)
			{
				Close();
				e.Use();
				return true;
			}

			if (_filteredEntries.Count == 0)
			{
				return false;
			}

			if (e.keyCode == KeyCode.DownArrow)
			{
				_highlightIndex = (_highlightIndex + 1) % _filteredEntries.Count;
				_scrollToHighlight = true;
				e.Use();
				Repaint();
				return false;
			}

			if (e.keyCode == KeyCode.UpArrow)
			{
				_highlightIndex = _highlightIndex <= 0 ? _filteredEntries.Count - 1 : _highlightIndex - 1;
				_scrollToHighlight = true;
				e.Use();
				Repaint();
				return false;
			}

			if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
			{
				int pick = _highlightIndex >= 0 && _highlightIndex < _filteredEntries.Count ? _highlightIndex : 0;
				SelectKey(_filteredEntries[pick].Tag);
				e.Use();
				return true;
			}

			return false;
		}

		private void DrawHeader()
		{
			EditorGUILayout.BeginVertical(EditorStyles.helpBox);
			EditorGUILayout.LabelField(
				KeyWidgetWindowSelectorSearchStyles.WindowTitle,
				_titleStyle,
				GUILayout.Height(KeyWidgetWindowSelectorSearchStyles.TitleHeight));
			EditorGUILayout.EndVertical();
			EditorGUILayout.Space(KeyWidgetWindowSelectorSearchStyles.SpaceAfterHeader);
		}

		private void DrawSearch()
		{
			EditorGUILayout.BeginHorizontal();

			GUILayout.Label(
				KeyWidgetWindowSelectorSearchStyles.IconSearch,
				GUILayout.Width(KeyWidgetWindowSelectorSearchStyles.SearchIconWidth));

			DrawSearchField();
			DrawClearButton();

			EditorGUILayout.EndHorizontal();

			if (_needsFocus && Event.current.type == EventType.Repaint)
			{
				EditorGUI.FocusTextInControl(KeyWidgetWindowSelectorSearchStyles.ControlNameSearchField);
				_needsFocus = false;
			}

			EditorGUILayout.Space(KeyWidgetWindowSelectorSearchStyles.SpaceAfterSearch);
		}

		private void DrawSearchField()
		{
			EditorGUI.BeginChangeCheck();
			GUI.SetNextControlName(KeyWidgetWindowSelectorSearchStyles.ControlNameSearchField);

			var searchStyle = GUI.skin.FindStyle(KeyWidgetWindowSelectorSearchStyles.StyleNameToolbarSearch)
				?? EditorStyles.textField;
			_search = EditorGUILayout.TextField(_search, searchStyle);

			if (EditorGUI.EndChangeCheck())
			{
				FilterResults();
			}
		}

		private void DrawClearButton()
		{
			if (!string.IsNullOrEmpty(_search) && GUILayout.Button(
				    KeyWidgetWindowSelectorSearchStyles.LabelSearchClear,
				    GUILayout.Width(KeyWidgetWindowSelectorSearchStyles.SearchClearButtonWidth)))
			{
				_search = "";
				FilterResults();
				GUI.FocusControl(KeyWidgetWindowSelectorSearchStyles.ControlNameSearchField);
			}
		}

		private void DrawResults()
		{
			var label = KeyWidgetWindowSelectorSearchStyles.GetResultsLabel(_search, _filteredEntries.Count);
			EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

			var listRect = EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.ExpandHeight(true));
			if (Event.current.type == EventType.Repaint && listRect.height > 20f)
			{
				_scrollViewportHeight = listRect.height;
			}

			_scroll = EditorGUILayout.BeginScrollView(_scroll);

			if (_filteredEntries.Count == 0)
			{
				var message = KeyWidgetWindowSelectorSearchStyles.GetNoResultsMessage(_search);
				EditorGUILayout.HelpBox(message, MessageType.Info);
			}
			else if (string.IsNullOrEmpty(_search))
			{
				DrawUngroupedWithRecentAndGroups();
			}
			else
			{
				DrawVirtualizedFlatResults();
			}

			EditorGUILayout.EndScrollView();
			EditorGUILayout.EndVertical();

			if (Event.current.type == EventType.MouseMove)
			{
				Repaint();
			}
		}

		private void DrawUngroupedWithRecentAndGroups()
		{
			if (_recentEntries.Count > 0)
			{
				EditorGUILayout.LabelField(KeyWidgetWindowSelectorSearchStyles.LabelRecentKeys, _groupHeaderStyle);
				for (int i = 0; i < _recentEntries.Count; i++)
				{
					DrawKeyEntry(_recentEntries[i], isRecent: true, isHighlighted: false);
					GUILayout.Space(KeyWidgetWindowSelectorSearchStyles.SpaceBetweenEntries);
				}

				EditorGUILayout.Space(KeyWidgetWindowSelectorSearchStyles.SpaceBetweenGroups);
			}

			string lastGroup = null;
			for (int i = 0; i < _filteredEntries.Count; i++)
			{
				var entry = _filteredEntries[i];
				if (!string.Equals(lastGroup, entry.DisplayPath, StringComparison.Ordinal))
				{
					if (lastGroup != null)
					{
						EditorGUILayout.Space(KeyWidgetWindowSelectorSearchStyles.SpaceBetweenGroups);
					}

					lastGroup = entry.DisplayPath;
					var headerLabel = string.Format(
						KeyWidgetWindowSelectorSearchStyles.LabelGroupHeaderFormat,
						string.IsNullOrEmpty(lastGroup) ? "Root" : lastGroup);
					EditorGUILayout.LabelField(headerLabel, _groupHeaderStyle);
				}

				DrawKeyEntry(entry, isRecent: false, isHighlighted: i == _highlightIndex);
				GUILayout.Space(KeyWidgetWindowSelectorSearchStyles.SpaceBetweenEntries);
			}
		}

		private void DrawVirtualizedFlatResults()
		{
			float rowStep = KeyWidgetWindowSelectorSearchStyles.EntryHeight + KeyWidgetWindowSelectorSearchStyles.SpaceBetweenEntries;
			int total = _filteredEntries.Count;

			if (_scrollToHighlight && _highlightIndex >= 0 && _highlightIndex < total)
			{
				float targetY = _highlightIndex * rowStep;
				if (targetY < _scroll.y)
				{
					_scroll.y = targetY;
				}
				else if (targetY + rowStep > _scroll.y + _scrollViewportHeight)
				{
					_scroll.y = Mathf.Max(0f, targetY + rowStep - _scrollViewportHeight);
				}
				_scrollToHighlight = false;
			}

			int firstVisible = Mathf.Max(0, Mathf.FloorToInt(_scroll.y / rowStep) - 1);
			int visibleCount = Mathf.CeilToInt(_scrollViewportHeight / rowStep) + 3;
			int lastVisible = Mathf.Min(total - 1, firstVisible + visibleCount);

			if (firstVisible > 0)
			{
				GUILayout.Space(firstVisible * rowStep);
			}

			for (int i = firstVisible; i <= lastVisible; i++)
			{
				DrawKeyEntry(_filteredEntries[i], isRecent: false, isHighlighted: i == _highlightIndex);
				GUILayout.Space(KeyWidgetWindowSelectorSearchStyles.SpaceBetweenEntries);
			}

			int remaining = total - 1 - lastVisible;
			if (remaining > 0)
			{
				GUILayout.Space(remaining * rowStep);
			}
		}

		private void DrawKeyEntry(FlatEntry entry, bool isRecent, bool isHighlighted)
		{
			var rect = EditorGUILayout.GetControlRect(false, KeyWidgetWindowSelectorSearchStyles.EntryHeight);
			var isHovered = rect.Contains(Event.current.mousePosition);
			var isSelected = !_options.CurrentKey.IsEmpty && entry.Tag.Id == _options.CurrentKey;

			var bgColor = KeyWidgetWindowSelectorSearchStyles.GetBackgroundColor(isRecent, isHovered, isHighlighted, isSelected);
			EditorGUI.DrawRect(rect, bgColor);

			var leftBorderColor = isSelected ? new Color(0.3f, 0.7f, 1f) : Color.gray;
			EditorGUI.DrawRect(new Rect(rect.x, rect.y, KeyWidgetWindowSelectorSearchStyles.EntryLeftBorderWidth, rect.height), leftBorderColor);

			var iconRect = new Rect(
				rect.x + KeyWidgetWindowSelectorSearchStyles.EntryIconPadding,
				rect.y + (rect.height - KeyWidgetWindowSelectorSearchStyles.EntryIconSize) / 2f,
				KeyWidgetWindowSelectorSearchStyles.EntryIconSize,
				KeyWidgetWindowSelectorSearchStyles.EntryIconSize);

			var icon = isRecent ? KeyWidgetWindowSelectorSearchStyles.IconRecent : KeyWidgetWindowSelectorSearchStyles.IconKey;
			GUI.Label(iconRect, icon, _iconStyle);

			float textX = iconRect.xMax + KeyWidgetWindowSelectorSearchStyles.IconTextGap;
			float textW = Mathf.Max(40f, rect.width - (textX - rect.x) - KeyWidgetWindowSelectorSearchStyles.EntryHashOffset);

			var prevColor = GUI.color;
			if (entry.IsUsed && !isSelected)
			{
				GUI.color = new Color(1f, 1f, 1f, 0.5f);
			}

			GUI.Label(new Rect(textX, rect.y + 4f, textW, 16f), entry.Tag.Value, _entryNameStyle);
			GUI.Label(new Rect(textX, rect.y + 20f, textW, 14f), entry.DisplayPath, _pathStyle);

			GUI.color = prevColor;

			if (entry.IsUsed && !isSelected)
			{
				GUI.Label(
					new Rect(rect.xMax - KeyWidgetWindowSelectorSearchStyles.EntryHashOffset, rect.y + 4f, KeyWidgetWindowSelectorSearchStyles.EntryHashWidth, 14f),
					"Used",
					_usedBadgeStyle);
			}

			var hashLabel = string.Format(KeyWidgetWindowSelectorSearchStyles.LabelHashFormat, entry.Tag.Id.ToString());
			GUI.Label(
				new Rect(rect.xMax - KeyWidgetWindowSelectorSearchStyles.EntryHashOffset, rect.yMax - 16f, KeyWidgetWindowSelectorSearchStyles.EntryHashWidth, 14f),
				hashLabel,
				_hashStyle);

			if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
			{
				SelectKey(entry.Tag);
			}
		}

		private void DrawQuickCreateFooter()
		{
			if (_options.CollectionFilter == null || string.IsNullOrWhiteSpace(_search))
			{
				return;
			}

			var trimmed = KeyTagUtils.Format(_search.Trim());
			if (string.IsNullOrEmpty(trimmed))
			{
				return;
			}

			IKeyCollectionOwner singleOwner = null;
			int ownerCount = 0;
			foreach (var col in _options.CollectionFilter.GetCollections())
			{
				singleOwner = col;
				ownerCount++;
			}

			if (ownerCount != 1 || singleOwner == null)
			{
				return;
			}

			// Check if exact name already exists in this collection
			foreach (var existing in singleOwner.GetAllKeys())
			{
				if (string.Equals(existing.Value, trimmed, StringComparison.Ordinal))
				{
					return;
				}
			}

			var prevBg = GUI.backgroundColor;
			GUI.backgroundColor = KeyWidgetWindowSelectorSearchStyles.ColorQuickCreate;

			if (GUILayout.Button($"+ Quick Create \"{trimmed}\"", GUILayout.Height(26f)))
			{
				var newTag = KeyTag.Create(trimmed);
				var unityOwner = singleOwner.GetOwner();

				if (unityOwner != null)
				{
					Undo.RecordObject(unityOwner, "Quick Create Key");
				}

				if (singleOwner is KeyCollection kc)
				{
					kc.Keys.Add(newTag);
					kc.InvalidateCache();
				}
				else
				{
					var addMethod = singleOwner.GetType().GetMethod("AddEntry");
					if (addMethod != null)
					{
						addMethod.Invoke(singleOwner, new object[] { trimmed });
						// Retrieve the newly created tag
						foreach (var k in singleOwner.GetAllKeys())
						{
							if (string.Equals(k.Value, trimmed, StringComparison.Ordinal))
							{
								newTag = k;
							}
						}
					}
					else
					{
						GUI.backgroundColor = prevBg;
						return;
					}
				}

				if (unityOwner != null)
				{
					CommandKeyCollectionSaveAsset.Execute(unityOwner);
				}

				KeysBackend.RebuildCollection(singleOwner);
				SelectKey(newTag);
			}

			GUI.backgroundColor = prevBg;
		}

		private void SelectKey(KeyTag item)
		{
			RecordRecentKey(item.Id);
			_onSelected?.Invoke(item.Id);
			Close();
		}

		private void RebuildSourceEntries()
		{
			_allEntries.Clear();

			using (ListPool<IKeyCollectionOwner>.Get(out var owners))
			{
				if (_options.CollectionFilter != null)
				{
					foreach (var col in _options.CollectionFilter.GetCollections())
					{
						if (col != null)
						{
							owners.Add(col);
						}
					}
				}
				else
				{
					var allOwners = KeyCollectionOwnerIndexer.GetAllAssets();
					for (int i = 0; i < allOwners.Count; i++)
					{
						var col = allOwners[i];
						if (col == null)
						{
							continue;
						}

						if (_options.ContainerTypeFilter != null)
						{
							var unityOwner = col.GetOwner();
							if (unityOwner == null || !_options.ContainerTypeFilter.IsAssignableFrom(unityOwner.GetType()))
							{
								continue;
							}
						}

						owners.Add(col);
					}
				}

				for (int i = 0; i < owners.Count; i++)
				{
					var owner = owners[i];
					var displayPath = BuildPathString(owner, " / ");
					var slashPath = BuildPathString(owner, "/");

					if (!string.IsNullOrEmpty(_options.PathPrefixFilter))
					{
						if (!slashPath.StartsWith(_options.PathPrefixFilter, StringComparison.OrdinalIgnoreCase))
						{
							continue;
						}
					}

					foreach (var keyTag in owner.GetAllKeys())
					{
						if (keyTag.IsEmpty())
						{
							continue;
						}

						_allEntries.Add(new FlatEntry
						{
							Tag = keyTag,
							Owner = owner,
							DisplayPath = displayPath,
							FullPath = string.IsNullOrEmpty(displayPath) ? keyTag.Value : $"{displayPath} / {keyTag.Value}",
							SearchCandidate = string.IsNullOrEmpty(slashPath) ? keyTag.Value : $"{slashPath}/{keyTag.Value}",
							IsUsed = _options.UsedKeyIds != null && _options.UsedKeyIds.Contains(keyTag.Id)
						});
					}
				}
			}

			RebuildRecentEntries();
		}

		private void RebuildRecentEntries()
		{
			_recentEntries.Clear();
			var raw = SessionState.GetString(SessionRecentKey, string.Empty);
			if (string.IsNullOrEmpty(raw))
			{
				return;
			}

			var parts = raw.Split(',');
			for (int p = 0; p < parts.Length; p++)
			{
				if (!int.TryParse(parts[p], out var hash))
				{
					continue;
				}

				for (int i = 0; i < _allEntries.Count; i++)
				{
					if (_allEntries[i].Tag.Id.Hash == hash)
					{
						_recentEntries.Add(_allEntries[i]);
						break;
					}
				}
			}
		}

		private static void RecordRecentKey(KeyId keyId)
		{
			if (keyId.IsEmpty)
			{
				return;
			}

			var raw = SessionState.GetString(SessionRecentKey, string.Empty);
			var list = new List<int> { keyId.Hash };

			if (!string.IsNullOrEmpty(raw))
			{
				var parts = raw.Split(',');
				for (int i = 0; i < parts.Length && list.Count < KeyWidgetWindowSelectorSearchStyles.RecentKeysMaxCount; i++)
				{
					if (int.TryParse(parts[i], out var h) && h != keyId.Hash)
					{
						list.Add(h);
					}
				}
			}

			SessionState.SetString(SessionRecentKey, string.Join(",", list));
		}

		private void FilterResults()
		{
			_filteredEntries.Clear();
			_scroll.y = 0f;

			if (string.IsNullOrEmpty(_search))
			{
				_filteredEntries.AddRange(_allEntries);
				_highlightIndex = -1;
				return;
			}

			var query = KeyTagUtils.Format(_search.Trim());

			for (int i = 0; i < _allEntries.Count; i++)
			{
				var entry = _allEntries[i];
				long score = 0;
				if (FuzzySearch.FuzzyMatch(query, entry.SearchCandidate, ref score))
				{
					entry.Score = score;
					_filteredEntries.Add(entry);
				}
			}

			_filteredEntries.Sort((a, b) =>
			{
				int cmp = b.Score.CompareTo(a.Score);
				return cmp != 0 ? cmp : string.CompareOrdinal(a.Tag.Value, b.Tag.Value);
			});

			_highlightIndex = _filteredEntries.Count > 0 ? 0 : -1;
		}

		private static string BuildPathString(IKeyCollectionOwner owner, string separator)
		{
			var parts = new List<string>();
			foreach (var node in owner.GetAllPaths())
			{
				if (!node.IsEmpty() && !string.IsNullOrEmpty(node.Value))
				{
					parts.Add(node.Value);
				}
			}

			return string.Join(separator, parts);
		}
	}
}
