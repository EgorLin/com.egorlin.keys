using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Widgets.Items
{
	public class KeyWidgetItemHash
	{
		private static GUIStyle _style;

		private static GUIStyle Style => _style ??= new GUIStyle(EditorStyles.miniLabel)
		{
			alignment = TextAnchor.MiddleRight,
			normal = { textColor = Color.gray }
		};

		private static readonly GUILayoutOption OptionWidth = GUILayout.Width(82);

		public static void Draw(int hash)
		{
			EditorGUILayout.LabelField(hash.ToString(), Style, OptionWidth);
		}
	}
}
