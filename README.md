# Oathmere

A small online role-playing game set around a village at dusk, for Windows and the browser. It is made with [AetherCore](https://github.com/AlexMollard/AetherCore).

This is a playable prototype. There is no public server, so you host your own world.

![A traveller in iron armour beside a campfire in the village of Willowmere](docs/images/oathmere-village.webp)

## Features

- Nine skills: Woodcutting, Mining, Fishing, Cooking, Smithing, Leatherworking, Fletching, Firemaking and Combat
- Tools, bows and armour to make, in copper, iron, steel and leather
- Creatures to fight, including the Mire Warden, a boss that players can take on together
- Quests, chat and parties of up to four
- Windows and browser players in the same world

![The Firemaking guide open beside the skills panel, showing what each level unlocks](docs/images/oathmere-skills.webp)

## Build and run

You need Python 3.12 or newer, and [the engine's build tools](https://github.com/AlexMollard/AetherCore#quick-start).

```powershell
git clone --recurse-submodules https://github.com/AlexMollard/Oathmere
cd Oathmere
python tools/build.py build-engine
python tools/build.py build-server
python tools/build.py publish-web
powershell -NoProfile -ExecutionPolicy Bypass -File Start-World.ps1
```

Then open **http://127.0.0.1:18991/** in a browser with WebGPU. `Stop-World.ps1` saves and stops the world.

For the Windows client, run `python tools/build.py publish-native`. For Linux, LAN play and every option, see [building and hosting](docs/building-and-hosting.md).

## Tests

```powershell
python tools/build.py test
```

This runs the server, client, animation and art tests. GitHub workflows only run when started by hand.

## Repository layout

| Path | Contents |
|---|---|
| `game/` | C# client, scenes and assets |
| `server/` | C++ server, which decides movement, combat, items and quests, and saves the world |
| `tools/` | Python tools for building, hosting and generating the world and art |
| `client-tests/`, `animation-tests/` | Client and animation tests |
| `third_party/` | Original art files and their licences |
| `engine/AetherCore/` | The engine, pinned as a submodule |

## Documentation

- **Playing:** [controls](CLIENT.md), [skills and recipes](docs/skills-and-unlocks.md), [first quest](docs/gameplay/a-light-in-the-mire.md), [parties and chat](docs/gameplay/social-world.md)
- **Running a world:** [building and hosting](docs/building-and-hosting.md), [server and protocol](server/README.md)
- **Development:** [engine workflow](docs/engine-workflow.md), [how it was built](https://alexmollard.github.io/AetherCore/articles/online-world.html)

## Credits

- Characters, trees and animations by [Quaternius](https://quaternius.com), with tools, props and animations by [Kay Lousberg](https://kaylousberg.com) (CC0)
- Castle and nature pieces by [Kenney](https://kenney.nl), and textures from [Poly Haven](https://polyhaven.com) (CC0)
- Cinzel, Metamorphous and Source Sans 3 under the [SIL Open Font License](game/assets/fonts)
- Faces and hair adapted from the project's own characters, made in VRoid Studio
- Some item icons and textures were made with an image generator, as [recorded here](docs/art/2026-11-08-generated-asset-provenance.json)

The original files and their licences are in [`third_party/`](third_party).
