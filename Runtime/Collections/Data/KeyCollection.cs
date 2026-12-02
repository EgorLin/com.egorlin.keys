using System;
using System.Collections.Generic;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Tags.Data;
using UnityEngine;

namespace EgorLin.Keys.Collections.Data
{
	[Serializable]
	public class KeyCollection : KeyCollectionBase
	{
		[SerializeField] private KeyTagValues _keys = new() { Values = new List<KeyTag>() };

		[NonSerialized] private Dictionary<int, KeyTag> _mapById;
		[NonSerialized] private Dictionary<int, KeyTag> _mapByIdValue;
		[NonSerialized] private Dictionary<string, KeyTag> _mapByName;

		public List<KeyTag> Keys
		{
			get
			{
				EnsureKeys();
				return _keys.Values;
			}
		}

		public int Count => Keys.Count;

		public override IEnumerable<KeyTag> GetAllKeys()
		{
			return Keys;
		}

		public override KeyTag GetKeyById(KeyId id)
		{
			return TryGetKeyById(id, out var tag) ? tag : KeyTag.Empty;
		}

		public override KeyTag GetKeyByIdValue(KeyId id)
		{
			return GetMapByIdValue().TryGetValue(id, out var tag) ? tag : KeyTag.Empty;
		}

		public bool ContainsKey(KeyId id)
		{
			return GetMapById().ContainsKey(id);
		}

		public bool TryGetKeyById(KeyId id, out KeyTag tag)
		{
			return GetMapById().TryGetValue(id, out tag);
		}

		public bool TryGetKeyByName(string name, out KeyTag tag)
		{
			if (string.IsNullOrEmpty(name))
			{
				tag = KeyTag.Empty;
				return false;
			}

			return GetMapByName().TryGetValue(name, out tag);
		}

		public bool TryGetIdByName(string name, out KeyId id)
		{
			if (TryGetKeyByName(name, out var tag))
			{
				id = tag.Id;
				return true;
			}

			id = KeyId.Empty;
			return false;
		}

		public bool TryGetName(KeyId id, out string name)
		{
			if (TryGetKeyById(id, out var tag))
			{
				name = tag.Value;
				return true;
			}

			name = string.Empty;
			return false;
		}

		public void InvalidateCache()
		{
			_mapById = null;
			_mapByIdValue = null;
			_mapByName = null;
		}

		protected override void InitializeInternal()
		{
			EnsureKeys();
			InvalidateCache();
		}

		protected override KeyTag GetKey(int index)
		{
			return Keys[index];
		}

		protected override void SetKey(KeyTag key, int index)
		{
			Keys[index] = key;
			InvalidateCache();
		}

		protected override int GetKeysCount()
		{
			return Keys.Count;
		}

		private void EnsureKeys()
		{
			_keys ??= new KeyTagValues();
			_keys.Values ??= new List<KeyTag>();
		}

		private Dictionary<int, KeyTag> GetMapById()
		{
			if (_mapById != null)
			{
				return _mapById;
			}

			var keys = Keys;
			_mapById = new Dictionary<int, KeyTag>(keys.Count);
			for (int i = 0; i < keys.Count; i++)
			{
				var key = keys[i];
				_mapById[key.Id] = key;
			}

			return _mapById;
		}

		private Dictionary<int, KeyTag> GetMapByIdValue()
		{
			if (_mapByIdValue != null)
			{
				return _mapByIdValue;
			}

			var keys = Keys;
			_mapByIdValue = new Dictionary<int, KeyTag>(keys.Count);
			for (int i = 0; i < keys.Count; i++)
			{
				var key = keys[i];
				_mapByIdValue[key.IdValue] = key;
			}

			return _mapByIdValue;
		}

		private Dictionary<string, KeyTag> GetMapByName()
		{
			if (_mapByName != null)
			{
				return _mapByName;
			}

			var keys = Keys;
			_mapByName = new Dictionary<string, KeyTag>(keys.Count, StringComparer.Ordinal);
			for (int i = 0; i < keys.Count; i++)
			{
				var key = keys[i];
				if (!string.IsNullOrEmpty(key.Value))
				{
					_mapByName[key.Value] = key;
				}
			}

			return _mapByName;
		}
	}
}
