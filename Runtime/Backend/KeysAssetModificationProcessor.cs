#if UNITY_EDITOR
using System;
using EgorLin.Keys.Owners;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Backend
{
	public class KeysAssetModificationProcessor : AssetPostprocessor
	{
		private static void OnPostprocessAllAssets(
			string[] importedAssets,
			string[] deletedAssets,
			string[] movedAssets,
			string[] movedFromAssetPaths)
		{
			for (int i = 0; i < deletedAssets.Length; i++)
			{
				var path = deletedAssets[i];
				if (IsCandidateAssetPath(path))
				{
					KeysBackend.RemoveAsset(path);
				}
			}

			for (int i = 0; i < movedFromAssetPaths.Length; i++)
			{
				var path = movedFromAssetPaths[i];
				if (IsCandidateAssetPath(path))
				{
					KeysBackend.RemoveAsset(path);
				}
			}

			for (int i = 0; i < importedAssets.Length; i++)
			{
				var path = importedAssets[i];
				if (IsContainerAsset(path))
				{
					KeysBackend.RebuildAsset(path);
				}
			}

			for (int i = 0; i < movedAssets.Length; i++)
			{
				var path = movedAssets[i];
				if (IsContainerAsset(path))
				{
					KeysBackend.RebuildAsset(path);
				}
			}
		}

		private static bool IsCandidateAssetPath(string path)
		{
			return !string.IsNullOrEmpty(path) &&
			       (path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) ||
			        path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase));
		}

		private static bool IsContainerAsset(string path)
		{
			if (!IsCandidateAssetPath(path))
			{
				return false;
			}

			var type = AssetDatabase.GetMainAssetTypeAtPath(path);
			if (type == null)
			{
				return false;
			}

			return typeof(IKeyCollectionContainer).IsAssignableFrom(type) || type == typeof(GameObject);
		}
	}
}
#endif
