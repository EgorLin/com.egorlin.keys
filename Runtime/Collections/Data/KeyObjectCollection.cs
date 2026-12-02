using System;
using System.Collections.Generic;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Tags.Data;
using UnityEngine;

namespace EgorLin.Keys.Collections.Data
{
	[Serializable]
	public class KeyObjectCollection<T> : KeyCollectionBase
	{
		[SerializeField] private KeyObjectEntryCollection<T> _keys = new() { Values = new List<KeyObjectEntry<T>>() };
		[NonSerialized] private Dictionary<int, T> _mapId;
		[NonSerialized] private Dictionary<int, T> _mapIdValue;
		[NonSerialized] private Dictionary<int, KeyTag> _mapTagById;
		[NonSerialized] private Dictionary<int, KeyTag> _mapTagByIdValue;
		[NonSerialized] private Dictionary<string, KeyTag> _mapTagByName;

		public List<KeyObjectEntry<T>> Keys
		{
			get
			{
				EnsureKeys();
				return _keys.Values;
			}
		}

		public Dictionary<int, T> MapId => GetMapId();
		public Dictionary<int, T> MapIdValue => GetMapIdValue();
		public int Count => Keys.Count;

		public T this[KeyId id] => GetValue(id);

		public T GetValue(KeyId id)
		{
			return GetMapId()[id];
		}

		public bool TryGetValue(KeyId id, out T value)
		{
			return GetMapId().TryGetValue(id, out value);
		}

		public T GetValueOrDefault(KeyId id, T fallback = default)
		{
			return GetMapId().TryGetValue(id, out var value) ? value : fallback;
		}

		public bool ContainsKey(KeyId id)
		{
			return GetMapId().ContainsKey(id);
		}

		public bool TryGetKeyById(KeyId id, out KeyTag tag)
		{
			return GetMapTagById().TryGetValue(id, out tag);
		}

		public bool TryGetKeyByName(string name, out KeyTag tag)
		{
			if (string.IsNullOrEmpty(name))
			{
				tag = KeyTag.Empty;
				return false;
			}

			return GetMapTagByName().TryGetValue(name, out tag);
		}

		public override KeyTag GetKeyById(KeyId id)
		{
			return TryGetKeyById(id, out var tag) ? tag : KeyTag.Empty;
		}

		public override KeyTag GetKeyByIdValue(KeyId id)
		{
			return GetMapTagByIdValue().TryGetValue(id, out var tag) ? tag : KeyTag.Empty;
		}

		public void InvalidateCache()
		{
			_mapId = null;
			_mapIdValue = null;
			_mapTagById = null;
			_mapTagByIdValue = null;
			_mapTagByName = null;
		}

		protected override void InitializeInternal()
		{
			EnsureKeys();
			InvalidateCache();
		}

		public override IEnumerable<KeyTag> GetAllKeys()
		{
			var keys = Keys;
			for (int i = 0; i < keys.Count; i++)
			{
				yield return keys[i].Key;
			}
		}

		protected override KeyTag GetKey(int index)
		{
			return Keys[index].Key;
		}

		protected override void SetKey(KeyTag key, int index)
		{
			var existing = Keys[index];
			if (existing == null)
			{
				Keys[index] = new KeyObjectEntry<T> { Key = key, Value = default };
			}
			else
			{
				existing.Key = key;
			}

			InvalidateCache();
		}

		protected override int GetKeysCount()
		{
			return Keys.Count;
		}

#if UNITY_EDITOR
		public void AddEntry(string tag)
		{
			Keys.Add(new KeyObjectEntry<T>
			{
				Key = KeyTag.Create(tag),
				Value = default
			});
			InvalidateCache();
		}

		public void RemoveEntry(KeyObjectEntry<T> entry)
		{
			Keys.Remove(entry);
			InvalidateCache();
		}

		public void ClearEntries()
		{
			Keys.Clear();
			InvalidateCache();
		}
#endif

		private void EnsureKeys()
		{
			_keys ??= new KeyObjectEntryCollection<T>();
			_keys.Values ??= new List<KeyObjectEntry<T>>();
		}

		private Dictionary<int, T> GetMapId()
		{
			if (_mapId != null)
			{
				return _mapId;
			}

			var values = Keys;
			_mapId = new Dictionary<int, T>(values.Count);

			for (int i = 0; i < values.Count; i++)
			{
				var keyValue = values[i];
				if (keyValue != null)
				{
					_mapId[keyValue.Key.Id] = keyValue.Value;
				}
			}

			return _mapId;
		}

		private Dictionary<int, T> GetMapIdValue()
		{
			if (_mapIdValue != null)
			{
				return _mapIdValue;
			}

			var values = Keys;
			_mapIdValue = new Dictionary<int, T>(values.Count);

			for (int i = 0; i < values.Count; i++)
			{
				var keyValue = values[i];
				if (keyValue != null)
				{
					_mapIdValue[keyValue.Key.IdValue] = keyValue.Value;
				}
			}

			return _mapIdValue;
		}

		private Dictionary<int, KeyTag> GetMapTagById()
		{
			if (_mapTagById != null)
			{
				return _mapTagById;
			}

			var values = Keys;
			_mapTagById = new Dictionary<int, KeyTag>(values.Count);
			for (int i = 0; i < values.Count; i++)
			{
				var entry = values[i];
				if (entry != null)
				{
					_mapTagById[entry.Key.Id] = entry.Key;
				}
			}

			return _mapTagById;
		}

		private Dictionary<int, KeyTag> GetMapTagByIdValue()
		{
			if (_mapTagByIdValue != null)
			{
				return _mapTagByIdValue;
			}

			var values = Keys;
			_mapTagByIdValue = new Dictionary<int, KeyTag>(values.Count);
			for (int i = 0; i < values.Count; i++)
			{
				var entry = values[i];
				if (entry != null)
				{
					_mapTagByIdValue[entry.Key.IdValue] = entry.Key;
				}
			}

			return _mapTagByIdValue;
		}

		private Dictionary<string, KeyTag> GetMapTagByName()
		{
			if (_mapTagByName != null)
			{
				return _mapTagByName;
			}

			var values = Keys;
			_mapTagByName = new Dictionary<string, KeyTag>(values.Count, StringComparer.Ordinal);
			for (int i = 0; i < values.Count; i++)
			{
				var entry = values[i];
				if (entry != null && !string.IsNullOrEmpty(entry.Key.Value))
				{
					_mapTagByName[entry.Key.Value] = entry.Key;
				}
			}

			return _mapTagByName;
		}
	}
}
