#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EgorLin.Keys.Base.Commands
{
	public static class CommandKeyCollectionSaveAsset
	{
		public static void Execute(Object owner)
		{
			if (owner == null)
			{
				return;
			}

			ExecuteInternal(owner);
		}

		private static void ExecuteInternal(Object obj)
		{
			EditorUtility.SetDirty(obj);

			if (obj is ScriptableObject)
			{
				AssetDatabase.SaveAssetIfDirty(obj);
				return;
			}

			if (obj is Component component)
			{
				var go = component.gameObject;
				var stage = PrefabStageUtility.GetCurrentPrefabStage();

				if (stage != null && stage.IsPartOfPrefabContents(go))
				{
					PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, stage.assetPath);
					return;
				}

				if (PrefabUtility.IsPartOfPrefabInstance(component))
				{
					PrefabUtility.RecordPrefabInstancePropertyModifications(component);
				}
				else if (PrefabUtility.IsPartOfPrefabAsset(go))
				{
					var root = go.transform.root != null ? go.transform.root.gameObject : go;
					PrefabUtility.SavePrefabAsset(root);
				}

				if (go.scene.IsValid())
				{
					EditorSceneManager.MarkSceneDirty(go.scene);
				}
			}
		}
	}
}
#endif
