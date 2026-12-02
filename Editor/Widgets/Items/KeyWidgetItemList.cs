using System;
using EgorLin.Keys.Base.Models;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Widgets.Items
{
	public static class KeyWidgetItemList
	{
		private const string MessageNoKeys = "No keys yet. Type a name above and click + Add.";
		private const string MessageNoMatch = "No keys match '{0}'";
		private const int ScrollThreshold = 14;

		private static readonly GUILayoutOption OptionScrollHeight = GUILayout.MaxHeight(360f);

		public static KeyWidgetItemListResult DrawList<T>(ModelKeyItems<T> model, Func<T, int, KeyWidgetItemRawResult> drawItem)
		{
			if (model.FilteredItems.Count > ScrollThreshold)
			{
				var scroll = EditorGUILayout.BeginScrollView(model.ScrollPosition, OptionScrollHeight);
				model.SetScrollPosition(scroll);
				var result = DrawItems(model, drawItem);
				EditorGUILayout.EndScrollView();
				return result;
			}

			return DrawItems(model, drawItem);
		}

		public static KeyWidgetItemListResult DrawList<T>(ModelKeyItems<T> model, Func<T, KeyWidgetItemRawResult> drawItem)
		{
			return DrawList(model, (item, _) => drawItem.Invoke(item));
		}

		public static void DrawEmptyHelpBox(bool hasAny, string text)
		{
			var message = !hasAny ? MessageNoKeys : string.Format(MessageNoMatch, text);
			EditorGUILayout.HelpBox(message, MessageType.Info);
		}

		private static KeyWidgetItemListResult DrawItems<T>(ModelKeyItems<T> model, Func<T, int, KeyWidgetItemRawResult> drawItem)
		{
			var result = new KeyWidgetItemListResult();

			for (int index = 0; index < model.FilteredItems.Count; index++)
			{
				var item = model.FilteredItems[index];
				var rawResult = drawItem.Invoke(item, index);

				if (rawResult.IsRemoveClicked || rawResult.IsRenameClicked || rawResult.IsRenameCommitted)
				{
					result = new KeyWidgetItemListResult(
						rawResult.IsRemoveClicked,
						rawResult.IsRenameClicked,
						rawResult.IsRenameCommitted,
						rawResult.CommittedName,
						index);
				}
			}

			return result;
		}
	}

	public struct KeyWidgetItemListResult
	{
		public readonly bool HasItemToRemove;
		public readonly bool HasItemToRename;
		public readonly bool HasItemRenameCommitted;
		public readonly string CommittedName;
		public readonly int Index;

		public KeyWidgetItemListResult(bool hasItemToRemove, bool hasItemToRename, int index)
			: this(hasItemToRemove, hasItemToRename, false, null, index)
		{
		}

		public KeyWidgetItemListResult(
			bool hasItemToRemove,
			bool hasItemToRename,
			bool hasItemRenameCommitted,
			string committedName,
			int index)
		{
			HasItemToRemove = hasItemToRemove;
			HasItemToRename = hasItemToRename;
			HasItemRenameCommitted = hasItemRenameCommitted;
			CommittedName = committedName;
			Index = index;
		}
	}
}
