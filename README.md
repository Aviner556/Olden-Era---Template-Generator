# Olden Era — Simple Template Generator

> **⚠️ Disclaimer**  
> This project was mostly built with GitHub Copilot. The goal was to quickly create a tool for generating random map templates with custom settings to play with friends — not to produce a polished, production-ready application. As a result, some edge cases may not be handled perfectly and bugs are to be expected. Features marked as **[EXPERIMENTAL]** in the UI have not been thoroughly tested and may produce broken or unplayable maps.

---

## What is this?

A small Windows desktop tool that generates `.rmg.json` random map templates for **Heroes of Might and Magic: Olden Era**. Instead of editing JSON by hand, you configure your map settings through a simple UI and click **Generate Template**.

---

## Features

### General

- Configure **template name**, **player count** (2–8), and **map size**
- Experimental map sizes available via an opt-in checkbox
- **Auto update check** — notifies you on startup if a newer version is available on GitHub
- Automatically detects your **Olden Era install path** via Steam registry and opens the Save dialog in the correct `map_templates` folder
- **Preview image** — generate a visual overview of the zone layout before saving; optionally save it in the template directory for in-game display

### Hero Settings

- Configure **minimum hero count**, **maximum hero count**, and the **per-castle increment**  
  *(defaults: 4 min / 8 max / 1 increment)*

### Map Layout (Topology)

- **Random** — zones placed at random and connected to all neighbouring zones (Delaunay-based)
- **Ring** — zones arranged in a circle, each connected to its two neighbours
- **Chain** — zones connected in a straight line
- **Hub** *(Experimental)* — all zones connect to a shared central hub
  - Configurable **hub zone size** (0.25× – 3×)

### Zone Configuration

- Set **castles per player zone** and **castles per neutral zone**
- Configure **resource spawn rate**, **structure density**, **neutral stack strength**, and **border guard strength**
- **Match player castle factions** — player zones receive a faction-locked castle to match their chosen faction
- **Economy preset** — controls how generous the map economy is (changing it resets all zone content tabs to the preset's defaults):
  - **Sparse** — lean, contested economy: start zones get wood, ore and one random rare mine; gold and the remaining rare mines sit in neutral zones behind hard guards
  - **Classic** *(default)* — start zones get wood, ore, two random rare mines and one heavily guarded gold mine; neutral tiers each have a distinct role and hold the rest of the rare and gold economy behind strong guards
  - **Abundant** — legacy behavior: every zone tier carries a nearly full mine set and repeats every building category

#### Advanced Settings

Unlock additional controls via the **Advanced settings** checkbox:

- **Player zone size** and **neutral zone size** multipliers (0.5× – 2×)
- **Guard strength randomization** percentage
- **Advanced neutral zone breakdown** — independently configure counts of low/medium/high quality neutral zones, with and without castles (up to 32 total zones in advanced mode)

### Portal & Connectivity Options

- **Always spawn portals** — adds portal connections between non-adjacent zones, with a configurable **max portal connections** limit
- **Generate roads** — adds road objects between connected zones
- **Spawn remote footholds** — places remote footholds in each castle zone
- **Isolate player zones** *(Random layout only)* — players can only reach each other through neutral zones
- **Balanced zone placement** — attempts to distribute zones more evenly across the map

### Game Rules

- **Victory condition** — choose between standard and alternative win conditions
- **Faction Laws experience** and **Astrology experience** multipliers

### Win Conditions

#### Lose when starting city is lost
#### Lose when starting hero is lost

#### City Hold
Players must capture and hold a designated city for a set number of days to win.

- The city location is chosen automatically based on topology:
  - **Hub** — the hub zone becomes the hold city
  - **Other layouts** — the highest-quality neutral zone that is maximally equidistant from all players is attempted to be selected
- The hold city is highlighted with a **golden house icon** in the preview image
- Generation is blocked if no valid city zone can be determined

#### Tournament Mode
A special competitive mode designed for 1v1 play with an isolated preparation phase.

- **Only available with exactly 2 players** — generation is blocked otherwise
- Each player starts in a **completely isolated cluster** of zones; it is impossible to reach the opponent until the tournament begins
- Neutral zones are **balanced by quality tier** across both players (each side gets the same mix of low/medium/high zones)
- Zone order within each cluster is **randomised** but **mirrored** — both players experience the same layout
- Supports multiple topologies:
  - **Chain / Ring** — two mirrored isolated chains
  - **Random** — two mirrored isolated Delaunay-like clusters
  - **Hub** — each player gets their own private hub cluster (respects hub zone size setting)
- Configure: **first tournament day**, **announcement lead time**, **tournament interval**, and **points needed to win**

---

## Installation

1. Download the latest release from the [Releases page](https://github.com/KhanDevelopsGames/Olden-Era---Template-Generator/releases)
2. Extract and run `Olden Era - Template Editor.exe`
3. No installation required — it's a single self-contained executable

> **Requirements:** Windows 10/11 with [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) installed

---

## How to use

1. Fill in the settings you want
2. Click **Preview** to see a visual overview of the generated zone layout (optional)
3. Click **Generate & Save…**
4. Save the `.rmg.json` file to your Olden Era templates folder:  
   `<Olden Era install folder>\HeroesOldenEra_Data\StreamingAssets\map_templates`  
   *(The tool tries to open this folder automatically if it can find your Steam installation)*
5. Launch Olden Era and select your template when creating a game

---

## Where are templates stored?

```
<Olden Era install folder>\HeroesOldenEra_Data\StreamingAssets\map_templates
```

---

## Building from source

Requirements: Visual Studio 2022+ or the .NET 10 SDK

```powershell
git clone https://github.com/KhanDevelopsGames/Olden-Era---Template-Generator.git
cd "Olden Era - Template Editor"
dotnet build
```

---

## Contributing

Issues and pull requests are welcome. Keep in mind this is a hobby project — response times may vary.

---

## License

This project is not affiliated with or endorsed by the developers of Heroes of Might and Magic: Olden Era.  
Use generated templates at your own risk.

---

## 📋 Local Work Log (do not include in PRs)

> Internal section — tracks the state of our work against the upstream repository. Last updated: 2026-07-23

### What this folder is

A fork clone at version **0.8.3** containing our fixes, on top of upstream [KhanDevelopsGames/Olden-Era---Template-Generator](https://github.com/KhanDevelopsGames/Olden-Era---Template-Generator), which is at version **0.8.0**.

### What was done (2026-07-23)

- ✅ Verified everything works: clean build with no warnings, all **144** tests pass
- ✅ Consolidated all local work into a single commit on local `main` (not pushed): the new **Economy presets** feature (Sparse/Classic/Abundant, `EconomyDistributor`, `EconomyPresetTests`) plus the full content of open PRs #54–#59 — containment of each PR branch was verified via `git merge-tree` simulation
- ⏳ The Economy presets work has **no branch/PR of its own yet** — needs to be split out like the others when ready to submit

### What was done (2026-07-21)

- ✅ Verified everything works: clean build, all 121 tests pass, the app launches correctly
- ✅ Created a fork under the **Aviner556** account, cloned at `S:\Projects\Olden-Era---Template-Generator`
- ✅ Split all our changes into 6 self-contained branches (each builds and passes tests on its own), pushed them to the fork, and opened PRs against upstream:

| PR | Branch | Contents |
|---|---|---|
| [#54](https://github.com/KhanDevelopsGames/Olden-Era---Template-Generator/pull/54) | `data/rebalance-random-pools` | Content pool rebalance: enable guarded banks, new unit-bank variants, per-tier weight tuning |
| [#55](https://github.com/KhanDevelopsGames/Olden-Era---Template-Generator/pull/55) | `fix/generator-connectivity-and-guards` | Generator: connectivity guarantee, Random.Shared, divide-by-zero guard, tier-aware portal guards |
| [#56](https://github.com/KhanDevelopsGames/Olden-Era---Template-Generator/pull/56) | `refactor/preview-layout-tuple` | Preview renderer: remove ThreadStatic, tuple return, deduplicate relaxation loops |
| [#57](https://github.com/KhanDevelopsGames/Olden-Era---Template-Generator/pull/57) | `fix/ui-robustness` | UI: async preview, SHA-256 update verification, unsaved-changes prompt, consolidate ~30 handlers |
| [#58](https://github.com/KhanDevelopsGames/Olden-Era---Template-Generator/pull/58) | `fix/content-management` | Aliasing and rule-loading fixes in the content-management layer + new `ContentManagementTests.cs` (62 tests) |
| [#59](https://github.com/KhanDevelopsGames/Olden-Era---Template-Generator/pull/59) | `chore/cleanup-ci-docs` | Fix AGENTS.md path, bump CI actions to v4, remove stray empty root MainWindow.xaml |

- ❌ **Deliberately not submitted:** the version bump (0.8.3 locally) in the csproj (that's the maintainer's call)

### Follow-ups

- Watch the PRs for maintainer feedback
- **#55 and #56 both touch `TemplateGeneratorTests.cs`** — once one is merged, the other will need a small rebase
- To amend a PR: edit the matching branch in `S:\Projects\Olden-Era---Template-Generator`, build, test, and push — the PR updates automatically

### Technical lessons

- Cloning this repo requires `git -c core.longpaths=true` (paths too long for Windows)
- `Copy-Item` preserves the source timestamp → MSBuild may skip recompiling a copied file; refresh `LastWriteTime` after copying
- `!` commands run through bash — backslash paths must be quoted, or use forward slashes
