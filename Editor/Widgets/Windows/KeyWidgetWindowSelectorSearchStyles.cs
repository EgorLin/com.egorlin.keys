using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Widgets.Windows
{
	public static class KeyWidgetWindowSelectorSearchStyles
	{
		// Window configuration
		public const float WindowWidth = 420f;
		public const float WindowHeight = 460f;
		public const float DropDownMaxWidth = 460f;
		public const string WindowTitle = "🔑 Select Key";

		// Layout constants
		public const float EntryHeight = 38f;
		public const float EntryLeftBorderWidth = 3f;
		public const float EntryIconSize = 16f;
		public const float EntryIconPadding = 8f;
		public const float EntryHashWidth = 88f;
		public const float IconTextGap = 6f;
		public const float EntryHashOffset = 94f;
		public const float TitleHeight = 24f;
		public const float SearchIconWidth = 20f;
		public const float SearchClearButtonWidth = 20f;

		// Spacing
		public const float SpaceAfterHeader = 2f;
		public const float SpaceAfterSearch = 3f;
		public const float SpaceAfterSearchBar = 4f;
		public const float SpaceBetweenEntries = 2f;
		public const float SpaceBetweenGroups = 6f;

		// Colors
		public static readonly Color ColorBackgroundRecent = new(0.25f, 0.45f, 0.65f, 0.22f);
		public static readonly Color ColorBackgroundNormal = new(0.2f, 0.2f, 0.2f, 0.22f);
		public static readonly Color ColorBackgroundSelected = new(0.25f, 0.55f, 0.85f, 0.35f);
		public static readonly Color ColorBackgroundHighlight = new(0.35f, 0.55f, 0.85f, 0.28f);
		public static readonly Color ColorGroupHeader = new(0.6f, 0.8f, 1f);
		public static readonly Color ColorPathText = new(0.62f, 0.62f, 0.62f);
		public static readonly Color ColorHashText = new(0.52f, 0.52f, 0.52f);
		public static readonly Color ColorUsedText = new(0.85f, 0.7f, 0.35f);
		public static readonly Color ColorQuickCreate = new(0.35f, 0.75f, 0.4f);
		public const float AlphaHoverIncrease = 0.16f;

		// Text constants
		public const string IconSearch = "🔍";
		public const string IconRecent = "🕐";
		public const string IconKey = "🔑";
		public const string LabelSearchClear = "×";
		public const string LabelRecentKeys = "🕐 Recently Used";
		public const string LabelAllKeys = "All Keys ({0})";
		public const string LabelSearchResults = "Search Results ({0})";
		public const string LabelHashFormat = "#{0}";
		public const string LabelGroupHeaderFormat = "📁 {0}";

		// Messages
		public const string MessageNoKeysFound = "No keys found matching the active filter.";
		public const string MessageNoMatchFormat = "No keys match '{0}'";

		// Control names
		public const string ControlNameSearchField = "KeySelectorSearchField";
		public const string StyleNameToolbarSearch = "ToolbarSearchTextField";

		// Recent
		public const int RecentKeysMaxCount = 5;

		// Style factories
		public static GUIStyle CreateTitleStyle() => new(EditorStyles.boldLabel)
		{
			fontSize = 13,
			alignment = TextAnchor.MiddleCenter
		};

		public static GUIStyle CreateGroupHeaderStyle() => new(EditorStyles.boldLabel)
		{
			fontSize = 11,
			normal = { textColor = ColorGroupHeader }
		};

		public static GUIStyle CreateIconStyle(int fontSize = 13) => new(EditorStyles.label)
		{
			fontSize = fontSize,
			alignment = TextAnchor.MiddleCenter
		};

		public static GUIStyle CreateEntryNameStyle() => new(EditorStyles.boldLabel)
		{
			fontSize = 12,
			clipping = TextClipping.Clip
		};

		public static GUIStyle CreatePathStyle() => new(EditorStyles.miniLabel)
		{
			fontSize = 10,
			normal = { textColor = ColorPathText },
			clipping = TextClipping.Clip
		};

		public static GUIStyle CreateHashStyle() => new(EditorStyles.miniLabel)
		{
			alignment = TextAnchor.MiddleRight,
			fontSize = 9,
			normal = { textColor = ColorHashText }
		};

		public static GUIStyle CreateUsedBadgeStyle() => new(EditorStyles.miniLabel)
		{
			alignment = TextAnchor.MiddleRight,
			fontSize = 9,
			fontStyle = FontStyle.Bold,
			normal = { textColor = ColorUsedText }
		};

		public static Color GetBackgroundColor(bool isRecent, bool isHovered, bool isHighlighted, bool isSelected)
		{
			if (isHighlighted)
			{
				return ColorBackgroundHighlight;
			}

			if (isSelected)
			{
				return ColorBackgroundSelected;
			}

			var color = isRecent ? ColorBackgroundRecent : ColorBackgroundNormal;
			if (isHovered)
			{
				color.a += AlphaHoverIncrease;
			}

			return color;
		}

		public static string GetResultsLabel(string search, int count)
		{
			var template = string.IsNullOrEmpty(search) ? LabelAllKeys : LabelSearchResults;
			return string.Format(template, count);
		}

		public static string GetNoResultsMessage(string search)
		{
			return string.IsNullOrEmpty(search)
				? MessageNoKeysFound
				: string.Format(MessageNoMatchFormat, search);
		}
	}
}
