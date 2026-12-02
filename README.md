# EgorLin Keys (`com.egorlin.keys`)

A lightweight, rename-safe identifier system for Unity. It replaces fragile string keys and rigid enums with a unified key workflow across ScriptableObjects, prefabs, and runtime code—with zero external dependencies and clean player builds.

---

## Installation

Add via **Unity Package Manager → Add package from git URL** (Unity `6000.3+`):

```
https://github.com/egorlin/com.egorlin.keys.git#1.2.0
```

---

## First-Time Setup

1. Open **Edit → Project Settings → Keys** (auto-creates `Assets/Settings/KeyCollectionCodeGeneratorSettings.asset`).
2. Set `OutputFolder` (e.g. `Assets/Scripts/Generated/Keys`), `ClassName` (`Keys`), `Namespace`, and keep `NamespaceKeyId` as `EgorLin.Keys.Ids`.
3. Create a key registry via **Assets → Create → Keys → Keys**, add path segments and keys.
4. Click **Generate Keys** (or **Tools → Keys → Generate Code**) to generate static `KeyId` classes.

---

## Quick Start & Runtime API

### Referencing Keys (`KeyId` & `KeySelector`)

Prefer `[KeyFilter]` on raw `KeyId` fields for new code—zero wrapper overhead and zero serialized asset references:

```csharp
using EgorLin.Keys.Attributes;
using EgorLin.Keys.Ids;
using EgorLin.Keys.Selectors.Assets;
using UnityEngine;

public class SoundButton : MonoBehaviour
{
    [SerializeField, KeyFilter("sounds/ids")] private KeyId clickSound;
    [SerializeField, KeyFilter(typeof(ConfigSounds))] private KeyId hoverSound;

    // Optional KeySelector wrapper (implicit conversion to KeyId)
    [SerializeField] private KeySelector fallbackSound;
}
```

### Key Registries (`KeyCollectionConfig`)

Create via **Assets → Create → Keys → Keys**.

```csharp
if (productsConfig.TryGetName(productId, out string name)) { ... }
if (productsConfig.TryGetIdByName("cherry", out KeyId cherryId)) { ... }
bool exists = productsConfig.ContainsKey(productId);
```

### Key-to-Value Maps (`KeyObjectCollectionConfig<T>` & `KeySelectorCollection<T>`)

- **`KeyObjectCollectionConfig<T>`** (e.g. `KeyCollectionSpriteConfig`): keys own their values inline.
- **`KeySelectorCollectionConfig<T>` / `KeySelectorCollection<T>`** (e.g. `KeySelectorSpriteConfig`): maps keys from another collection to `Sprite`, `Material`, `long`, etc.

```csharp
if (soundsConfig.TryGetValue(soundId, out var settings)) { ... }
var sprite = spriteMap.GetValueOrDefault(itemId);

foreach (var (currencyId, amount) in initConfig.Collection.KeyMap)
    economyService.Set(currencyId, amount);
```

---

## Editor Workflows

### 1. Key Collection Authoring
![Collection Inspector](Documentation~/images/collection-inspector.png)

- Organize keys with path segments, add single or comma-separated bulk keys inline, and rename inline without breaking references.
- Native `Ctrl+Z` / `Ctrl+Y` Undo, automatic per-asset saving, and 1-click **Regenerate Duplicate IDs** when assets are duplicated.

### 2. Selector Mapping Tables (`KeySelectorCollection<T>`)
![Selector Collection Table](Documentation~/images/selector-table.png)

- Enable the header's specific-collection toggle for a compact 2-column `[Key] | [Value]` table with search, coverage badge, and **+ Fill Missing**.

### 3. Compact Picker & Fuzzy Search
![Search Picker](Documentation~/images/search-picker.png)

- Single-line `KeyId` / `KeySelector` fields open an anchored, keyboard-first picker (`↑`/`↓`, `Enter`, `Esc`) with fuzzy path+name ranking, **Recently Used**, and **+ Quick Create**.

### 4. Keys Manager, Validator & Codegen
![Keys Manager](Documentation~/images/keys-manager.png)

- **Tools → Keys → Keys Manager**: Browse all collections, run **Usages** scans across `.asset`/`.prefab`/`.unity` files, and validate duplicate IDs, codegen collisions, and broken references.
- **Edit → Project Settings → Keys** & **Tools → Keys → Generate Code**: Generates static `KeyId` classes with opt-in `GenerateConstHashes` (for `switch`) and `UseNestedClasses` (`Keys.Tiles.Types.Production`).

---

## Build & Performance Notes

- **Player Builds**: Editor indexers, `KeysEditorUtility`, `owner`, and `specificCollection` selector fields are stripped via `#if UNITY_EDITOR`.
- **Runtime Lookups**: Lazy, pre-sized dictionaries (`O(1)`) with automatic cache invalidation on deserialization.
- **Editor Indexing**: Incremental updates via `TypeCache` and `AssetPostprocessor` (no full-project asset scans).

---

## License

MIT — see [LICENSE.md](LICENSE.md).
