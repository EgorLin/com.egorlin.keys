using System;
using EgorLin.Keys.Backend.Indexers.Items;
using EgorLin.Keys.Collections.Data;
using EgorLin.Keys.Editor.Widgets.Base;
using EgorLin.Keys.Editor.Widgets.Windows;
using EgorLin.Keys.Paths.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Pool;

namespace EgorLin.Keys.Editor.Widgets.Paths
{
	public static class KeyWidgetPathList
	{
		private const string TextLabelArrow = "▶";
		private static readonly GUILayoutOption OptionArrowWidth = GUILayout.Width(15);
		private static readonly Color ColorNewButton = new(0.4f, 0.8f, 0.4f);
		private const string LabelNewButton = "+";
		private const string TooltipNewButton = "Add new path segment";

		private static readonly GUILayoutOption[] LayoutOptionsNewButton =
		{
			GUILayout.Width(30),
			GUILayout.Height(22)
		};

		public static void DrawPath(KeyCollectionBase collection, Action onDirty)
		{
			DrawPath(collection, null, onDirty);
		}

		public static void DrawPath(KeyCollectionBase collection, Action<string, Action> recordMutation, Action onDirty)
		{
			EditorGUILayout.BeginHorizontal();

			for (var indexDepth = 0; indexDepth < collection.Paths.Count; indexDepth++)
			{
				KeyWidgetPathSegment.Draw(collection.Paths, indexDepth, recordMutation, onDirty);

				if (indexDepth < collection.Paths.Count - 1)
				{
					GUILayout.Label(TextLabelArrow, OptionArrowWidth);
				}
			}

			if (collection.Paths.Count < KeyPathDepth.MaxPathDepth)
			{
				DrawNewButton(collection, recordMutation, onDirty);
			}

			EditorGUILayout.EndHorizontal();
		}

		private static void DrawNewButton(KeyCollectionBase collection, Action<string, Action> recordMutation, Action onDirty)
		{
			if (KeyWidgetBase.DrawColoredButton(LabelNewButton, TooltipNewButton, ColorNewButton, LayoutOptionsNewButton))
			{
				var keysAvailable = ListPool<string>.Get();
				KeyItemIndexer.FillPathTagByIndex(collection.Paths.Count, keysAvailable);

				KeyWidgetWindowAddTag.Open(keysAvailable, false, value =>
				{
					if (recordMutation != null)
					{
						recordMutation("Add Key Path Segment", () => collection.AddPath(value));
					}
					else
					{
						collection.AddPath(value);
						onDirty?.Invoke();
					}
				}, () =>
				{
					ListPool<string>.Release(keysAvailable);
				});
			}
		}
	}
}
