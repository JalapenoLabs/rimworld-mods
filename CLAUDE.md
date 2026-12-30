**Source-of-truth policy.** The USER is the primary source of truth. This `CLAUDE.md` is the SECOND source of truth.
The codebase is **not** a source of truth (it can drift).
Whenever a design decision is made or changed, update this file in the same change.
Keep it routinely up to date.

# Architecture and Operating Model

This file is for AI agents working inside this repository. It describes the structure,
conventions, and constraints you must understand before making changes.

---

## What this repository is

A monorepo that centralises build infrastructure, CI/CD, and AI-assisted developer workflows
for multiple RimWorld mods maintained by JalapenoLabs. Every mod lives under `mods/<mod-name>/`.
A few are git submodules pointing at their own public GitHub repos; the rest, including every
new mod, live in-tree in this repo. The root provides the shared tooling that individual mods
do not need to carry themselves.

---

## Repository structure

```
rimworld-mods/
├── mods/<mod-name>/           # one folder per mod (in-tree, or a git submodule)
├── RimworldForCICD/           # git submodule — managed DLLs for building
├── binaries/                  # committed third-party libraries
├── .claude/skills/            # Claude Code slash commands
├── .github/workflows/         # GitHub Actions
├── legacy/                    # archived scripts (do not rely on)
├── magefile.go                # root build tasks
└── go.mod                     # Go module (github.com/JalapenoLabs/rimworld-mods)
```

---

## Submodule model

New mods are created in-tree under `mods/` and committed directly to this repo; they need no
separate GitHub repo. The mods listed below are the exception: standalone public repositories
added as submodules. Each submodule pointer records a specific commit, so updating one needs
a monorepo commit after pushing to the mod repo.

**Current submodules** (see `.gitmodules`):
- `mods/electricity-meter` → `github.com:JalapenoLabs/rimworld-electricity-meter`
- `mods/fishing-is-fun` → `github.com:JalapenoLabs/rimworld-fishing-is-fun`
- `mods/project-zero-dawn` → `github.com:JalapenoLabs/rimworld-project-zero-dawn`
- `mods/lava-power-pumps` → `github.com:JalapenoLabs/rimworld-lava-power-pumps`
- `RimworldForCICD` → `github.com:JalapenoLabs/RimworldForCICD`

All submodule URLs use SSH (`git@github.com:`). The CI secret `SSH_PRIVATE_KEY` is required
for checkout.

### RimworldForCICD

This submodule contains the managed `.dll` files that RimWorld ships with — the assemblies
that mod C# code compiles against (`Assembly-CSharp.dll`, `UnityEngine.dll`, etc.). They are
not committed to this repo directly; they are synced to the `RimworldForCICD` repo by a
Docker daemon that runs on the developer's local machine and monitors the RimWorld install.

All `mod.csproj` files reference these DLLs at `../../RimworldForCICD/Managed/*.dll` — that
path resolves to the repo root's `RimworldForCICD/` from `mods/<mod>/`.

There are branches available for different game versions, such as a 1.4, 1.5, and 1.6 branch.
There's also patch branch versions available too if needed.

---

## Mod layout

Each mod submodule follows this general structure:

```
mods/<mod-name>/
├── About/
│   ├── About.xml              # packageId, dependencies, supportedVersions
│   └── Preview.png
├── 1.6/                       # versioned folder — all runtime content lives here
│   ├── Assemblies/            # compiled DLL output destination
│   ├── Source/                # C# source files
│   ├── Defs/                  # XML game definitions
│   └── Languages/             # generated translations (DefInjected + Keyed)
├── Textures/                  # sprites and UI assets (outside versioned folder)
├── mod.csproj                 # .NET project file at mod root
└── README.md
```

The version folder (`1.6/`) is the RimWorld version target. The game loads the newest version
folder at or below its own version, so RimWorld 1.7 loads `1.6/` when there is no `1.7/`. A mod
that works unchanged on both ships only `1.6/` and lists 1.6 and 1.7 in `supportedVersions`. Add
a parallel folder (`1.7/`) only when a version needs different content.

---

## Neb's Starship Weapons

`mods/starship-weapons/` arms Odyssey gravships from inside the hull, in the style of a Star Trek ship: no turrets or
mortars around the edge. Never use Star Trek's name, ships, logos, art or sound recordings in it.

- **Phaser array:** needs a gunner. A travelling beam like the Tesseron's, very long range, unusable up close, with a
  cooldown between shots. It passes over its own ship and stops at the first wall beyond.
- **Photon launcher:** an upgraded mortar with no gunner. Haulers preload it with mortar shells or photon torpedoes,
  and it fires one salvo per order, never by itself.
- **Balance:** neither may outclass vanilla weapons outright. The limits are the minimum range, the cooldown, the
  gunner, the torpedoes' cost and the number per ship (4 phasers, 2 launchers).
- **Hard Burn** (optional, 1.7 only): `Patches/HardBurn.xml` adds its weapon component, and `HardBurnCompat.cs` tells it
  about the gunner and the tubes through reflection.
- **Save Our Ship 2** (optional): XML only. Its battles need its own turret class, so its ships get a separate phaser
  turret, and its launchers accept photon torpedoes.
- Optional-mod content carries `MayRequire`. The release workflow does not package a `LoadFolders.xml`.

`mods/gravship-wars/` is a separate design for a full ship-to-ship combat mod, and shares nothing with this one.

---

## Neb's Tiered Gravship Shields

`mods/tiered-gravship-shields/` is an XML-only Odyssey mod. The vanilla shield generator is tier 1.
Tiers 2 and 3 have 2 and 4 times its shield points and power draw, and a bigger bubble each time:
24.9, 32.9 and 40.9 tiles. They are found as gravship upgrades and can't be built. Every tier charges from empty in about 7.5 in-game hours, and a
gravship supports two generators of each tier. Art rules are in its `Art/style-guide.md`.

---

## Build system

### Tool chain

- **Language:** C# targeting `net480` (Unity/.NET Framework 4.8 — what RimWorld uses)
- **Build runner:** [Mage](https://magefile.org/) via `magefile.go` at the repo root
- **Compiler:** `dotnet build` (invoked by Mage)

### Mage targets

| Target | Command | What it does |
|--------|---------|--------------|
| `Build` | `mage build <mod>` | Cleans then compiles a single mod |
| `BuildAll` | `mage buildAll` | Builds every mod with a `mod.csproj` under `mods/` |
| `Clean` | `mage clean <mod>` | Removes build-output files from `mods/<mod>/1.6/Assemblies/` |
| `CleanAll` | `mage cleanAll` | Cleans all mods |

Mage discovers buildable mods by scanning for `mods/*/mod.csproj`. A submodule without
`mod.csproj` at its root will not be picked up.

### mod.csproj requirements

`mod.csproj` must live at the **mod root** (not in a subdirectory). Every csproj must include:

```xml
<EnableDefaultCompileItems>false</EnableDefaultCompileItems>
```

This is mandatory. Without it the .NET SDK auto-discovers `.cs` files and produces
`NETSDK1022: Duplicate Compile items` errors when explicit `<Compile Include>` items are
also present.

Key paths inside a `mod.csproj`:
- `<OutputPath>1.6/Assemblies</OutputPath>` — relative to the mod root
- `<Compile Include="1.6/Source/*" />` — relative to the mod root
- `<Reference Include="../../RimworldForCICD/Managed/*.dll">` — two levels up from `mods/<mod>/`

### The `0`-prefix convention

Files in `Assemblies/` whose names start with `0` (e.g. `0Harmony.dll`) are **third-party
bundled libraries**, not build outputs. Mage's `Clean` target skips them explicitly. Never
delete or overwrite these files during a clean.

If a mod needs Harmony, it either references `1.6/Assemblies/0Harmony.dll` (committed to the
mod's own repo) or `../../binaries/0Harmony.dll` (the shared copy at the monorepo root).

---

## GitHub Actions workflows

### `callable-build-mod.yml`
Reusable (`workflow_call`) workflow. Accepts `mod` and `version` inputs. Runs:
1. Checkout, then `.github/scripts/fetch-submodules.sh` for `RimworldForCICD` and the mod itself when it is a
   submodule. The script limits each download to 3 minutes and tries 3 times, because GitHub fetches sometimes stall
2. Setup .NET 9 and Go
3. `mage build <mod>`, run as `go run github.com/magefile/mage` so CI uses the version pinned in `go.mod`
4. Install `xmllint` and validate all `.xml` files under `<version>/` and `About/`
5. Print a coloured pass/fail summary; exit non-zero if any step failed

All steps use `continue-on-error: true` with `if:` dependency conditions so every check
always runs and is reported.

### `main.yml`
Triggers on push to `main`, pull requests, and `workflow_dispatch`. A `discover` job lists
every buildable mod under `mods/` and feeds it to `callable-build-mod.yml` as a matrix, all
at version `1.6`. A folder is buildable when it holds a `mod.csproj` (the rule Mage's
`BuildAll` uses) or is a submodule, whose contents only the build job checks out. Any other
folder, such as design notes for a mod not started yet, is skipped with a notice. A new mod
is picked up with no workflow edit once its `mod.csproj` exists.

### `release.yml`
`workflow_dispatch` only. Inputs: `mod`, `version`. Two jobs:
1. **build** — calls `callable-build-mod.yml`; must pass before packaging proceeds
2. **package** — assembles a `release/` folder with only distributable files (`About/`,
   version folder without `Source/`, `Textures/`, `README.md`, `Changelog.txt`), zips it, uploads
   as a workflow artifact

Only files explicitly copied in the "Assemble release folder" step end up in the zip.

### `test-mod.yml`
`workflow_dispatch` only. Input: `mod`. Runs on a **self-hosted Windows 11 runner** with
RimWorld installed. Steps:
1. Checkout with submodules
2. Validate mod directory exists
3. Write `.env` from job-level env vars (`RIMWORLD_DIR`, `RIMWORLD_LOCAL_LOW`)
4. Install Claude Code CLI
5. Run `/test-mod <mod>` non-interactively via `claude -p --dangerously-skip-permissions`

The runner must be running as an interactive desktop session (not a Windows service) so
RimWorld can open a window.

---

## Local environment

The `.env` file at the repo root (gitignored) configures local developer tooling:

```dotenv
RIMWORLD_DIR=E:\SteamLibrary\steamapps\common\RimWorld
RIMWORLD_LOCAL_LOW=C:\Users\<name>\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios
```

Derived paths (used by skills and CI):
- `RIMWORLD_EXE` → `$RIMWORLD_DIR\RimWorldWin64.exe`
- `RIMWORLD_MODS_DIR` → `$RIMWORLD_DIR\Mods`
- `RIMWORLD_MODS_CONFIG` → `$RIMWORLD_LOCAL_LOW\Config\ModsConfig.xml`
- `RIMWORLD_LOG_FILE` → `$RIMWORLD_LOCAL_LOW\Player.log`

`.env.example` is the committed template. Do not commit `.env`.

---

## Claude Code skills

Skills live in `.claude/skills/` and are invoked as slash commands inside Claude Code.
All skills use `context: fork` — they run as isolated subagents and do not affect the
main conversation context.

### `/test-mod <mod-name>`

**Purpose:** Verify a mod loads cleanly in a live RimWorld instance.

**Steps (in order):**
1. Read `.env` and derive all paths
2. Validate the mod directory exists
3. `mage build <mod>` — fresh build
4. Read `About/About.xml` to extract `packageId` and `modDependencies`
5. Deploy mod files to `RIMWORLD_MODS_DIR/<mod>` (via `scripts/deploy.ps1`)
6. Backup `ModsConfig.xml`
7. Write a minimal `ModsConfig.xml` containing only the base game, mod dependencies, and
   the mod itself (in that order)
8. Delete `Player.log`, launch RimWorld (`scripts/launch.ps1`), capture PID
9. Poll `Player.log` for five Unity GC markers indicating load completion (`scripts/poll-log.ps1`)
10. Kill RimWorld
11. Extract and display the log window between `UnloadTime:` and `Memory Statistics:`
12. Restore `ModsConfig.xml` and remove deployed mod — **always**, even on failure

Helper scripts in `.claude/skills/test-mod/scripts/` are PowerShell (`.ps1`) invoked via
`powershell -ExecutionPolicy Bypass -File`. The skill targets Windows 11.

### `/translate-mod <mod-name>`

**Purpose:** Generate or update RimWorld localization files for all 29 supported languages.

**How it works:**
1. Discover source files: all `*.xml` under `Defs/` directories + `Languages/English/Keyed/`
   (excluding `About.xml` and all other `Languages/` content)
2. For each source file × each language:
   - Determine the output path (`Languages/<Language>/DefInjected/...`)
   - Check whether the output file already exists
   - **Existing and complete** → skip entirely (preserves hand-edited translations)
   - **Existing with missing keys** → translate only the absent keys, insert before
     `</LanguageData>`, leave all existing content untouched
   - **Does not exist** → translate all keys, write new file
3. Report: files written, files updated, files skipped

The 29 language folder names are exact RimWorld identifiers (e.g. `ChineseSimplified`,
`PortugueseBrazilian`, `SpanishLatin`). Do not alter these.

---

## Key conventions and constraints

- **Submodule SSH URLs** — all submodule entries in `.gitmodules` use `git@github.com:` not
  `https://`. The CI `SSH_PRIVATE_KEY` secret is required for recursive checkout.
- **Submodule pointer commits** — after pushing changes to a mod repo, you must also commit
  the updated submodule pointer in the monorepo.
- **mod.csproj at mod root** — never place it in a subdirectory. Mage and the CI both expect
  it at `mods/<mod>/mod.csproj`.
- **`EnableDefaultCompileItems=false`** — required in every `mod.csproj`. Forgetting this
  causes `NETSDK1022` build failures.
- **RimworldForCICD path** — from `mods/<mod>/`, the managed DLLs are at
  `../../RimworldForCICD/Managed/`. One `..` only reaches `mods/`.
- **`0`-prefix files are not build outputs** — never delete files starting with `0` during
  clean operations.
- **Release folder content** — only `About/`, the version folder without its `Source/`, `Textures/`,
  `README.md`, and `Changelog.txt` are distributed. Never include source code, `.csproj`, `.github/`, or CI
  configs in a release.
- **Workshop descriptions** — every mod's Steam Workshop description ends with the clickable Patreon banner:
  `[url=https://www.jalapenolabs.io/patreon][img]https://raw.githubusercontent.com/JalapenoLabs/VolcanoidMods/main/branding/patreon-banner.png[/img][/url]`
- **`dev.log`** — local test output written by `/test-mod`. Gitignored. Never commit it.
- **`legacy/`** — archived, do not depend on or modify these files.
- **Source art** — each mod keeps raw art in `mods/<mod>/Art/` (outside the release set), authored with the
  global `/sprite-art` skill: SVG sources in `Art/assets/<thing>/`, plus `style-guide.md` and `queue.md`. Only
  exported PNGs go in `Textures/`. `Art/references/`, `Art/style-samples/` and `Art/review/` hold copyrighted or
  regenerable images, ignored by a nested `Art/.gitignore`. The mod's root `.gitignore` must stay identical to
  `.github/templates/mod.gitignore`; CI's structure check enforces it.

---

## Adding a new mod

1. Create `mods/<mod>/` in-tree. Copy the shape of a recent mod such as
   `mods/what-work-type/`, but never its `About/PublishedFileId.txt`. That file ties a mod to its
   Steam Workshop listing, so a copied one would overwrite the other mod's listing on upload.
2. Give it everything `.github/scripts/validate-mod.sh` requires: `mod.csproj`, `README.md`,
   `Changelog.txt`, `LICENSE`, `About/About.xml` with a `<modVersion>` (`YYYY.M.D`, which the
   release workflow stamps with the release date), `About/Manifest.xml`, `About/Preview.png`,
   an `.editorconfig` identical to the root one, and a `.gitignore` identical to
   `.github/templates/mod.gitignore`.
3. `mod.csproj` sits at the mod root with `EnableDefaultCompileItems=false` and correct paths
   for `OutputPath`, `Compile Include`, and `Reference` to `../../RimworldForCICD/Managed/`.
   Mods that patch with Harmony reference `../../binaries/0Harmony.dll` and declare
   `brrainz.harmony` in `About.xml`.
4. Build, commit the compiled DLL in `1.6/Assemblies/`, and push. CI discovers the new folder
   on its own once it has a `mod.csproj`; a folder holding only notes is skipped until then.
