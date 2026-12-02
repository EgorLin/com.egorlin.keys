using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Drawers.Selectors
{
    public static class KeySelectorDrawerStyles
    {
        // Layout
        public const float RowHeight = 20f;
        public const float FilterRowHeight = 20f;
        public const float RowGap = 2f;
        public const float IconColumnWidth = 22f;
        public const float ClearButtonWidth = 20f;
        public const float GearButtonWidth = 22f;
        public const float ToggleWidth = 28f;
        public const float ToggleHeight = 14f;

        // Colors
        public static readonly Color ColorRowBackground = new(0.18f, 0.18f, 0.18f, 0.55f);
        public static readonly Color ColorRowBackgroundHover = new(0.24f, 0.24f, 0.24f, 0.7f);
        public static readonly Color ColorRowBorder = new(0.32f, 0.32f, 0.32f, 0.55f);
        public static readonly Color ColorRowBorderMissing = new(0.85f, 0.28f, 0.28f, 0.85f);
        public static readonly Color ColorIconBgSet = new(0.18f, 0.38f, 0.6f, 0.5f);
        public static readonly Color ColorIconBgEmpty = new(0.45f, 0.28f, 0.18f, 0.45f);
        public static readonly Color ColorIconBgMissing = new(0.6f, 0.18f, 0.18f, 0.65f);
        public static readonly Color ColorIconFgSet = new(0.55f, 0.8f, 1f, 1f);
        public static readonly Color ColorIconFgEmpty = new(0.95f, 0.7f, 0.45f, 1f);
        public static readonly Color ColorIconFgMissing = new(1f, 0.45f, 0.45f, 1f);
        public static readonly Color ColorToggleOn = new(0.25f, 0.5f, 0.85f, 0.85f);
        public static readonly Color ColorToggleOff = new(0.3f, 0.3f, 0.3f, 0.6f);
        public static readonly Color ColorToggleThumb = new(0.9f, 0.9f, 0.9f, 1f);
        public static readonly Color ColorTextPrimary = new(0.88f, 0.88f, 0.88f, 1f);
        public static readonly Color ColorTextMissing = new(1f, 0.55f, 0.55f, 1f);
        public static readonly Color ColorTextHint = new(0.52f, 0.52f, 0.52f, 1f);
        public static readonly Color ColorClearHover = new(1f, 0.38f, 0.38f, 1f);
        public static readonly Color ColorGearActive = new(0.45f, 0.75f, 1f, 1f);

        // Text
        public const string LabelNoKeySelected = "None (click to select)";
        public const string LabelAnyCollection = "Any collection";
        public const string PathArrow = " / ";
        public const string IconKey = "🔑";
        public const string IconWarning = "⚠";
        public const string IconGear = "⚙";

        // Context menu
        public const string MenuItemCopyName = "Copy Name";
        public const string MenuItemCopyHash = "Copy Hash";
        public const string MenuItemCopyPath = "Copy Path";
        public const string MenuItemCopyCodeId = "Copy Code Identifier";
        public const string MenuItemShowInProject = "Show in Project";
        public const string MenuItemInfo = "Show Info";
        public const string MenuItemToggleFilter = "Toggle Collection Filter";
        public const string MenuItemClear = "Clear";
        public const string MenuItemNoKeySelected = "No key selected";

        // Dialog
        public const string DialogTitleKeyInfo = "Key Information";
        public const string DialogMessageKeyInfo = "Tag: {0}\nHash: {1}\nFull Path: {2}";
        public const string DialogButtonOK = "OK";
        public const string LogCopiedHash = "Copied hash: {0}";
        public const string LogCopiedPath = "Copied path: {0}";

        public static GUIStyle CreateKeyPathStyle() => new(EditorStyles.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(6, 4, 0, 0),
            clipping = TextClipping.Clip,
            normal = { textColor = ColorTextPrimary }
        };

        public static GUIStyle CreateKeyPathEmptyStyle() => new(EditorStyles.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Italic,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(6, 4, 0, 0),
            clipping = TextClipping.Clip,
            normal = { textColor = ColorTextHint }
        };

        public static GUIStyle CreateKeyPathMissingStyle() => new(EditorStyles.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            padding = new RectOffset(6, 4, 0, 0),
            clipping = TextClipping.Clip,
            normal = { textColor = ColorTextMissing }
        };

        public static GUIStyle CreateIconStyle() => new(EditorStyles.label)
        {
            fontSize = 11,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(0, 0, 0, 0)
        };
    }
}
