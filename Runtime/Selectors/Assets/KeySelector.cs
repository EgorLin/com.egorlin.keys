using System;
using EgorLin.Keys.Ids;
using UnityEngine;

namespace EgorLin.Keys.Selectors.Assets
{
    [Serializable]
    public class KeySelector
    {
        [HideInInspector] [SerializeField] private KeyId id;

#if UNITY_EDITOR
        [SerializeField] public bool isSpecificCollection;
        [SerializeField] public UnityEngine.Object specificCollection;
#endif

        public KeyId ID => id;
        public bool IsEmpty => id.IsEmpty;

        public void SetKey(KeyId value)
        {
            id = value;
        }

        public static implicit operator KeyId(KeySelector selector)
        {
            return selector != null ? selector.id : KeyId.Empty;
        }
    }
}
