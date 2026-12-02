#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using EgorLin.Keys.Backend.Indexers.Collection;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Tags.Data;
using UnityEngine.Pool;

namespace EgorLin.Keys.Backend.Indexers.Items
{
	public static class KeyItemIndexer
	{
		private static readonly Dictionary<int, KeyTag> TagCache = new();
		private static readonly Dictionary<int, string> FullPathCache = new();
		private static readonly StringBuilder PathBuilder = new();
		private static int _cachedVersion = -1;

		public static void InvalidateCache()
		{
			TagCache.Clear();
			FullPathCache.Clear();
			_cachedVersion = -1;
		}

		private static void EnsureCacheValid()
		{
			var currentVersion = KeyCollectionOwnerIndexer.Version;
			if (_cachedVersion == currentVersion)
			{
				return;
			}

			TagCache.Clear();
			FullPathCache.Clear();
			_cachedVersion = currentVersion;
		}

		public static KeyTag GetValue(KeyId keyId)
		{
			return TryGetValue(keyId, out var tag) ? tag : KeyTag.Empty;
		}

		public static bool TryGetValue(KeyId keyId, out KeyTag tag)
		{
			if (keyId.IsEmpty)
			{
				tag = KeyTag.Empty;
				return false;
			}

			EnsureCacheValid();

			if (TagCache.TryGetValue(keyId, out tag))
			{
				return !tag.IsEmpty();
			}

			var keyCollectionOwner = KeyCollectionOwnerIndexer.Get(keyId);
			if (keyCollectionOwner == null)
			{
				TagCache[keyId] = KeyTag.Empty;
				tag = KeyTag.Empty;
				return false;
			}

			tag = keyCollectionOwner.GetKeyById(keyId);
			TagCache[keyId] = tag;
			return !tag.IsEmpty();
		}

		public static bool TryGetFullPath(KeyId keyId, out string fullPath, string separator = " / ")
		{
			if (keyId.IsEmpty)
			{
				fullPath = string.Empty;
				return false;
			}

			EnsureCacheValid();

			if (separator == " / " && FullPathCache.TryGetValue(keyId, out fullPath))
			{
				return fullPath != null;
			}

			var owner = KeyCollectionOwnerIndexer.Get(keyId);
			if (owner == null)
			{
				if (separator == " / ")
				{
					FullPathCache[keyId] = null;
				}

				fullPath = string.Empty;
				return false;
			}

			var tag = GetValue(keyId);
			if (tag.IsEmpty())
			{
				if (separator == " / ")
				{
					FullPathCache[keyId] = null;
				}

				fullPath = string.Empty;
				return false;
			}

			PathBuilder.Clear();
			foreach (var pathNode in owner.GetAllPaths())
			{
				if (pathNode.IsEmpty() || string.IsNullOrEmpty(pathNode.Value))
				{
					continue;
				}

				if (PathBuilder.Length > 0)
				{
					PathBuilder.Append(separator);
				}

				PathBuilder.Append(pathNode.Value);
			}

			if (PathBuilder.Length > 0)
			{
				PathBuilder.Append(separator);
			}

			PathBuilder.Append(tag.Value);
			fullPath = PathBuilder.ToString();

			if (separator == " / ")
			{
				FullPathCache[keyId] = fullPath;
			}

			return true;
		}

		public static void FillPathTagByIndex(int index, List<string> itemsToFill)
		{
			using (HashSetPool<string>.Get(out var hashSet))
			{
				var collections = KeyCollectionOwnerIndexer.GetAllAssets();

				for (int i = 0; i < collections.Count; i++)
				{
					var owner = collections[i];
					if (owner != null && owner.TryGetPathByIndex(index, out var key) && !string.IsNullOrEmpty(key.Value))
					{
						hashSet.Add(key.Value);
					}
				}

				foreach (var value in hashSet)
				{
					itemsToFill.Add(value);
				}
			}
		}
	}
}
#endif
