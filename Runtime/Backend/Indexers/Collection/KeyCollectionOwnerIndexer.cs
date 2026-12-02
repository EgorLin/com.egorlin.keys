#if UNITY_EDITOR
using System.Collections.Generic;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Owners;
using EgorLin.Keys.Tags.Data;
using UnityEngine;

namespace EgorLin.Keys.Backend.Indexers.Collection
{
	public class KeyCollectionOwnerIndexer
	{
		private static readonly Dictionary<int, IKeyCollectionOwner> Map = new();
		private static readonly List<IKeyCollectionOwner> Owners = new();
		private static readonly Dictionary<IKeyCollectionOwner, List<int>> OwnerToKeys = new();
		private static readonly Dictionary<int, int> KeyIdCounts = new();
		private static readonly HashSet<int> DuplicateKeyIds = new();

		public static int Version { get; private set; }

		public static void Clear()
		{
			Map.Clear();
			Owners.Clear();
			OwnerToKeys.Clear();
			KeyIdCounts.Clear();
			DuplicateKeyIds.Clear();
			Version++;
		}

		public static void RegisterOwner(IKeyCollectionOwner owner)
		{
			if (owner == null)
			{
				return;
			}

			if (!OwnerToKeys.ContainsKey(owner))
			{
				Owners.Add(owner);
				OwnerToKeys[owner] = new List<int>();
				Version++;
			}
		}

		public static IKeyCollectionOwner Get(KeyId keyId)
		{
			return Map.TryGetValue(keyId, out var owner) ? owner : null;
		}

		public static bool TryGet(KeyId keyId, out IKeyCollectionOwner owner)
		{
			return Map.TryGetValue(keyId, out owner);
		}

		public static List<IKeyCollectionOwner> GetAllAssets()
		{
			return Owners;
		}

		public static bool IsDuplicate(KeyId keyId)
		{
			return DuplicateKeyIds.Contains(keyId);
		}

		public static IReadOnlyCollection<int> GetDuplicateKeyIds()
		{
			return DuplicateKeyIds;
		}

		public static void Add(KeyTag key, IKeyCollectionOwner config)
		{
			if (config == null || key.Id.IsEmpty)
			{
				return;
			}

			RegisterOwner(config);
			OwnerToKeys[config].Add(key.Id);

			KeyIdCounts.TryGetValue(key.Id, out var count);
			count++;
			KeyIdCounts[key.Id] = count;

			if (count > 1)
			{
				DuplicateKeyIds.Add(key.Id);
			}

			if (!Map.TryAdd(key.Id, config))
			{
				var oldAsset = Map[key.Id];
				var newName = config.GetOwner() != null ? config.GetOwner().name : config.GetType().Name;
				var oldName = oldAsset != null && oldAsset.GetOwner() != null
					? oldAsset.GetOwner().name
					: oldAsset?.GetType().Name ?? "Unknown";

				Debug.LogError($"[{nameof(IKeyCollectionOwner)}] {newName} contains same key id {key.Id.ToString()} as {oldName}");
			}

			Version++;
		}

		public static void UnregisterOwner(IKeyCollectionOwner owner)
		{
			if (owner == null)
			{
				return;
			}

			if (OwnerToKeys.TryGetValue(owner, out var keys))
			{
				for (int i = 0; i < keys.Count; i++)
				{
					int hash = keys[i];

					if (KeyIdCounts.TryGetValue(hash, out var count))
					{
						count--;
						if (count <= 0)
						{
							KeyIdCounts.Remove(hash);
							DuplicateKeyIds.Remove(hash);
						}
						else
						{
							KeyIdCounts[hash] = count;
							if (count == 1)
							{
								DuplicateKeyIds.Remove(hash);
							}
						}
					}

					if (Map.TryGetValue(hash, out var mapped) && ReferenceEquals(mapped, owner))
					{
						Map.Remove(hash);
					}
				}

				OwnerToKeys.Remove(owner);
			}

			Owners.Remove(owner);

			// Rebind any remaining key collisions whose primary owner was removed.
			if (DuplicateKeyIds.Count > 0)
			{
				for (int i = 0; i < Owners.Count; i++)
				{
					var remaining = Owners[i];
					if (OwnerToKeys.TryGetValue(remaining, out var remKeys))
					{
						for (int k = 0; k < remKeys.Count; k++)
						{
							int hash = remKeys[k];
							if (!Map.ContainsKey(hash))
							{
								Map[hash] = remaining;
							}
						}
					}
				}
			}

			Version++;
		}

		public static void ReindexOwner(IKeyCollectionOwner owner)
		{
			if (owner == null)
			{
				return;
			}

			UnregisterOwner(owner);
			RegisterOwner(owner);

			foreach (var keyItem in owner.GetAllKeys())
			{
				Add(keyItem, owner);
			}
		}
	}
}
#endif
