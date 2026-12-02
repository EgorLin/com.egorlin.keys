using EgorLin.Keys.Ids;
using UnityEngine;

namespace EgorLin.Keys.Collections.Data.Assets
{
	public class KeySelectorCollectionComponent<T> : MonoBehaviour
	{
		public KeySelectorCollection<T> Collection = new();

		public T GetValue(int id)
		{
			return Collection.ValuesMap[id];
		}

		public T GetValue(KeyId id) => Collection.GetValue(id);
		public bool TryGetValue(KeyId id, out T value) => Collection.TryGetValue(id, out value);
		public T GetValueOrDefault(KeyId id, T fallback = default) => Collection.GetValueOrDefault(id, fallback);
		public bool ContainsKey(KeyId id) => Collection.ContainsKey(id);
	}
}
