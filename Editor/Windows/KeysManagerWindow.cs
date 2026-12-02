using System;
using System.Collections.Generic;
using System.IO;
using EgorLin.Keys.Backend;
using EgorLin.Keys.Backend.Indexers.Collection;
using EgorLin.Keys.Editor.CodeGeneration;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Owners;
using EgorLin.Keys.Tags.Data;
using UnityEditor;
using UnityEditor.Search;
using UnityEngine;

namespace EgorLin.Keys.Editor.Windows
{
	public class KeysManagerWindow : EditorWindow
	{
		private enum Tab
		{
			Browser = 0,
			Validator = 1
		}

		private Tab _activeTab = Tab.Browser;
		private string _search = string.Empty;
		private Vector2 _browserScroll;
		private Vector2 _validatorScroll;
		private Vector2 _usagesScroll;

		private readonly Dictionary<string, bool> _groupFoldouts = new(StringComparer.Ordinal);
		private KeyTag _usageTargetTag;
		private string _usageTargetPath;
		private readonly List<string> _foundUsagePaths = new();

		private bool _hasValidated;
		private readonly List<int> _duplicateHashes = new();
		private readonly List<string> _codegenCollisions = new();
		private readonly List<(string assetPath, int hash)> _brokenReferences = new();

		[MenuItem("Tools/Keys/Keys Manager")]
		public static void Open()
		{
			var window = GetWindow<KeysManagerWindow>("Keys Manager");
			window.minSize = new Vector2(560f, 420f);
			window.Show();
		}

		private void OnEnable()
		{
			KeysBackend.EnsureInitialized();
		}

		private void OnGUI()
		{
			DrawToolbar();

			if (_activeTab == Tab.Browser)
			{
				DrawBrowserTab();
			}
			else
			{
				DrawValidatorTab();
			}
		}

		private void DrawToolbar()
		{
			EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

			if (GUILayout.Toggle(_activeTab == Tab.Browser, "Browser", EditorStyles.toolbarButton, GUILayout.Width(80)))
			{
				_activeTab = Tab.Browser;
			}

			if (GUILayout.Toggle(_activeTab == Tab.Validator, "Validator", EditorStyles.toolbarButton, GUILayout.Width(80)))
			{
				_activeTab = Tab.Validator;
			}

			GUILayout.FlexibleSpace();

			if (GUILayout.Button("Refresh Index", EditorStyles.toolbarButton, GUILayout.Width(95)))
			{
				KeysBackend.Rebuild();
			}

			if (GUILayout.Button("Generate Code", EditorStyles.toolbarButton, GUILayout.Width(100)))
			{
				KeyCollectionCodeGenerator.Generate();
			}

			if (GUILayout.Button("Settings", EditorStyles.toolbarButton, GUILayout.Width(65)))
			{
				SettingsService.OpenProjectSettings("Project/Keys");
			}

			EditorGUILayout.EndHorizontal();
		}

		private void DrawBrowserTab()
		{
			EditorGUILayout.BeginHorizontal();
			var searchStyle = GUI.skin.FindStyle("ToolbarSearchTextField") ?? EditorStyles.textField;
			_search = EditorGUILayout.TextField(_search, searchStyle);
			if (!string.IsNullOrEmpty(_search) && GUILayout.Button("×", GUILayout.Width(22)))
			{
				_search = string.Empty;
				GUI.FocusControl(null);
			}
			EditorGUILayout.EndHorizontal();

			EditorGUILayout.Space(4);

			var owners = KeyCollectionOwnerIndexer.GetAllAssets();
			_browserScroll = EditorGUILayout.BeginScrollView(_browserScroll, GUILayout.ExpandHeight(true));

			int shownCollections = 0;
			for (int i = 0; i < owners.Count; i++)
			{
				var owner = owners[i];
				if (owner == null)
				{
					continue;
				}

				var pathStr = BuildPath(owner);
				var unityObj = owner.GetOwner();
				var ownerName = unityObj != null ? unityObj.name : owner.GetType().Name;
				var groupKey = $"{pathStr}|{ownerName}|{i}";

				if (!_groupFoldouts.TryGetValue(groupKey, out var expanded))
				{
					expanded = true;
				}

				var matchingKeys = new List<KeyTag>();
				foreach (var key in owner.GetAllKeys())
				{
					if (key.IsEmpty())
					{
						continue;
					}

					if (string.IsNullOrEmpty(_search) ||
					    FuzzySearch.FuzzyMatch(_search, key.Value) ||
					    FuzzySearch.FuzzyMatch(_search, pathStr))
					{
						matchingKeys.Add(key);
					}
				}

				if (!string.IsNullOrEmpty(_search) && matchingKeys.Count == 0)
				{
					continue;
				}

				shownCollections++;
				EditorGUILayout.BeginVertical(EditorStyles.helpBox);

				EditorGUILayout.BeginHorizontal();
				expanded = EditorGUILayout.Foldout(expanded, $"📁 {(string.IsNullOrEmpty(pathStr) ? "Root" : pathStr)}  ({ownerName} — {matchingKeys.Count})", true, EditorStyles.foldoutHeader);
				_groupFoldouts[groupKey] = expanded;

				if (unityObj != null && GUILayout.Button("Select", EditorStyles.miniButton, GUILayout.Width(52)))
				{
					EditorGUIUtility.PingObject(unityObj);
					Selection.activeObject = unityObj;
				}
				EditorGUILayout.EndHorizontal();

				if (expanded)
				{
					EditorGUI.indentLevel++;
					for (int k = 0; k < matchingKeys.Count; k++)
					{
						var key = matchingKeys[k];
						EditorGUILayout.BeginHorizontal();

						EditorGUILayout.LabelField(key.Value, EditorStyles.boldLabel, GUILayout.MinWidth(120));
						GUILayout.FlexibleSpace();
						EditorGUILayout.LabelField(key.Id.Hash.ToString(), EditorStyles.miniLabel, GUILayout.Width(86));

						if (GUILayout.Button("Copy", EditorStyles.miniButton, GUILayout.Width(44)))
						{
							EditorGUIUtility.systemCopyBuffer = key.Value;
						}

						if (GUILayout.Button("Usages", EditorStyles.miniButton, GUILayout.Width(54)))
						{
							FindUsages(key, string.IsNullOrEmpty(pathStr) ? key.Value : $"{pathStr} / {key.Value}");
						}

						EditorGUILayout.EndHorizontal();
					}
					EditorGUI.indentLevel--;
				}

				EditorGUILayout.EndVertical();
			}

			if (shownCollections == 0)
			{
				EditorGUILayout.HelpBox("No matching key collections found.", MessageType.Info);
			}

			EditorGUILayout.EndScrollView();

			if (!_usageTargetTag.IsEmpty())
			{
				DrawUsagesPanel();
			}
		}

		private void DrawUsagesPanel()
		{
			EditorGUILayout.BeginVertical(EditorStyles.helpBox, GUILayout.MaxHeight(160f));

			EditorGUILayout.BeginHorizontal();
			EditorGUILayout.LabelField($"Usages of '{_usageTargetPath}' (#{_usageTargetTag.Id.Hash}): {_foundUsagePaths.Count}", EditorStyles.boldLabel);
			if (GUILayout.Button("Close", GUILayout.Width(52)))
			{
				_usageTargetTag = KeyTag.Empty;
				_foundUsagePaths.Clear();
			}
			EditorGUILayout.EndHorizontal();

			_usagesScroll = EditorGUILayout.BeginScrollView(_usagesScroll);
			if (_foundUsagePaths.Count == 0)
			{
				EditorGUILayout.LabelField("No serialized asset/prefab/scene references found.", EditorStyles.miniLabel);
			}
			else
			{
				for (int i = 0; i < _foundUsagePaths.Count; i++)
				{
					var assetPath = _foundUsagePaths[i];
					EditorGUILayout.BeginHorizontal();
					EditorGUILayout.LabelField(assetPath, EditorStyles.miniLabel);
					if (GUILayout.Button("Ping", EditorStyles.miniButton, GUILayout.Width(44)))
					{
						var obj = AssetDatabase.LoadMainAssetAtPath(assetPath);
						if (obj != null)
						{
							EditorGUIUtility.PingObject(obj);
							Selection.activeObject = obj;
						}
					}
					EditorGUILayout.EndHorizontal();
				}
			}
			EditorGUILayout.EndScrollView();
			EditorGUILayout.EndVertical();
		}

		private void DrawValidatorTab()
		{
			EditorGUILayout.Space(6);
			if (GUILayout.Button("Run Project Validation", GUILayout.Height(30)))
			{
				RunValidation();
			}

			EditorGUILayout.Space(6);

			if (!_hasValidated)
			{
				EditorGUILayout.HelpBox(
					"Scans all collections and YAML assets (.asset, .prefab, .unity) for duplicate KeyIds, codegen identifier collisions, and broken/orphaned KeyId references.",
					MessageType.Info);
				return;
			}

			_validatorScroll = EditorGUILayout.BeginScrollView(_validatorScroll);

			if (_duplicateHashes.Count == 0 && _codegenCollisions.Count == 0 && _brokenReferences.Count == 0)
			{
				EditorGUILayout.HelpBox("No issues found! All KeyIds, codegen identifiers, and asset references are valid.", MessageType.Info);
			}

			if (_duplicateHashes.Count > 0)
			{
				EditorGUILayout.LabelField($"Duplicate KeyIds ({_duplicateHashes.Count})", EditorStyles.boldLabel);
				for (int i = 0; i < _duplicateHashes.Count; i++)
				{
					EditorGUILayout.HelpBox($"Duplicate KeyId hash: {_duplicateHashes[i]}", MessageType.Error);
				}
			}

			if (_codegenCollisions.Count > 0)
			{
				EditorGUILayout.LabelField($"CodeGen Identifier Collisions ({_codegenCollisions.Count})", EditorStyles.boldLabel);
				for (int i = 0; i < _codegenCollisions.Count; i++)
				{
					EditorGUILayout.HelpBox(_codegenCollisions[i], MessageType.Error);
				}
			}

			if (_brokenReferences.Count > 0)
			{
				EditorGUILayout.LabelField($"Broken / Orphaned Key References ({_brokenReferences.Count})", EditorStyles.boldLabel);
				for (int i = 0; i < _brokenReferences.Count; i++)
				{
					var (assetPath, hash) = _brokenReferences[i];
					EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
					EditorGUILayout.LabelField($"{assetPath}  →  missing Hash: {hash}");
					if (GUILayout.Button("Ping", GUILayout.Width(48)))
					{
						var obj = AssetDatabase.LoadMainAssetAtPath(assetPath);
						if (obj != null)
						{
							EditorGUIUtility.PingObject(obj);
							Selection.activeObject = obj;
						}
					}
					EditorGUILayout.EndHorizontal();
				}
			}

			EditorGUILayout.EndScrollView();
		}

		private void FindUsages(KeyTag tag, string displayPath)
		{
			_usageTargetTag = tag;
			_usageTargetPath = displayPath;
			_foundUsagePaths.Clear();

			string needle = $"Hash: {tag.Id.Hash}";
			foreach (var file in EnumerateProjectYamlAssets())
			{
				foreach (var line in File.ReadLines(file))
				{
					if (line.Contains(needle, StringComparison.Ordinal))
					{
						_foundUsagePaths.Add(file.Replace('\\', '/'));
						break;
					}
				}
			}
		}

		private void RunValidation()
		{
			_hasValidated = true;
			_duplicateHashes.Clear();
			_codegenCollisions.Clear();
			_brokenReferences.Clear();

			KeysBackend.Rebuild();

			foreach (var dup in KeyCollectionOwnerIndexer.GetDuplicateKeyIds())
			{
				_duplicateHashes.Add(dup);
			}

			_codegenCollisions.AddRange(KeyCollectionCodeGenerator.FindIdentifierCollisions());

			var validHashes = new HashSet<int>();
			var owners = KeyCollectionOwnerIndexer.GetAllAssets();
			for (int i = 0; i < owners.Count; i++)
			{
				foreach (var pathNode in owners[i].GetAllPaths())
				{
					if (!pathNode.IsEmpty())
					{
						validHashes.Add(pathNode.Id.Hash);
					}
				}

				foreach (var key in owners[i].GetAllKeys())
				{
					if (!key.IsEmpty())
					{
						validHashes.Add(key.Id.Hash);
					}
				}
			}

			foreach (var file in EnumerateProjectYamlAssets())
			{
				string prevLine = string.Empty;
				foreach (var line in File.ReadLines(file))
				{
					int idx = line.IndexOf("Hash:", StringComparison.Ordinal);
					if (idx >= 0)
					{
						bool isIdValueField = prevLine.Contains("IdValue:", StringComparison.Ordinal);
						if (!isIdValueField)
						{
							var span = line.AsSpan(idx + 5).Trim();
							if (int.TryParse(span, out var hash) && hash != 0 && !validHashes.Contains(hash))
							{
								var normalized = file.Replace('\\', '/');
								if (!_brokenReferences.Exists(b => b.assetPath == normalized && b.hash == hash))
								{
									_brokenReferences.Add((normalized, hash));
								}
							}
						}
					}

					prevLine = line;
				}
			}
		}

		private static IEnumerable<string> EnumerateProjectYamlAssets()
		{
			if (!Directory.Exists("Assets"))
			{
				yield break;
			}

			var extensions = new[] { "*.asset", "*.prefab", "*.unity" };
			for (int e = 0; e < extensions.Length; e++)
			{
				foreach (var file in Directory.EnumerateFiles("Assets", extensions[e], SearchOption.AllDirectories))
				{
					yield return file;
				}
			}
		}

		private static string BuildPath(IKeyCollectionOwner owner)
		{
			var parts = new List<string>();
			foreach (var node in owner.GetAllPaths())
			{
				if (!node.IsEmpty() && !string.IsNullOrEmpty(node.Value))
				{
					parts.Add(node.Value);
				}
			}

			return string.Join(" / ", parts);
		}
	}
}
