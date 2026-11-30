# Native QA ProjectSettings normalization audit

The native QA file's post-Editor save is semantically equivalent for this exact
engine and settings baseline. All 41 reflected native graphics values match
before/after, and all other parsed project sections match. The three removed
keys are supported native settings, not discarded Web metadata.

This audit changes no project, candidate, native QA or engine inputs. It permits
only the demonstrated normalization/default-elision difference, not a general
exception for changed or absent graphics settings.

## Inputs and result

| Input | SHA256 |
| --- | --- |
| Frozen V2 `ProjectSettings.toml` | `1d8c1dbc63b7513c5126a4d2a61283f79f3afbc4f66054e23a859803e53c0b78` |
| Native QA post-save `ProjectSettings.toml` | `abb92ccdc9413f83dbb9ef9961a27e7d951cc37406ff47f84863f3830add4264` |
| Actual Editor-adjacent shipped `EngineSettings.toml` | `9afc40ad181de9dc77d0e32381712b48142ab0e74d0527b2afdcde17e60d7b50` |
| Actual QA `userdata-rerun/UserSettings.toml` | `757478e8fea3fa0ef2f9a66bf89ef0b7ae880d6d3206ce7f0953ff4f26ae2fbe` |

The first two files are respectively beneath
`.temp/workshop-flow-candidate-20261201-compact-party/game/` and
`.temp/workshop-flow-native-qa-20261201-compact-party/game/`. The shipped file is
`C:/Users/alexm/source/repos/AetherCore/build/vs2026-msvc/src/app/Release/data/config/EngineSettings.toml`.
Its graphics block specifies only VSync, FXAA and async compute. The actual QA
user file has no settings overrides. The native runtime log names these exact
shipped/project paths and has no user-override load at startup; a global
AppData user file is not the relevant baseline for this isolated app.

| Removed project key | Authored before | Compiled default | Actual shipped baseline | Effective after |
| --- | --- | --- | --- | --- |
| gtao | true | true | true | true |
| reflections | true | true | true | true |
| volumetrics | true | true | true | true |

Every remaining authored graphics value is identical after case normalization,
including `autoExposure=false`, exposure 0.9 and the existing grade, bloom,
contact shadows, GTAO radius/strength and reflection roughness/intensity values.
The source-derived comparison covers the complete 41-field graphics map, with
native float32 conversion, rather than comparing only these three booleans.

## Actual native source contracts

Paths/lines below refer to the qualified working SDK at
`C:/Users/alexm/source/repos/AetherCore`.

- `src/engine/utils/EngineSettings.hpp`:106/129/155 set the three compiled
  defaults true;338/352/356 register their real native reflected keys.
- `src/engine/utils/TextIni.cpp`:38 lowercases parsed TOML keys.
  `EngineSettings.cpp`:195/207 applies known reflected fields by lowercase key.
  Thus casing and serialized ordering do not change their native meaning.
- `EngineSettings.cpp`:455–499 loads compiled defaults, actual shipped file,
  project and optional user layer in that order. The shipped snapshot at474 is
  retained as the baseline for project persistence.
- `src/editor/debug/EditorProjectManager.cpp`:566/572/573 loads those layers,
  binds the current project and calls ApplyAll.
- `src/engine/utils/SettingsService.cpp`:123/137/165 sends volumetrics,
  reflections and GTAO booleans to the native renderer. They are not ignored.
- `EngineSettings.cpp`:325/363–375 saves only project-homed fields and explicitly
  erases a project key when its formatted effective value equals the shipped
  baseline. Otherwise the typed value is written. `TomlConfig.cpp`:31–40/43–85
  preserves parsed values while rewriting normalized keys/order.
- `SettingsService.cpp`:347/356 invokes that project saver with `m_shipped`.
  `src/app/Application.cpp`:167/171 calls settings Save during persistence-enabled
  application destruction. This accounts for the post-quit normalized file.

The QA project file was written at 2026-11-30T17:28:09.191978Z, after the last of
the seven accepted captures at 17:25:28.129612Z. The runtime log records the user
settings save at 17:28:09. Source callers and timing agree: this was shutdown
normalization, not a changed look preceding the captures.

## Validation and bounded recorder rule

The actual existing production parser tests ran CPU-only:

```powershell
rtk proxy ./tests/Release/EngineTests.exe --source-file=*EngineSettingsTests.cpp --no-colors
```

Result: 31 cases and 319 assertions passed. This includes real LoadLayered and
SaveProjectOverrides tests for project layers and removal of values restored to
the engine default. The complete actual-file maps were compared independently
from the source-derived reflected whitelist/defaults; this is not represented
as a new binary EngineSettingsIO invocation on those two files.

A recorder may accept this exact difference only after checking all of:

1. Normalized graphics keys exist in the real native reflected whitelist.
2. The only missing keys are gtao/reflections/volumetrics, authored true, and the
   actual compiled/shipped baseline resolves each to true.
3. All surviving graphics values and every non-graphics parsed value match.
4. Full layered effective maps match, including the actual QA user settings.
5. Raw hashes, engine contract-source hashes and the normalization exception are
   retained alongside the original strict input inventory.

Machine evidence:
`logs/workshop-native-project-settings-semantics-20261201.json`, SHA256
`fc25262ed895787c3e3c2c0e1230d95ff9542698cd8d9a458eb7c65fc226e133`.
It includes both full effective maps, 41-key whitelist, actual baseline maps,
input/source hashes and timestamps. Ignored helper:
`.temp/audit-native-project-settings.py`. The separate `.slnx` SDK-path binding
exception is outside this audit and is handled by the aggregate recorder owner.
