using System.Reflection;
using EgorLin.Keys.Attributes;
using EgorLin.Keys.Backend;
using EgorLin.Keys.Editor.Drawers.Selectors;
using EgorLin.Keys.Editor.Widgets.Windows;
using EgorLin.Keys.Ids;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Drawers.Ids
{
	[CustomPropertyDrawer(typeof(KeyId))]
	public class KeyIdDrawer : PropertyDrawer
	{
		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			return KeySelectorDrawerStyles.RowHeight;
		}

		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			KeysBackend.EnsureInitialized();

			EditorGUI.BeginProperty(position, label, property);

			var propKeyHash = property.FindPropertyRelative(nameof(KeyId.Hash));
			var keyId = KeyId.Create(propKeyHash.intValue);
			var filterAttr = fieldInfo?.GetCustomAttribute<KeyFilterAttribute>();

			Rect contentRect = position;
			if (label != null && !string.IsNullOrEmpty(label.text))
			{
				contentRect = EditorGUI.PrefixLabel(position, label);
			}

			int prevIndent = EditorGUI.indentLevel;
			EditorGUI.indentLevel = 0;

			var options = new KeySelectorSearchOptions
			{
				PathPrefixFilter = filterAttr?.PathPrefix,
				ContainerTypeFilter = filterAttr?.ContainerType,
				CurrentKey = keyId
			};

			KeySelectorDrawer.DrawCompactKeyButton(contentRect, propKeyHash, keyId, options);

			EditorGUI.indentLevel = prevIndent;
			EditorGUI.EndProperty();
		}
	}
}
