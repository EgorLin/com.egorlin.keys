using System;
using System.Collections.Generic;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Owners;
using EgorLin.Keys.Tags.Data;
using UnityEngine;
#if UNITY_EDITOR
using Object = UnityEngine.Object;
#endif

namespace EgorLin.Keys.Collections.Data
{
	[Serializable]
	public abstract class KeyCollectionBase : IKeyCollectionOwner, ISerializationCallbackReceiver
	{
		[SerializeField] protected KeyTagValues path = new() { Values = new List<KeyTag>() };
#if UNITY_EDITOR
		[SerializeField] protected Object owner;
#endif

		public List<KeyTag> Paths
		{
			get
			{
				EnsurePath();
				return path.Values;
			}
		}

		protected KeyCollectionBase()
		{
		}

#if UNITY_EDITOR
		public void ValidateKeys()
		{
			var count = GetKeysCount();

			for (int index = 0; index < count; index++)
			{
				var key = GetKey(index);

				if (key.Id.IsEmpty)
				{
					key = KeyTag.Create("new");
					SetKey(key, index);
				}
			}
		}

		public Object GetOwner()
		{
			return owner;
		}

		public bool HasOwner()
		{
			return owner != null;
		}

		public void SetOwner(Object owner)
		{
			this.owner = owner;
		}
#endif

		public void AddPath(string tag)
		{
			EnsurePath();
			var value = KeyTag.Create(tag);
			path.Values.Add(value);
		}

		public IEnumerable<KeyTag> GetAllPaths()
		{
			EnsurePath();
			return path.Values;
		}

		public bool TryGetPathByIndex(int index, out KeyTag key)
		{
			EnsurePath();
			if (index >= 0 && index < path.Values.Count)
			{
				key = path.Values[index];
				return true;
			}

			key = default;
			return false;
		}

		public void OnBeforeSerialize()
		{
		}

		public void OnAfterDeserialize()
		{
			EnsureInitialized();
		}

		protected void EnsurePath()
		{
			path ??= new KeyTagValues();
			path.Values ??= new List<KeyTag>();
		}

		protected void EnsureInitialized()
		{
			EnsurePath();
			InitializeInternal();
		}

		public abstract IEnumerable<KeyTag> GetAllKeys();
		public abstract KeyTag GetKeyById(KeyId id);
		public abstract KeyTag GetKeyByIdValue(KeyId id);
		protected abstract void InitializeInternal();
		protected abstract KeyTag GetKey(int index);
		protected abstract void SetKey(KeyTag key, int index);
		protected abstract int GetKeysCount();
	}
}
