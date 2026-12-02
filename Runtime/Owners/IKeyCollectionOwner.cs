using System.Collections.Generic;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Tags.Data;
#if UNITY_EDITOR
using UnityEngine;
#endif

namespace EgorLin.Keys.Owners
{
	public interface IKeyCollectionOwner
	{
		IEnumerable<KeyTag> GetAllPaths();
		IEnumerable<KeyTag> GetAllKeys();
		KeyTag GetKeyById(KeyId id);
		KeyTag GetKeyByIdValue(KeyId id);
		bool TryGetPathByIndex(int index, out KeyTag key);
#if UNITY_EDITOR
		void ValidateKeys();
		void SetOwner(Object owner);
		Object GetOwner();
		bool HasOwner();
#endif
	}
}
