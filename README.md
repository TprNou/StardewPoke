# StardewPoke

> Collect, train, and battle with Pokemon in the world of Stardew Valley!

StardewPoke is a Stardew Valley mod built on [SMAPI](https://smapi.io/) that fully integrates the Pokemon system into Stardew Valley. The battle engine is powered by [Pokemon Showdown](https://github.com/smogon/pokemon-showdown), embedded and run inside C# via [ClearScript](https://github.com/microsoft/ClearScript) (V8), delivering an authentic Pokemon battle experience.

## Feature Overview

- **Pokemon Collecting** - Discover and catch wild Pokemon in every corner of Stardew Valley
- **Pokemon Training** - Have Pokemon follow you on adventures and level them up through battles
- **Pokemon Battles** - Full battle system based on the Pokemon Showdown engine, including moves, abilities, natures, items, and all other mechanics
- **Pokedex** - Record every species you encounter
- **PC Storage** - Manage and switch your Pokemon team using a PC
- **Trainer Battles** - Battle against randomly generated NPC trainers with AI
- **Multiplayer Battles** - Battle against other players (in development)
- **Multi-language Support** - Built-in Chinese/English internationalization

## Technical Architecture

```
StardewPoke
├── src/                        # C# mod source code (.NET 6.0)
│   ├── Core/                   # Mod entry, config, resource cache
│   ├── Battle/                 # Battle manager, Pokemon entity, sprite loader
│   ├── Showdown/               # Pokemon Showdown bridge layer (ClearScript V8)
│   ├── Companions/             # Pokemon following system
│   ├── Summoners/              # Wild Pokemon spawning and summoning
│   ├── Menus/                  # Battle UI, team config, Pokedex UI
│   ├── Storage/                # Pokemon persistent storage, Pokedex data
│   ├── Pathfinding/            # A* pathfinding (Pokemon entity movement)
│   ├── Sprites/                # Sprite animations
│   ├── Assets/                 # Asset injection (Content Patcher)
│   ├── I18n/                   # Battle text internationalization
│   └── Resources/              # Pokemon sprites, data resources
├── data/                       # Pokemon Showdown data files (TypeScript)
├── tools/                      # Build tools and Pokemon Showdown runtime
│   ├── showdown/               # PS runtime (distributed with the mod)
│   ├── ShowdownC/              # Standalone Showdown bridge test project
│   ├── ps-battle-adapter.js    # Battle adapter script
│   ├── ImageSizeCounter.py     # Sprite size counting tool
│   ├── ReorderFrames.py        # Sprite frame reordering tool
│   └── ShrinkPngs.ps1         # PNG compression tool
├── i18n/                       # Internationalization translation files
├── config/                     # Mod runtime configuration
└── merge_i18n.py               # i18n merge script
```

### Core Tech Stack

| Component | Technology |
|-----------|-------------|
| Mod Framework | SMAPI 3.0+ |
| Runtime | .NET 6.0 |
| Battle Engine | Pokemon Showdown (JavaScript) |
| JS Bridge | Microsoft ClearScript V8 |
| Game Patching | HarmonyLib |
| Asset Injection | Content Patcher |

## Quick Start

### Requirements

- Stardew Valley v1.6.x
- [SMAPI](https://smapi.io/) 3.0+
- .NET 6.0 SDK (for building)

### Build

1. Clone the repository:
   ```bash
   git clone https://github.com/TprNou/StardewPoke.git
   cd StardewPoke
   ```

2. Edit `<GamePath>` in `src/StardewPoke.csproj` to point to your Stardew Valley installation directory.

3. Build:
   ```bash
   cd src
   dotnet build
   ```

4. SMAPI will automatically deploy the mod to the game's Mods directory.

### Run

Launch Stardew Valley through SMAPI, and the mod will load automatically. Start your Pokemon journey upon entering the game.

## Development Roadmap

See [TODO.md](TODO.md) for details. Current development priorities include:

- [ ] Wild Pokemon spawning system
- [ ] Battle UI logic completion
- [ ] Pokemon data persistence
- [ ] Team configuration GUI
- [ ] NPC trainer AI battles
- [ ] Multiplayer battles

## Project Status

> **⚠️ Development Paused - Welcome to Take Over**

The author needs to pause development of this project due to real-life circumstances. Other developers are very welcome to continue advancing this project - submitting changes, fixing bugs, or contributing new features. If you are interested in taking over or have any ideas, please join the Discord group to get in touch.

### Regarding Code Quality

The author has limited programming experience. The vast majority of this project's code was generated with the assistance of AI tools. As a result, there may be many issues - unreasonable architecture, performance bottlenecks, potential bugs, etc. If you find the code confusing, it's not you - it really might just be written poorly 😅

That said, this also means the project greatly welcomes experienced developers to help refactor and optimize. Any form of code contribution is deeply appreciated.

### Help Wanted

- **Code Development** - Feature implementation, bug fixes, architectural refactoring, performance optimization
- **Art Assets** - Pokemon sprites, UI design, battle scene art
- **Data Organization** - Pokemon attribute data, move data, evolution chains, etc.
- **Testing & Feedback** - Install, play, and report issues
- **Translation** - Improve multi-language support

### A Note on Dependencies

Some dependencies on other open-source projects in this repository were handled incorrectly - for example, source code from other repositories was directly copied into the `docs/` directory rather than being properly referenced via submodules, packages, or correct attribution. This was done out of inexperience. These issues will be properly fixed in a future update. If you are the author of an affected project and come across this, please accept my apologies and feel free to reach out.

## Join Us

If you are interested in this project - whether you want to contribute code, provide art assets, or just chat about ideas - you are welcome to join our Discord group:

[![Discord](https://img.shields.io/badge/Discord-Join%20Discussion-5865F2?logo=discord&logoColor=white)](https://discord.gg/6kCggSXgj)

## Acknowledgments

This project referenced the following open-source projects and resources during development. Deepest thanks to all of them:

**Core Engines & Frameworks:**
- [Pokemon Showdown](https://github.com/smogon/pokemon-showdown) - Pokemon battle simulation engine; the core of this project's battle system
- [SMAPI](https://smapi.io/) - Stardew Valley mod loading API
- [ClearScript](https://github.com/microsoft/ClearScript) - Embedding the V8 JavaScript engine in .NET, used to bridge Showdown

**Reference Projects:**
- [TheStardewSquad](https://github.com/NermTeeStardew/TheStardewSquad) - Stardew Valley mod framework; this project's architecture design and pathfinding system were deeply inspired by it
- [TractorMod](https://github.com/Pathoschild/StardewValley.TractorMod) - Reference for Stardew Valley mod development
- [Stardew Valley Mods](https://github.com/Pathoschild/StardewValleyMods) - Pathoschild's collection of Stardew Valley mods; framework design reference
- [Pokemon Essentials](https://github.com/MaronDenner/Pokemon-Essentials) - RPG Maker Pokemon game engine; reference for Pokemon mechanics design
- Pokemon Showdown Web Client - Reference for battle UI interaction

**Assets & Data:**
- All Pokemon sprite artists
- Pokemon data sourced from community-maintained Pokedex databases

## License

This project is for learning and exchange purposes only. Pokemon-related copyright belongs to Nintendo/Game Freak/The Pokemon Company. Stardew Valley copyright belongs to ConcernedApe.
