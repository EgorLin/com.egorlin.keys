#if UNITY_EDITOR
using System.Collections.Generic;
using EgorLin.Keys.Base.Models;
using UnityEditor.Search;

namespace EgorLin.Keys.Base.Commands
{
	public static class CommandKeyItemUpdateFilteredItems
	{
		public static void Execute<T>(List<T> values, ModelKeyItems<T> model)
		{
			model.ClearFilteredItems();

			if (model.IsTextEmpty())
			{
				model.SetFilteredItems(values);
				return;
			}

			for (int i = 0; i < values.Count; i++)
			{
				var value = values[i];
				var tag = model.GetKeyItem(value);
				if (FuzzySearch.FuzzyMatch(model.Text, tag.Value))
				{
					model.AddItem(value, i);
				}
			}
		}
	}
}
#endif
