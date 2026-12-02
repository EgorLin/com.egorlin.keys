using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.CodeGeneration
{
	[CreateAssetMenu(fileName = "KeyCollectionCodeGeneratorSettings", menuName = "Keys/Code Generator Settings")]
	public class KeyCollectionCodeGeneratorSettings : ScriptableObject
	{
		[Tooltip("Folder where generated code files will be saved")]
		public string OutputFolder = "Assets/Scripts/Generated/Keys";

		[Tooltip("Name of the partial class that will contain all keys")]
		public string ClassName = "Keys";

		[Tooltip("Namespace for generated classes (leave empty for no namespace)")]
		public string Namespace = "Generated.Keys";

		[Tooltip("Namespace for KeyId (leave empty for no namespace)")]
		public string NamespaceKeyId = "EgorLin.Keys.Ids";

		[Header("Options")]
		[Tooltip("Also generate a nested 'Hashes' static class with const int values usable in switch statements")]
		public bool GenerateConstHashes = false;

		[Tooltip("Generate nested static classes matching key paths (e.g., Keys.Tiles.Types.Production) instead of flat underscore names")]
		public bool UseNestedClasses = false;

		private static KeyCollectionCodeGeneratorSettings _instance;

		public static KeyCollectionCodeGeneratorSettings GetOrCreate()
		{
			if (_instance != null)
			{
				return _instance;
			}

			var guids = AssetDatabase.FindAssets($"t:{nameof(KeyCollectionCodeGeneratorSettings)}");

			if (guids.Length > 0)
			{
				var path = AssetDatabase.GUIDToAssetPath(guids[0]);
				_instance = AssetDatabase.LoadAssetAtPath<KeyCollectionCodeGeneratorSettings>(path);
				return _instance;
			}

			_instance = CreateInstance<KeyCollectionCodeGeneratorSettings>();

			var folderPath = "Assets/Settings";
			if (!AssetDatabase.IsValidFolder(folderPath))
			{
				AssetDatabase.CreateFolder("Assets", "Settings");
			}

			var assetPath = $"{folderPath}/{nameof(KeyCollectionCodeGeneratorSettings)}.asset";
			AssetDatabase.CreateAsset(_instance, assetPath);
			AssetDatabase.SaveAssets();

			return _instance;
		}
	}
}
