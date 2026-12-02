using System.Collections.Generic;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Owners;
using UnityEngine;

namespace EgorLin.Keys.Collections.Data.Assets
{
	public abstract class KeyObjectCollectionConfig<T> : KeyCollectionConfigBase
	{
		public KeyObjectCollection<T> Collection = new();

		public override IEnumerable<IKeyCollectionOwner> GetCollections()
		{
			yield return Collection;
		}

		public T GetValue(int id)
		{
			return Collection.MapId[id];
		}

		public T GetValue(KeyId id) => Collection.GetValue(id);
		public bool TryGetValue(KeyId id, out T value) => Collection.TryGetValue(id, out value);
		public T GetValueOrDefault(KeyId id, T fallback = default) => Collection.GetValueOrDefault(id, fallback);
		public bool ContainsKey(KeyId id) => Collection.ContainsKey(id);
	}
}
