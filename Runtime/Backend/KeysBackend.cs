#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using EgorLin.Keys.Backend.Indexers.Collection;
using EgorLin.Keys.Backend.Indexers.Items;
using EgorLin.Keys.Owners;
using UnityEditor;
using UnityEngine;
using UnityEngine.Pool;

namespace EgorLin.Keys.Backend
{
	public static class KeysBackend
	{
		private static bool _initialized;

		[InitializeOnLoadMethod]
		private static void ReloadDomain()
		{
			Rebuild();
		}

		public static void EnsureInitialized()
		{
			if (!_initialized)
			{
				Rebuild();
			}
		}

		public static void Rebuild()
		{
			_initialized = true;
			KeyCollectionOwnerIndexer.Clear();
			KeyItemIndexer.InvalidateCache();

			var containerTypes = TypeCache.GetTypesDerivedFrom<IKeyCollectionContainer>();

			using (HashSetPool<string>.Get(out var guids))
			{
				bool hasMonoBehaviourContainers = false;

				foreach (var type in containerTypes)
				{
					if (type.IsAbstract || type.IsInterface || type.ContainsGenericParameters)
					{
						continue;
					}

					if (typeof(ScriptableObject).IsAssignableFrom(type))
					{
						var found = AssetDatabase.FindAssets($"t:{type.Name}");
						for (int i = 0; i < found.Length; i++)
						{
							guids.Add(found[i]);
						}
					}
					else if (typeof(MonoBehaviour).IsAssignableFrom(type))
					{
						hasMonoBehaviourContainers = true;
						var found = AssetDatabase.FindAssets($"t:{type.Name}");
						for (int i = 0; i < found.Length; i++)
						{
							guids.Add(found[i]);
						}
					}
				}

				// Fallback: Unity's FindAssets("t:ComponentType") only matches if indexed by type;
				// if a MonoBehaviour container exists, scan t:Prefab only when needed?
				// Actually TypeCache includes KeyCollectionComponent / KeyObjectCollectionComponent subclasses;
				// Unity indexes MonoBehaviour script names in FindAssets("t:TypeName").
				_ = hasMonoBehaviourContainers;

				foreach (var guid in guids)
				{
					var path = AssetDatabase.GUIDToAssetPath(guid);
					LoadAndRegisterAtPath(path);
				}
			}
		}

		public static void RebuildCollection(IKeyCollectionOwner collection)
		{
			if (collection == null)
			{
				return;
			}

			EnsureInitialized();
			KeyCollectionOwnerIndexer.ReindexOwner(collection);
			KeyItemIndexer.InvalidateCache();
		}

		public static void RebuildAsset(string assetPath)
		{
			if (string.IsNullOrEmpty(assetPath))
			{
				return;
			}

			EnsureInitialized();
			RemoveAssetInternal(assetPath);
			LoadAndRegisterAtPath(assetPath);
			KeyItemIndexer.InvalidateCache();
		}

		public static void RemoveAsset(string assetPath)
		{
			if (string.IsNullOrEmpty(assetPath))
			{
				return;
			}

			EnsureInitialized();
			RemoveAssetInternal(assetPath);
			KeyItemIndexer.InvalidateCache();
		}

		private static void RemoveAssetInternal(string assetPath)
		{
			var owners = KeyCollectionOwnerIndexer.GetAllAssets();

			using (ListPool<IKeyCollectionOwner>.Get(out var toRemove))
			{
				for (int i = 0; i < owners.Count; i++)
				{
					var owner = owners[i];
					if (owner == null)
					{
						continue;
					}

					var unityObj = owner.GetOwner();
					if (unityObj == null)
					{
						toRemove.Add(owner);
						continue;
					}

					var ownerPath = AssetDatabase.GetAssetPath(unityObj);
					if (string.Equals(ownerPath, assetPath, StringComparison.Ordinal))
					{
						toRemove.Add(owner);
					}
				}

				for (int i = 0; i < toRemove.Count; i++)
				{
					KeyCollectionOwnerIndexer.UnregisterOwner(toRemove[i]);
				}
			}
		}

		private static void LoadAndRegisterAtPath(string path)
		{
			if (string.IsNullOrEmpty(path))
			{
				return;
			}

			var mainType = AssetDatabase.GetMainAssetTypeAtPath(path);
			if (mainType == null)
			{
				return;
			}

			if (typeof(IKeyCollectionContainer).IsAssignableFrom(mainType))
			{
				var mainAsset = AssetDatabase.LoadMainAssetAtPath(path);
				RegisterContainer(mainAsset as IKeyCollectionContainer);
				return;
			}

			if (mainType == typeof(GameObject))
			{
				var assets = AssetDatabase.LoadAllAssetsAtPath(path);
				for (int i = 0; i < assets.Length; i++)
				{
					if (assets[i] is IKeyCollectionContainer container)
					{
						if (assets[i] is Component component && PrefabUtility.IsPartOfPrefabInstance(component.gameObject))
						{
							continue;
						}

						RegisterContainer(container);
					}
				}
			}
		}

		private static void RegisterContainer(IKeyCollectionContainer container)
		{
			if (container == null)
			{
				return;
			}

			foreach (var collection in container.GetCollections())
			{
				RegisterCollection(collection);
			}
		}

		private static void RegisterCollection(IKeyCollectionOwner collection)
		{
			if (collection == null)
			{
				return;
			}

			KeyCollectionOwnerIndexer.RegisterOwner(collection);

			foreach (var keyItem in collection.GetAllKeys())
			{
				KeyCollectionOwnerIndexer.Add(keyItem, collection);
			}
		}
	}
}
#endif
