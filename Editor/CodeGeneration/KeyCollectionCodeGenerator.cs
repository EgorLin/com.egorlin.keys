using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using EgorLin.Keys.Backend;
using EgorLin.Keys.Backend.Indexers.Collection;
using UnityEditor;
using UnityEngine;

namespace EgorLin.Keys.Editor.CodeGeneration
{
	public static class KeyCollectionCodeGenerator
	{
		[MenuItem("Tools/Keys/Generate Code")]
		public static void Generate()
		{
			var settings = KeyCollectionCodeGeneratorSettings.GetOrCreate();

			if (string.IsNullOrEmpty(settings.OutputFolder))
			{
				Debug.LogError("Output folder is not set in KeyCollectionCodeGeneratorSettings");
				return;
			}

			if (string.IsNullOrEmpty(settings.ClassName))
			{
				Debug.LogError("Class name is not set in KeyCollectionCodeGeneratorSettings");
				return;
			}

			KeysBackend.Rebuild();
			EnsureOutputFolderExists(settings.OutputFolder);

			var collections = LoadAllKeyCollections();
			var groupedByFirstPath = GroupCollectionsByFirstPath(collections);

			var expectedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			int writtenCount = 0;

			foreach (var group in groupedByFirstPath)
			{
				var sanitizedGroupName = SanitizeFileName(group.Key);
				var fileName = $"{settings.ClassName}.{sanitizedGroupName}.cs";
				var filePath = Path.Combine(settings.OutputFolder, fileName).Replace('\\', '/');
				expectedFiles.Add(filePath);

				var content = BuildPartialClassContent(settings, group.Value);
				if (WriteIfChanged(filePath, content))
				{
					writtenCount++;
				}
			}

			int deletedCount = CleanupObsoleteFiles(settings.OutputFolder, settings.ClassName, expectedFiles);

			if (writtenCount > 0 || deletedCount > 0)
			{
				AssetDatabase.Refresh();
			}

			Debug.Log($"Keys CodeGen complete: {groupedByFirstPath.Count} groups ({writtenCount} updated, {deletedCount} removed) in {settings.OutputFolder}");
		}

		public static List<string> FindIdentifierCollisions()
		{
			KeysBackend.EnsureInitialized();
			var collections = LoadAllKeyCollections();
			var grouped = GroupCollectionsByFirstPath(collections);
			var collisions = new List<string>();

			foreach (var group in grouped)
			{
				var seen = new Dictionary<string, KeyCollectionData>(StringComparer.Ordinal);
				foreach (var item in group.Value)
				{
					var fieldName = GenerateFlatFieldName(item);
					if (seen.TryGetValue(fieldName, out var existing))
					{
						collisions.Add($"{fieldName}: '{string.Join("/", existing.PathParts)}/{existing.KeyName}' vs '{string.Join("/", item.PathParts)}/{item.KeyName}'");
					}
					else
					{
						seen[fieldName] = item;
					}
				}
			}

			return collisions;
		}

		private static void EnsureOutputFolderExists(string folderPath)
		{
			if (!AssetDatabase.IsValidFolder(folderPath))
			{
				var folders = folderPath.Split('/');
				var currentPath = folders[0];

				for (int i = 1; i < folders.Length; i++)
				{
					var nextPath = $"{currentPath}/{folders[i]}";

					if (!AssetDatabase.IsValidFolder(nextPath))
					{
						AssetDatabase.CreateFolder(currentPath, folders[i]);
					}

					currentPath = nextPath;
				}
			}
		}

		private static List<KeyCollectionData> LoadAllKeyCollections()
		{
			var collections = KeyCollectionOwnerIndexer.GetAllAssets();
			var result = new List<KeyCollectionData>();

			foreach (var collection in collections)
			{
				foreach (var keyValue in collection.GetAllKeys())
				{
					if (keyValue.IsEmpty())
					{
						continue;
					}

					var pathParts = new List<string>();

					foreach (var pathNode in collection.GetAllPaths())
					{
						if (!pathNode.IsEmpty() && !string.IsNullOrEmpty(pathNode.Value))
						{
							pathParts.Add(pathNode.Value);
						}
					}

					result.Add(new KeyCollectionData
					{
						PathParts = pathParts,
						KeyName = keyValue.Value,
						KeyHash = keyValue.Id.Hash
					});
				}
			}

			return result;
		}

		private static Dictionary<string, List<KeyCollectionData>> GroupCollectionsByFirstPath(List<KeyCollectionData> collections)
		{
			var grouped = new Dictionary<string, List<KeyCollectionData>>(StringComparer.Ordinal);

			foreach (var collection in collections)
			{
				var firstPath = collection.PathParts.Count > 0
					? collection.PathParts[0]
					: "Root";

				if (!grouped.TryGetValue(firstPath, out var list))
				{
					list = new List<KeyCollectionData>();
					grouped[firstPath] = list;
				}

				list.Add(collection);
			}

			return grouped;
		}

		private static bool WriteIfChanged(string filePath, string content)
		{
			if (File.Exists(filePath))
			{
				var existing = File.ReadAllText(filePath, Encoding.UTF8);
				if (string.Equals(existing, content, StringComparison.Ordinal))
				{
					return false;
				}
			}

			File.WriteAllText(filePath, content, Encoding.UTF8);
			return true;
		}

		private static int CleanupObsoleteFiles(string outputFolder, string className, HashSet<string> expectedFiles)
		{
			if (!Directory.Exists(outputFolder))
			{
				return 0;
			}

			int deleted = 0;
			var files = Directory.GetFiles(outputFolder, $"{className}.*.cs");

			foreach (var file in files)
			{
				var normalized = file.Replace('\\', '/');
				if (!expectedFiles.Contains(normalized))
				{
					if (AssetDatabase.DeleteAsset(normalized))
					{
						deleted++;
					}
					else
					{
						File.Delete(normalized);
						deleted++;
					}
				}
			}

			return deleted;
		}

		internal static string BuildPartialClassContent(KeyCollectionCodeGeneratorSettings settings, List<KeyCollectionData> collections)
		{
			var builder = new StringBuilder();

			builder.AppendLine("// This file is auto-generated. Do not modify manually.");
			builder.AppendLine("// Generated by KeyCollectionCodeGenerator");
			builder.AppendLine();

			if (!string.IsNullOrEmpty(settings.NamespaceKeyId))
			{
				builder.AppendLine($"using {settings.NamespaceKeyId};");
				builder.AppendLine();
			}

			bool hasNamespace = !string.IsNullOrEmpty(settings.Namespace);
			if (hasNamespace)
			{
				builder.AppendLine($"namespace {settings.Namespace}");
				builder.AppendLine("{");
			}

			var indent = hasNamespace ? "\t" : "";
			builder.AppendLine($"{indent}public static partial class {settings.ClassName}");
			builder.AppendLine($"{indent}{{");

			if (settings.UseNestedClasses)
			{
				GenerateNestedKeys(collections, builder, indent + "\t", settings.GenerateConstHashes);
			}
			else
			{
				GenerateFlatKeys(collections, builder, indent, settings.GenerateConstHashes);
			}

			builder.AppendLine($"{indent}}}");

			if (hasNamespace)
			{
				builder.AppendLine("}");
			}

			return builder.ToString();
		}

		private static void GenerateFlatKeys(List<KeyCollectionData> collections, StringBuilder builder, string indent, bool generateConstHashes)
		{
			var groupedByPath = collections
				.GroupBy(c => string.Join("/", c.PathParts))
				.OrderBy(g => g.Key, StringComparer.Ordinal);

			var usedNames = new HashSet<string>(StringComparer.Ordinal);
			var resolvedEntries = new List<(string fieldName, int hash)>();
			bool isFirstGroup = true;

			foreach (var pathGroup in groupedByPath)
			{
				if (!isFirstGroup)
				{
					builder.AppendLine();
				}
				isFirstGroup = false;

				if (!string.IsNullOrEmpty(pathGroup.Key))
				{
					builder.AppendLine($"{indent}\t// {pathGroup.Key}");
				}

				foreach (var collection in pathGroup.OrderBy(c => c.KeyName, StringComparer.Ordinal))
				{
					var fieldName = EnsureUniqueIdentifier(GenerateFlatFieldName(collection), collection.KeyHash, usedNames, pathGroup.Key, collection.KeyName);
					builder.AppendLine($"{indent}\tpublic static readonly KeyId {fieldName} = KeyId.Create({collection.KeyHash});");
					resolvedEntries.Add((fieldName, collection.KeyHash));
				}
			}

			if (generateConstHashes && resolvedEntries.Count > 0)
			{
				builder.AppendLine();
				builder.AppendLine($"{indent}\tpublic static partial class Hashes");
				builder.AppendLine($"{indent}\t{{");
				for (int i = 0; i < resolvedEntries.Count; i++)
				{
					var (fieldName, hash) = resolvedEntries[i];
					builder.AppendLine($"{indent}\t\tpublic const int {fieldName} = {hash};");
				}
				builder.AppendLine($"{indent}\t}}");
			}
		}

		private static void GenerateNestedKeys(List<KeyCollectionData> collections, StringBuilder builder, string indent, bool generateConstHashes)
		{
			var root = new NestedNode();

			foreach (var item in collections)
			{
				var current = root;
				for (int i = 0; i < item.PathParts.Count; i++)
				{
					var seg = SanitizeIdentifier(item.PathParts[i]);
					if (!current.Children.TryGetValue(seg, out var child))
					{
						child = new NestedNode();
						current.Children[seg] = child;
					}

					current = child;
				}

				current.Entries.Add(item);
			}

			WriteNestedNode(root, builder, indent, generateConstHashes);
		}

		private static void WriteNestedNode(NestedNode node, StringBuilder builder, string indent, bool generateConstHashes)
		{
			var usedNames = new HashSet<string>(StringComparer.Ordinal);
			var resolvedEntries = new List<(string fieldName, int hash)>();

			foreach (var entry in node.Entries.OrderBy(e => e.KeyName, StringComparer.Ordinal))
			{
				var name = EnsureUniqueIdentifier(SanitizeIdentifier(entry.KeyName), entry.KeyHash, usedNames, string.Join("/", entry.PathParts), entry.KeyName);
				builder.AppendLine($"{indent}public static readonly KeyId {name} = KeyId.Create({entry.KeyHash});");
				resolvedEntries.Add((name, entry.KeyHash));
			}

			if (generateConstHashes && resolvedEntries.Count > 0)
			{
				builder.AppendLine();
				builder.AppendLine($"{indent}public static partial class Hashes");
				builder.AppendLine($"{indent}{{");
				for (int i = 0; i < resolvedEntries.Count; i++)
				{
					var (fieldName, hash) = resolvedEntries[i];
					builder.AppendLine($"{indent}\tpublic const int {fieldName} = {hash};");
				}
				builder.AppendLine($"{indent}}}");
			}

			foreach (var childPair in node.Children.OrderBy(p => p.Key, StringComparer.Ordinal))
			{
				if (resolvedEntries.Count > 0)
				{
					builder.AppendLine();
				}

				var className = childPair.Key;
				if (usedNames.Contains(className) || className == "Hashes")
				{
					className = "_" + className;
				}

				builder.AppendLine($"{indent}public static partial class {className}");
				builder.AppendLine($"{indent}{{");
				WriteNestedNode(childPair.Value, builder, indent + "\t", generateConstHashes);
				builder.AppendLine($"{indent}}}");
			}
		}

		private static string EnsureUniqueIdentifier(string candidate, int hash, HashSet<string> usedNames, string pathContext, string rawKeyName)
		{
			if (usedNames.Add(candidate))
			{
				return candidate;
			}

			var disambiguated = $"{candidate}_{unchecked((uint)hash):X8}";
			Debug.LogError($"[KeyCollectionCodeGenerator] Identifier collision '{candidate}' for '{pathContext}/{rawKeyName}'. Emitting '{disambiguated}'.");
			usedNames.Add(disambiguated);
			return disambiguated;
		}

		internal static string GenerateFlatFieldName(KeyCollectionData collection)
		{
			var parts = new List<string>(collection.PathParts.Count + 1);
			for (int i = 0; i < collection.PathParts.Count; i++)
			{
				parts.Add(SanitizeIdentifier(collection.PathParts[i]));
			}

			parts.Add(SanitizeIdentifier(collection.KeyName));
			return string.Join("_", parts);
		}

		public static string SanitizeIdentifier(string input)
		{
			if (string.IsNullOrEmpty(input))
			{
				return "Invalid";
			}

			var sanitized = Regex.Replace(input, @"[^a-zA-Z0-9_]", "_");
			var pascal = ToPascalCase(sanitized);

			if (string.IsNullOrEmpty(pascal))
			{
				return "Invalid";
			}

			if (char.IsDigit(pascal[0]))
			{
				pascal = "_" + pascal;
			}

			return pascal;
		}

		private static string ToPascalCase(string input)
		{
			if (string.IsNullOrEmpty(input))
			{
				return input;
			}

			var parts = input.Split('_');
			var result = new StringBuilder();

			foreach (var part in parts)
			{
				if (string.IsNullOrEmpty(part))
				{
					continue;
				}

				result.Append(char.ToUpperInvariant(part[0]));
				if (part.Length > 1)
				{
					result.Append(part.Substring(1));
				}
			}

			return result.ToString();
		}

		private static string SanitizeFileName(string input)
		{
			var invalid = Path.GetInvalidFileNameChars();
			var sanitized = string.Join("_", input.Split(invalid, StringSplitOptions.RemoveEmptyEntries));
			return string.IsNullOrEmpty(sanitized) ? "Root" : sanitized;
		}

		internal class KeyCollectionData
		{
			public List<string> PathParts;
			public string KeyName;
			public int KeyHash;
		}

		private sealed class NestedNode
		{
			public readonly Dictionary<string, NestedNode> Children = new(StringComparer.Ordinal);
			public readonly List<KeyCollectionData> Entries = new();
		}
	}
}
