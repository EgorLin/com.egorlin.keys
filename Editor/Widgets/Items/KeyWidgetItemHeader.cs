using EgorLin.Keys.Editor.Widgets.Base;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Widgets.Items
{
	public static class KeyWidgetItemHeader
	{
		private const string TextLabelHeader = "🔑 Keys ({0})";
		private const string TextButtonClearAll = "Clear All";
		private const string TextTooltipClearAll = "Remove all keys";

		private static GUIStyle _styleHeader;

		private static GUIStyle StyleHeader => _styleHeader ??= new GUIStyle(EditorStyles.boldLabel)
		{
			fontSize = 12
		};

		public static bool Draw(int count)
		{
			EditorGUILayout.BeginHorizontal();

			DrawLabel(count);
			GUILayout.FlexibleSpace();
			var isClicked = DrawClearButton(count);

			EditorGUILayout.EndHorizontal();

			return isClicked;
		}

		private static void DrawLabel(int count)
		{
			var label = string.Format(TextLabelHeader, count.ToString());
			EditorGUILayout.LabelField(label, StyleHeader);
		}

		private static bool DrawClearButton(int count)
		{
			return count > 0 && KeyWidgetBase.DrawButtonWidthMiddle(TextButtonClearAll, TextTooltipClearAll);
		}
	}
}
