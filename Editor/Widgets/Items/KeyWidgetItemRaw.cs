using EgorLin.Keys.Backend.Indexers.Collection;
using EgorLin.Keys.Editor.Widgets.Base;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Tags.Data;
using EgorLin.Keys.Utils;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Widgets.Items
{
	public static class KeyWidgetItemRaw
	{
		public static KeyWidgetItemRawResult Draw(
			KeyTag tag,
			KeyId itemId,
			bool isRenaming = false,
			string renameBuffer = null,
			System.Action<string> onRenameBufferChanged = null,
			System.Action onRenameCancelled = null)
		{
			bool isDuplicate = KeyCollectionOwnerIndexer.IsDuplicate(itemId);
			var prevBg = GUI.backgroundColor;
			if (isDuplicate)
			{
				GUI.backgroundColor = new Color(1f, 0.55f, 0.55f);
			}

			EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
			GUI.backgroundColor = prevBg;

			var textTag = tag.Value;

			var isRemoveClicked = KeyWidgetRemoveButton.Draw();
			var isRenameClicked = KeyWidgetItemRenameButton.Draw();

			DrawCopyMenuButton(tag);

			bool isRenameCommitted = false;
			string committedName = null;

			if (isRenaming)
			{
				var e = Event.current;
				if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
				{
					onRenameCancelled?.Invoke();
					e.Use();
				}
				else if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter))
				{
					isRenameCommitted = true;
					committedName = renameBuffer;
					e.Use();
				}

				GUI.SetNextControlName("KeyInlineRenameField");
				var next = EditorGUILayout.TextField(renameBuffer ?? textTag, GUILayout.ExpandWidth(true), GUILayout.MinWidth(80));
				if (next != renameBuffer)
				{
					onRenameBufferChanged?.Invoke(next);
				}

				if (GUILayout.Button("✓", GUILayout.Width(24)))
				{
					isRenameCommitted = true;
					committedName = next;
				}

				if (GUILayout.Button("✕", GUILayout.Width(24)))
				{
					onRenameCancelled?.Invoke();
				}
			}
			else
			{
				KeyWidgetItemTag.Draw(textTag);
				GUILayout.FlexibleSpace();
			}

			KeyWidgetItemHash.Draw(itemId.Hash);

			EditorGUILayout.EndHorizontal();

			return new KeyWidgetItemRawResult(isRemoveClicked, isRenameClicked, isRenameCommitted, committedName);
		}

		private static void DrawCopyMenuButton(KeyTag tag)
		{
			var rect = GUILayoutUtility.GetRect(new GUIContent("📋", "Copy name (right-click for Hash / Code)"), GUI.skin.button, GUILayout.Width(25));
			var e = Event.current;

			if (e.type == EventType.MouseDown && e.button == 1 && rect.Contains(e.mousePosition))
			{
				ShowCopyMenu(tag);
				e.Use();
				return;
			}

			if (GUI.Button(rect, new GUIContent("📋", "Left-click: Copy name | Right-click: Copy Hash / Code")))
			{
				EditorGUIUtility.systemCopyBuffer = tag.Value;
				Debug.Log(string.Format(KeyWidgetItemCopyButton.TextDebug, tag.Value));
			}
		}

		internal static void ShowCopyMenu(KeyTag tag)
		{
			var menu = new GenericMenu();
			menu.AddItem(new GUIContent("Copy Name"), false, () =>
			{
				EditorGUIUtility.systemCopyBuffer = tag.Value;
				Debug.Log(string.Format(KeyWidgetItemCopyButton.TextDebug, tag.Value));
			});
			menu.AddItem(new GUIContent("Copy Hash"), false, () =>
			{
				var hashStr = tag.Id.ToString();
				EditorGUIUtility.systemCopyBuffer = hashStr;
				Debug.Log(string.Format(KeyWidgetItemCopyButton.TextDebug, hashStr));
			});
			var codeId = KeysEditorUtility.GetGeneratedIdentifier(tag.Id);
			if (!string.IsNullOrEmpty(codeId))
			{
				menu.AddItem(new GUIContent($"Copy Code Identifier ({codeId})"), false, () =>
				{
					EditorGUIUtility.systemCopyBuffer = codeId;
					Debug.Log(string.Format(KeyWidgetItemCopyButton.TextDebug, codeId));
				});
			}

			menu.ShowAsContext();
		}
	}

	public struct KeyWidgetItemRawResult
	{
		public readonly bool IsRemoveClicked;
		public readonly bool IsRenameClicked;
		public readonly bool IsRenameCommitted;
		public readonly string CommittedName;

		public KeyWidgetItemRawResult(bool isRemoveClicked, bool isRenameClicked)
			: this(isRemoveClicked, isRenameClicked, false, null)
		{
		}

		public KeyWidgetItemRawResult(bool isRemoveClicked, bool isRenameClicked, bool isRenameCommitted, string committedName)
		{
			IsRemoveClicked = isRemoveClicked;
			IsRenameClicked = isRenameClicked;
			IsRenameCommitted = isRenameCommitted;
			CommittedName = committedName;
		}
	}
}
