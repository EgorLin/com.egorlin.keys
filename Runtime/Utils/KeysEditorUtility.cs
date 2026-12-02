#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using EgorLin.Keys.Backend;
using EgorLin.Keys.Backend.Indexers.Collection;
using EgorLin.Keys.Backend.Indexers.Items;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Owners;
using EgorLin.Keys.Tags.Data;
using UnityEditor;

namespace EgorLin.Keys.Utils
{
	public static class KeysEditorUtility
	{
		public static bool TryGetTag(KeyId id, out KeyTag tag)
		{
			KeysBackend.EnsureInitialized();
			return KeyItemIndexer.TryGetValue(id, out tag);
		}

		public static bool TryGetOwner(KeyId id, out IKeyCollectionOwner owner)
		{
			KeysBackend.EnsureInitialized();
			return KeyCollectionOwnerIndexer.TryGet(id, out owner);
		}

		public static bool TryGetFullPath(KeyId id, out string fullPath, string separator = " / ")
		{
			KeysBackend.EnsureInitialized();
			return KeyItemIndexer.TryGetFullPath(id, out fullPath, separator);
		}

		public static KeyId GetKeyId(SerializedProperty property)
		{
			if (property == null)
			{
				return KeyId.Empty;
			}

			// Direct KeyId property
			var directHash = property.FindPropertyRelative(nameof(KeyId.Hash));
			if (directHash != null)
			{
				return KeyId.Create(directHash.intValue);
			}

			// KeySelector property
			var idProp = property.FindPropertyRelative("id");
			var hashProp = idProp?.FindPropertyRelative(nameof(KeyId.Hash));
			return hashProp != null ? KeyId.Create(hashProp.intValue) : KeyId.Empty;
		}

		public static bool SetKeyId(SerializedProperty property, KeyId id)
		{
			if (property == null)
			{
				return false;
			}

			var hashProp = property.FindPropertyRelative(nameof(KeyId.Hash));
			if (hashProp == null)
			{
				var idProp = property.FindPropertyRelative("id");
				hashProp = idProp?.FindPropertyRelative(nameof(KeyId.Hash));
			}

			if (hashProp == null)
			{
				return false;
			}

			hashProp.intValue = id.Hash;
			property.serializedObject?.ApplyModifiedProperties();
			return true;
		}

		public static string GetGeneratedIdentifier(KeyId id)
		{
			if (!TryGetOwner(id, out var owner) || !TryGetTag(id, out var tag))
			{
				return string.Empty;
			}

			var parts = new List<string>();
			foreach (var pathNode in owner.GetAllPaths())
			{
				if (!pathNode.IsEmpty() && !string.IsNullOrEmpty(pathNode.Value))
				{
					parts.Add(SanitizeIdentifier(pathNode.Value));
				}
			}

			parts.Add(SanitizeIdentifier(tag.Value));
			return string.Join("_", parts);
		}

		public static string SanitizeIdentifier(string input)
		{
			if (string.IsNullOrEmpty(input))
			{
				return "Invalid";
			}

			var sanitized = Regex.Replace(input, @"[^a-zA-Z0-9_]", "_");
			var parts = sanitized.Split('_');
			var result = new StringBuilder();

			for (int i = 0; i < parts.Length; i++)
			{
				var part = parts[i];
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

			if (result.Length == 0)
			{
				return "Invalid";
			}

			if (char.IsDigit(result[0]))
			{
				result.Insert(0, '_');
			}

			return result.ToString();
		}
	}
}
#endif
