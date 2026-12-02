using System.Collections.Generic;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Owners;
using EgorLin.Keys.Tags.Data;
using UnityEngine;

namespace EgorLin.Keys.Collections.Data.Assets
{
    [CreateAssetMenu(menuName = "Keys/Keys", fileName = "Keys", order = 0)]
	public class KeyCollectionConfig : KeyCollectionConfigBase
    {
        public KeyCollection Collection = new();

        public int Count => Collection.Count;

        public override IEnumerable<IKeyCollectionOwner> GetCollections()
        {
	        yield return Collection;
        }

        public bool ContainsKey(KeyId id) => Collection.ContainsKey(id);
        public bool TryGetKeyById(KeyId id, out KeyTag tag) => Collection.TryGetKeyById(id, out tag);
        public bool TryGetKeyByName(string name, out KeyTag tag) => Collection.TryGetKeyByName(name, out tag);
        public bool TryGetIdByName(string name, out KeyId id) => Collection.TryGetIdByName(name, out id);
        public bool TryGetName(KeyId id, out string name) => Collection.TryGetName(id, out name);
    }
}
