#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using EgorLin.Keys.Tags.Data;
using UnityEngine;

namespace EgorLin.Keys.Base.Models
{
	public class ModelKeyItems<T>
	{
		private readonly Func<T, KeyTag> _getKeyTags;

		public string Text { get; private set; } = string.Empty;
		public List<T> FilteredItems { get; } = new();
		public List<int> FilteredIndices { get; } = new();
		public Vector2 ScrollPosition { get; private set; }
		public bool IsDirty { get; private set; } = true;

		public ModelKeyItems(Func<T, KeyTag> getKeyTags)
		{
			_getKeyTags = getKeyTags;
		}

		public void SetTextSearch(string textSearch)
		{
			Text = textSearch ?? string.Empty;
		}

		public bool IsTextEmpty()
		{
			return string.IsNullOrEmpty(Text);
		}

		public void CleatFilteredItems()
		{
			FilteredItems.Clear();
			FilteredIndices.Clear();
		}

		public void ClearFilteredItems()
		{
			FilteredItems.Clear();
			FilteredIndices.Clear();
		}

		public void SetFilteredItems(List<T> items)
		{
			for (int i = 0; i < items.Count; i++)
			{
				FilteredItems.Add(items[i]);
				FilteredIndices.Add(i);
			}
		}

		public void AddItem(T value, int sourceIndex = -1)
		{
			FilteredItems.Add(value);
			FilteredIndices.Add(sourceIndex);
		}

		public void SetScrollPosition(Vector2 scroll)
		{
			ScrollPosition = scroll;
		}

		public KeyTag GetKeyItem(T item)
		{
			return _getKeyTags.Invoke(item);
		}

		public void SetDirty(bool value)
		{
			IsDirty = value;
		}
	}
}
#endif
