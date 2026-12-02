using System;
using System.Collections.Generic;
using EgorLin.Keys.Backend.Indexers.Items;
using EgorLin.Keys.Editor.Widgets.Base;
using EgorLin.Keys.Editor.Widgets.Dialogs;
using EgorLin.Keys.Editor.Widgets.Windows;
using EgorLin.Keys.Tags.Data;
using UnityEditor;
using UnityEngine;
using UnityEngine.Pool;

namespace EgorLin.Keys.Editor.Widgets.Paths
{
	public static class KeyWidgetPathSegment
	{
		private static readonly Color[] ColorsDepth =
		{
			new(0.3f, 0.8f, 0.4f),
			new(0.4f, 0.7f, 0.9f),
			new(0.9f, 0.7f, 0.3f),
			new(0.9f, 0.5f, 0.3f)
		};

		private const string LabelInvalidSegment = "⚠ INVALID";
		private const string TooltipInvalidSegment = "This tag no longer exists!";

		private static readonly GUILayoutOption[] LayoutOptionsInvalidSegment =
		{
			GUILayout.Height(22)
		};

		private static readonly Color ColorInvalidSegment = Color.red;
		private static GUIStyle _styleTooltip;

		private static GUIStyle StyleTooltip => _styleTooltip ??= new GUIStyle(GUI.skin.button)
		{
			fontStyle = FontStyle.Bold,
			alignment = TextAnchor.MiddleCenter
		};

		private static readonly GUILayoutOption[] LayoutOptionsTooltip =
		{
			GUILayout.MinWidth(60),
			GUILayout.Height(22)
		};

		private const string LabelTooltip = "{0}\nDepth: {1}\nClick for options";
		private const string MenuItemReplace = "🔄 Replace";
		private const string MenuItemInfo = "⚠ Info";
		private const string MenuItemRemoveThisAndFollowing = "🗑 Remove";

		public static void Draw(List<KeyTag> pathNodes, int depthIndex, Action onDirty)
		{
			Draw(pathNodes, depthIndex, null, onDirty);
		}

		public static void Draw(List<KeyTag> pathNodes, int depthIndex, Action<string, Action> recordMutation, Action onDirty)
		{
			var tag = pathNodes[depthIndex];

			if (tag.IsEmpty())
			{
				DrawInvalidSegment(pathNodes, depthIndex, recordMutation, onDirty);
				return;
			}

			DrawSegment(pathNodes, depthIndex, tag, recordMutation, onDirty);
		}

		private static void DrawSegment(List<KeyTag> pathNodes, int depthIndex, KeyTag tag, Action<string, Action> recordMutation, Action onDirty)
		{
			var color = GetDepthColor(depthIndex);
			var tooltip = string.Format(LabelTooltip, tag.Value, depthIndex.ToString());

			if (KeyWidgetBase.DrawColoredButton(tag.Value, tooltip, color, StyleTooltip, LayoutOptionsTooltip))
			{
				ShowDropdown(pathNodes, depthIndex, tag, recordMutation, onDirty);
			}
		}

		private static void DrawInvalidSegment(List<KeyTag> pathNodes, int depthIndex, Action<string, Action> recordMutation, Action onDirty)
		{
			if (KeyWidgetBase.DrawColoredButton(LabelInvalidSegment, TooltipInvalidSegment,
				    ColorInvalidSegment, LayoutOptionsInvalidSegment))
			{
				ShowDropdown(pathNodes, depthIndex, KeyTag.CreateEmpty(), recordMutation, onDirty);
			}
		}

		private static void ShowDropdown(List<KeyTag> pathNodes, int indexDepth, KeyTag tag, Action<string, Action> recordMutation, Action onDirty)
		{
			var menu = new GenericMenu();

			menu.AddItem(new GUIContent(MenuItemReplace), false, () =>
			{
				var keysAvailable = ListPool<string>.Get();
				KeyItemIndexer.FillPathTagByIndex(indexDepth, keysAvailable);

				KeyWidgetWindowAddTag.Open(keysAvailable, false, tagValue =>
				{
					void Mutate()
					{
						if (indexDepth < pathNodes.Count)
						{
							pathNodes[indexDepth] = pathNodes[indexDepth].WithValue(tagValue);
						}
					}

					if (recordMutation != null)
					{
						recordMutation("Replace Key Path Segment", Mutate);
					}
					else
					{
						Mutate();
						onDirty?.Invoke();
					}
				}, () =>
				{
					ListPool<string>.Release(keysAvailable);
				});
			});

			menu.AddSeparator("");

			if (!tag.IsEmpty())
			{
				menu.AddItem(new GUIContent(MenuItemInfo), false, () =>
				{
					KeyWidgetDialogTag.Draw(tag);
				});
			}

			menu.AddSeparator("");

			menu.AddItem(new GUIContent(MenuItemRemoveThisAndFollowing), false, () =>
			{
				if (recordMutation != null)
				{
					recordMutation("Remove Key Path Segment", () => RemovePathSegments(pathNodes, indexDepth));
				}
				else
				{
					RemovePathSegments(pathNodes, indexDepth);
					onDirty?.Invoke();
				}
			});

			menu.ShowAsContext();
		}

		private static void RemovePathSegments(List<KeyTag> pathNodes, int indexDepth)
		{
			if (indexDepth >= pathNodes.Count)
			{
				return;
			}

			var countToRemove = pathNodes.Count - indexDepth;
			pathNodes.RemoveRange(indexDepth, countToRemove);
		}

		private static Color GetDepthColor(int depth)
		{
			return ColorsDepth[Mathf.Min(depth, ColorsDepth.Length - 1)];
		}
	}
}
