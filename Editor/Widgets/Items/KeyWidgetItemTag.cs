using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Widgets.Items
{
	public static class KeyWidgetItemTag
	{
		private static GUIStyle _style;

		private static GUIStyle Style => _style ??= new GUIStyle(EditorStyles.label)
		{
			fontStyle = FontStyle.Bold,
			clipping = TextClipping.Clip
		};

		public static void Draw(string value)
		{
			EditorGUILayout.LabelField(value, Style, GUILayout.ExpandWidth(true), GUILayout.MinWidth(60));
		}
	}
}
