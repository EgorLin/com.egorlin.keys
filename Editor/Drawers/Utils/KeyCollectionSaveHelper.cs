using System;
using EgorLin.Keys.Backend;
using EgorLin.Keys.Base.Commands;
using EgorLin.Keys.Collections.Data;
using UnityEditor;
using Object = UnityEngine.Object;

namespace EgorLin.Keys.Editor.Drawers.Utils
{
	public static class KeyCollectionSaveHelper
	{
		public static void RecordAndCommit(
			SerializedProperty property,
			KeyCollectionBase collection,
			Object owner,
			string undoName,
			Action mutateAction)
		{
			if (owner == null || collection == null)
			{
				return;
			}

			Undo.RecordObject(owner, undoName);
			mutateAction?.Invoke();

			if (collection is KeyCollection kc)
			{
				kc.InvalidateCache();
			}
			else
			{
				var invalidate = collection.GetType().GetMethod("InvalidateCache");
				invalidate?.Invoke(collection, null);
			}

			property?.serializedObject?.Update();
			KeysBackend.RebuildCollection(collection);
			CommandKeyCollectionSaveAsset.Execute(owner);
		}
	}
}
