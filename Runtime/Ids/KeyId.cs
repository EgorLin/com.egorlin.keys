using System;
using System.Diagnostics;
using EgorLin.Keys.Utils;

namespace EgorLin.Keys.Ids
{
	[Serializable]
	[DebuggerDisplay("{ToDebugString()}")]
	public struct KeyId : IEquatable<KeyId>, IComparable<KeyId>
	{
		public int Hash;

		public static KeyId Empty => new(0);

		public bool IsEmpty => Hash == 0;

		private KeyId(string value)
		{
			Hash = HashUtils.StringToHash32(value);
		}

		private KeyId(int hash)
		{
			Hash = hash;
		}

		public bool Equals(KeyId other)
		{
			return Hash == other.Hash;
		}

		public override bool Equals(object obj)
		{
			return obj is KeyId other && Hash == other.Hash;
		}

		public override int GetHashCode()
		{
			return Hash;
		}

		public int CompareTo(KeyId other)
		{
			return Hash.CompareTo(other.Hash);
		}

		public override string ToString()
		{
			return Hash.ToString();
		}

		public string ToDebugString()
		{
#if UNITY_EDITOR
			if (IsEmpty)
			{
				return "Empty (0)";
			}

			if (EgorLin.Keys.Backend.Indexers.Items.KeyItemIndexer.TryGetFullPath(this, out var path))
			{
				return $"{path} ({Hash})";
			}

			return $"Unknown ({Hash})";
#else
			return Hash.ToString();
#endif
		}

		public static bool operator ==(KeyId left, KeyId right)
		{
			return left.Hash == right.Hash;
		}

		public static bool operator !=(KeyId left, KeyId right)
		{
			return left.Hash != right.Hash;
		}

		public static implicit operator int(KeyId id)
		{
			return id.Hash;
		}

		public static KeyId Create()
		{
			int hash;
			do
			{
				var guid = Guid.NewGuid().ToString();
				hash = HashUtils.StringToHash32(guid);
			}
			while (hash == 0);

			return new KeyId(hash);
		}

		public static KeyId Create(string hashValue)
		{
			return new KeyId(hashValue);
		}

		public static KeyId Create(int hashValue)
		{
			return new KeyId(hashValue);
		}
	}
}
