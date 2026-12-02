using System;
using System.Collections.Generic;
using EgorLin.Keys.Ids;
using UnityEngine;
#if UNITY_EDITOR
using Object = UnityEngine.Object;
#endif

namespace EgorLin.Keys.Collections.Data
{
    [Serializable]
    public abstract class KeySelectorCollectionBase
    {
#if UNITY_EDITOR
        [SerializeField] internal bool isSpecificCollection;
        [SerializeField] internal Object specificCollection;
#endif

        internal abstract KeySelectorEntryCollectionBase EntriesBase { get; }
    }

    [Serializable]
    public class KeySelectorCollection<T> : KeySelectorCollectionBase, ISerializationCallbackReceiver
    {
        [SerializeField] private KeySelectorEntryCollection<T> _keys = new();
        [NonSerialized] private Dictionary<int, T> _valuesMap;
        [NonSerialized] private Dictionary<KeyId, T> _keyMap;

        public KeySelectorEntry<T>[] Keys
        {
            get
            {
                EnsureEntries();
                return _keys.Values;
            }
        }

        public Dictionary<int, T> ValuesMap => BuildMap();
        public IReadOnlyDictionary<KeyId, T> KeyMap => BuildKeyMap();
        public int Count => Keys.Length;

        internal override KeySelectorEntryCollectionBase EntriesBase => _keys;

        public T this[KeyId id] => GetValue(id);

        public T GetValue(KeyId id)
        {
            return ValuesMap[id];
        }

        public bool TryGetValue(KeyId id, out T value)
        {
            return ValuesMap.TryGetValue(id, out value);
        }

        public T GetValueOrDefault(KeyId id, T fallback = default)
        {
            return ValuesMap.TryGetValue(id, out var value) ? value : fallback;
        }

        public bool ContainsKey(KeyId id)
        {
            return ValuesMap.ContainsKey(id);
        }

        public void InvalidateCache()
        {
            _valuesMap = null;
            _keyMap = null;
        }

        public void OnBeforeSerialize()
        {
        }

        public void OnAfterDeserialize()
        {
            EnsureEntries();
            InvalidateCache();
        }

        private void EnsureEntries()
        {
            _keys ??= new KeySelectorEntryCollection<T>();
            _keys.Values ??= Array.Empty<KeySelectorEntry<T>>();
        }

        private Dictionary<int, T> BuildMap()
        {
            if (_valuesMap != null)
            {
                return _valuesMap;
            }

            var values = Keys;
            _valuesMap = new Dictionary<int, T>(values.Length);

            for (int i = 0; i < values.Length; i++)
            {
                var keyValue = values[i];
                if (keyValue == null || keyValue.Key == null)
                {
                    continue;
                }

                _valuesMap[keyValue.Key.ID] = keyValue.Value;
            }

            return _valuesMap;
        }

        private Dictionary<KeyId, T> BuildKeyMap()
        {
            if (_keyMap != null)
            {
                return _keyMap;
            }

            var values = Keys;
            _keyMap = new Dictionary<KeyId, T>(values.Length);

            for (int i = 0; i < values.Length; i++)
            {
                var keyValue = values[i];
                if (keyValue == null || keyValue.Key == null)
                {
                    continue;
                }

                _keyMap[keyValue.Key.ID] = keyValue.Value;
            }

            return _keyMap;
        }
    }
}
