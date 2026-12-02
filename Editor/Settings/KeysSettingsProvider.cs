using EgorLin.Keys.Editor.CodeGeneration;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.Settings
{
	public static class KeysSettingsProvider
	{
		[SettingsProvider]
		public static SettingsProvider CreateProvider()
		{
			return new SettingsProvider("Project/Keys", SettingsScope.Project)
			{
				label = "Keys",
				keywords = new[] { "Keys", "KeyId", "CodeGenerator", "KeyCollection" },
				guiHandler = _ =>
				{
					var settings = KeyCollectionCodeGeneratorSettings.GetOrCreate();
					var so = new SerializedObject(settings);
					so.Update();

					EditorGUILayout.Space(6);
					EditorGUILayout.LabelField("Code Generation", EditorStyles.boldLabel);

					EditorGUILayout.PropertyField(so.FindProperty(nameof(KeyCollectionCodeGeneratorSettings.OutputFolder)));
					EditorGUILayout.PropertyField(so.FindProperty(nameof(KeyCollectionCodeGeneratorSettings.ClassName)));
					EditorGUILayout.PropertyField(so.FindProperty(nameof(KeyCollectionCodeGeneratorSettings.Namespace)));
					EditorGUILayout.PropertyField(so.FindProperty(nameof(KeyCollectionCodeGeneratorSettings.NamespaceKeyId)));

					EditorGUILayout.Space(6);
					EditorGUILayout.PropertyField(so.FindProperty(nameof(KeyCollectionCodeGeneratorSettings.GenerateConstHashes)));
					EditorGUILayout.PropertyField(so.FindProperty(nameof(KeyCollectionCodeGeneratorSettings.UseNestedClasses)));

					if (so.ApplyModifiedProperties())
					{
						EditorUtility.SetDirty(settings);
						AssetDatabase.SaveAssetIfDirty(settings);
					}

					EditorGUILayout.Space(12);
					EditorGUILayout.BeginHorizontal();

					if (GUILayout.Button("Generate Code Now", GUILayout.Height(28)))
					{
						KeyCollectionCodeGenerator.Generate();
					}

					if (GUILayout.Button("Ping Settings Asset", GUILayout.Height(28), GUILayout.Width(150)))
					{
						EditorGUIUtility.PingObject(settings);
						Selection.activeObject = settings;
					}

					EditorGUILayout.EndHorizontal();
				}
			};
		}
	}
}
