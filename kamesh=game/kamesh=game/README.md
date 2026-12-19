# RobotBattle — Neon Arena Pro Edition (C# / .NET / MonoGame)

A 2-player robot arena shooter: **Local 2P + Vs AI (4 difficulties) + real LAN Host/Client**
on the same Wi-Fi, with power-ups, particles, scoreboard and neon mech visuals.

## Run it
```powershell
dotnet run --project RobotBattle
dotnet run --project RobotBattle.SelfTest   # 63 logic checks
```

## Modes
- **LOCAL 2P**: P1 WASD+Space, P2 Arrows+Enter. P pause, R rematch, ESC back.
- **VS AI**: you (WASD+Space) vs bot. Easy/Normal/Hard/Insane scale aim + aggression.
- **LAN HOST**: shows your IP:7777. Guest joins, ENTER starts, host simulates.
- **LAN GUEST**: type name + host IP + port, CONNECT, R=ready, arrows+space to play.

> Firewall: allow RobotBattle on private networks or LAN join times out.

---

## Build roadmap (build in this order, do not jump ahead)

| # | Phase | What happens | Status |
|---|-------|--------------|--------|
| 1 | Project Setup | Tools, `RobotBattle` project, first window | ✅ DONE |
| 2 | Basic 2D Game | Window, arena, 2 robot rectangles | ⏳ next |
| 3 | Player Movement | WASD / Arrows, boundaries, FPS-independent speed | ⏳ |
| 4 | Shooting System | `Bullet`, object reuse, off-screen cleanup | ⏳ |
| 5 | Health & Damage | HP 100, −10 per hit, health bars, winner, restart | ⏳ |
| 6 | Multiplayer Architecture | Host authority, state sync design | ⏳ |
| 7 | Networking | `Network/` folder, TCP, connect/errors | ⏳ |
| 8 | Game Screens | Menu, Host, Join, Lobby, Battle, Winner | ⏳ |
| 9 | Graphics | Sprites, anims, explosions | ⏳ |
| 10 | Sound | Shoot/hit/explosion/UI/music | ⏳ |
| 11 | Polish | Countdown, score, pause, disconnect messages | ⏳ |

> **Rule we follow:** the local 2-player game must work **before** any networking code is written.

---

## 1. Prerequisites (Windows)

| Tool | Why | Install |
|------|-----|---------|
| **.NET SDK 9.0 or newer** | The C# compiler, runtime and `dotnet` CLI | <https://dotnet.microsoft.com/download> → "SDK x64" |
| **VS Code** + C# extension | Lightweight editor, or use **Visual Studio 2022** (17.12+) with the *.NET desktop development* workload | <https://code.visualstudio.com> → Extensions → search `C# Dev Kit` (installs `C#` extension) |
| **MonoGame project templates** | `dotnet new mgdesktopgl` | `dotnet new install MonoGame.Templates.CSharp` |
| **MGCB tool (content builder)** | Compiles `Content/` assets to `.xnb` | Automatic — see below (local tool manifest) |
| **MGCB Editor** *(optional)* | GUI to import sprites/sounds (used in Phase 9/10) | `dotnet tool install --global dotnet-mgcb-editor` then `mgcb-editor` |

### Verify the install

Open **PowerShell** and run:

```powershell
dotnet --version          # prints something like 10.0.302  (any 9.x or 10.x is fine)
dotnet new list monogame  # should list templates: mgdesktopgl, mgwindowsdx, mgcb ...
```

If `dotnet` is not recognised, close and reopen the terminal (the installer updates `PATH`),
or install the SDK again and tick "Add to PATH".

---

## 2. Create the `RobotBattle` project

Open PowerShell in the folder that will hold the game (this repo root) and run:

```powershell
dotnet new install MonoGame.Templates.CSharp      # once per machine: installs project templates
dotnet new mgdesktopgl -n RobotBattle -o RobotBattle
cd RobotBattle
dotnet tool restore                                # downloads the MGCB content builder (one time)
dotnet build                                       # compiles the empty template
```

**Why the `mgdesktopgl` template?**

| Template | Platform | Notes |
|----------|----------|-------|
| **`mgdesktopgl`** (used) | Windows, Linux, macOS | OpenGL + SDL2. Best default; identical code on both LAN PCs. |
| `mgwindowsdx` | Windows only | DirectX. Works, but less portable. |
| `mgwindowsdx12` | Windows only | Newest DirectX backend. |

### What the template created

```text
kamesh=game/                      <- repo root
├─ RobotBattle.sln                <- optional solution file for Visual Studio
├─ README.md                      <- this file
└─ RobotBattle/                   <- the game project
   ├─ RobotBattle.csproj          <- project definition (references, target framework)
   ├─ Program.cs                  <- entry point: creates Game1 and runs it
   ├─ Game1.cs                    <- the Game class: Update/Draw game loop
   ├─ app.manifest                <- Windows DPI/manifest settings (keep as is)
   ├─ Icon.ico / Icon.bmp         <- window + exe icon, embedded into the assembly
   ├─ .config/dotnet-tools.json   <- pins the `mgcb` content-builder tool version
   ├─ .vscode/launch.json         <- F5 debug configuration for VS Code
   └─ Content/
      └─ Content.mgcb             <- the content pipeline project (sprites, sounds)
```

### The one adjustment we made (and why)

The template's `.config/dotnet-tools.json` also lists the MGCB **Editor** GUI packages
(`dotnet-mgcb-editor`, `...-windows`, `...-linux`, `...-mac`). Those are several hundred MB,
are **only** needed for the visual content GUI in Phase 9, and the MonoGame build runs
`dotnet tool restore` automatically — so every build would try to download all of them.
We kept only the builder that the build actually needs:

```json
{
  "version": 1,
  "isRoot": true,
  "tools": {
    "dotnet-mgcb": { "version": "3.8.5.1", "commands": [ "mgcb" ] }
  }
}
```

In Phase 9 (graphics), if you want the GUI, install it globally once — it is not part of the build:

```powershell
dotnet tool install --global dotnet-mgcb-editor
dotnet tool install --global dotnet-mgcb-editor-windows
mgcb-editor                     # opens the content editor GUI
```

---

## 3. Run the game

From the repo root:

```powershell
dotnet run --project RobotBattle
```

Or from inside the project folder:

```powershell
cd RobotBattle
dotnet run
```

In **VS Code**: open this folder, install the *C# Dev Kit* extension, open `RobotBattle/Game1.cs`,
press **F5** (the template already ships a ready-made `launch.json`), or press **Ctrl+F5** to run
without debugging.

### ✅ How to test Phase 1 (checklist)

1. `dotnet build` → **"Build succeeded. 0 Warning(s) 0 Error(s)"**
2. `dotnet run --project RobotBattle` → a window opens titled **RobotBattle** with a
   **plain cornflower-blue** screen (that is `GraphicsDevice.Clear(Color.CornflowerBlue)` in `Draw`).
3. Press **Esc** (or press the gamepad Back button) → the window closes, no crash.

If all three happen, Phase 1 is complete and the MonoGame game loop is alive.
Nothing visible yet beyond a blue screen — robots, arena and movement arrive in **Phase 2/3**.

---

## 4. Every important file explained

| File | What it does | Do we edit it? |
|------|--------------|----------------|
| `RobotBattle/RobotBattle.csproj` | Declares the project: `OutputType=WinExe` (no console window), `TargetFramework=net9.0`, `RollForward=Major` (lets it run on a newer .NET runtime), plus the two NuGet packages `MonoGame.Framework.DesktopGL` and `MonoGame.Content.Builder.Task`. | Rarely — only to add packages or change the target framework. |
| `RobotBattle/Program.cs` | Top-level entry point. `using var game = new RobotBattle.Game1(); game.Run();` — creates the game object, runs the loop, and disposes it on exit (`using`). | Almost never. Later we may pass command-line args (e.g. `--host`/`--join <ip>`). |
| `RobotBattle/Game1.cs` | Our own `Game` subclass and the heart of the game. Overrides `Initialize`, `LoadContent`, `Update`, `Draw`. We will rename/expand this into a proper screen manager in Phase 8. | Yes — heavily, from Phase 2 on. |
| `RobotBattle/Content/Content.mgcb` | The **MonoGame Content Pipeline** project: a list of assets (PNG, WAV, MP3, fonts) and their processor settings. The build turns these into `.xnb` files under `Content/bin/DesktopGL/Content/`. | Yes, from Phase 9/10 (via the MGCB Editor GUI or by hand). |
| `RobotBattle/.config/dotnet-tools.json` | Local tool manifest pinning `dotnet-mgcb` (the content compiler). `dotnet tool restore` installs it, and the MonoGame build target calls it automatically. | Only to upgrade tool versions. |
| `RobotBattle/.vscode/launch.json` | Debug profile: tells VS Code to launch `RobotBattle.csproj` when you press F5. | Occasionally (extra args, env vars). |
| `RobotBattle/app.manifest` + `Icon.ico`/`Icon.bmp` | Windows manifest (DPI awareness, supported OS list) and the embedded window/exe icons. | No. |
| `RobotBattle/bin/…` and `obj/…` | **Generated** output (exe/dll, intermediate build files). Never edit; safe to delete (they are regenerated). | Never. |

### How the pieces fit together (game loop)

```text
Program.cs
   └─ new Game1() ──► Game1 : Microsoft.Xna.Framework.Game
                         │
                         ├─ Initialize()    → one-time setup   (window, services)
                         ├─ LoadContent()   → load textures/fonts/sounds
                         └─ then a fixed loop, ~60 times/second:
                                Update(gameTime)  → input, physics, network, AI
                                Draw(gameTime)    → clear screen + render sprites
```

`Update` and `Draw` receive a `GameTime` object. `gameTime.ElapsedGameTime` is how long the last
frame took, which we multiply by speeds so movement is **frame-rate independent** (Phase 3).

---

## 5. Common errors and fixes (all of these were hit and solved during Phase 1)

**1. `dotnet` is not recognized as an internal or external command**

* The .NET SDK is not installed, or the terminal was opened before installing it.
* Fix: install the SDK from <https://dotnet.microsoft.com/download>, then **close and reopen** PowerShell/VS Code.
* Check with `dotnet --version`. VS Code sometimes keeps an old environment — restart it fully.

**2. `No templates found matching: 'mgdesktopgl'` when running `dotnet new`**

* The MonoGame templates are not installed.
* Fix: `dotnet new install MonoGame.Templates.CSharp`, then `dotnet new list monogame` to confirm.

**3. `error MSB3073: The command "dotnet tool restore" exited with code 1` (MonoGame.Content.Builder.Task.targets)**

* This is the most common MonoGame build failure. The MonoGame build target **always** runs
  `dotnet tool restore` first, because it needs the `mgcb` content compiler.
* Causes and fixes:
  1. **No internet / blocked nuget.org** → the tool cannot be downloaded. Allow
     `https://api.nuget.org` through your firewall/VPN, then retry.
  2. **A previous build is still running** (a `dotnet`/`MSBuild` process holds a lock) → close other
     builds/editors, or in PowerShell: `Get-Process dotnet,MSBuild | Stop-Process -Force` and retry.
  3. **A very slow first restore** → the first `dotnet tool restore` downloads the tool once; let it finish.
  4. Run `dotnet tool restore` **manually** inside the `RobotBattle` folder — you will get a clear error
     message instead of the wrapped MSB3073 error.

**4. `Unhandled exception: The process cannot access the file '...dotnet-mgcb.3.8.5.1.nupkg' because it is being used by another process`**

* A leftover `dotnet`/`MSBuild` process is still holding the file inside `%USERPROFILE%\.nuget\packages`.
* Fix: `Get-Process dotnet,MSBuild -ErrorAction SilentlyContinue | Stop-Process -Force`, wait a few seconds,
  then `dotnet tool restore` and build again. As a last resort, delete the folder
  `%USERPROFILE%\.nuget\packages\dotnet-mgcb` and restore again.

**5. NuGet `Unable to load the service index for source https://api.nuget.org/v3/index.json`**

* Offline machine, proxy, or a corporate network blocking NuGet.
* Fix: connect to the internet, or configure a proxy: `dotnet nuget list source` to inspect sources,
  `dotnet nuget update source nuget.org -u <proxy-url>` if needed.

**6. The game seems to compile but no window appears / it exits instantly**

* Run it from PowerShell (`dotnet run --project RobotBattle`) to see the exception text. MonoGame needs a
  working OpenGL driver: update your GPU driver, or switch to the `mgwindowsdx` template (DirectX) if your
  machine has an OpenGL problem.
* Also make sure you did not accidentally launch `RobotBattle.dll` in a way that exits immediately.

**7. `The process cannot access the file ... RobotBattle.exe` / random "Access is denied" errors**

* This project lives inside a **OneDrive** folder (`...\OneDrive\Desktop\kamesh=game`). OneDrive sync can
  briefly lock files while it uploads, which occasionally breaks builds.
* Fix: pause OneDrive syncing while developing, or (better) move the project to a local folder like
  `C:\dev\RobotBattle` and keep a copy in OneDrive if you want it backed up.
* Also: close the running game before rebuilding (a running `.exe` is locked).

**8. Warning `NETSDK1138: The target framework 'net9.0' is out of support`**

* Harmless here. The template targets `net9.0` while your SDK may be newer; `RollForward=Major` in the
  `.csproj` lets the game run on a newer runtime. You may change `<TargetFramework>` to `net10.0` later if you like.

---

## 6. Environment used for this Phase 1 (verified working)

| Component | Version / value |
|-----------|-----------------|
| OS | Windows |
| .NET SDK | 10.0.302 |
| Project template | `MonoGame.Templates.CSharp` 3.8.5.1 (`mgdesktopgl`) |
| MonoGame framework | `MonoGame.Framework.DesktopGL` 3.8.5.1 |
| Content builder | `MonoGame.Content.Builder.Task` 3.8.5.1 + local tool `dotnet-mgcb` 3.8.5.1 |
| Target framework | `net9.0` (`RollForward=Major`) |
| Build result | `Build succeeded. 0 Warning(s) 0 Error(s)` |
| Run test | `RobotBattle.exe` launched, window stayed open, closed cleanly on request ✅ |

---

## 7. Phase 1 status: ✅ COMPLETE

Delivered:

* .NET SDK + MonoGame templates installed and verified.
* `RobotBattle` MonoGame (DesktopGL) project created, restored, built and run successfully.
* Optional `RobotBattle.sln` solution + `.gitignore` added.
* Local tool manifest trimmed to the builder only, so builds stay fast and reproducible.
* Every important file documented above, with the errors we actually hit and how to fix them.

### What Phase 2 will add (waiting for your confirmation)

1. **Window setup** — 1280×720 window, fixed 60 FPS update rate, VSync, proper title.
2. **Arena** — an inset play-field rectangle drawn with `Texture2D` (a 1×1 white pixel stretched to any
   size/colour, so we need no image files yet), floor/grid look, thick border walls.
3. **Two robots** — a reusable `Player` class (position, size, colour, `Rectangle Bounds`), Player 1 (blue,
   left) and Player 2 (red, right).
4. **`GameWorld`** — a class that owns the arena size and both players, so `Game1` stays small and the same
   world object can later be driven by the network.
5. **Draw** — replaces the cornflower-blue screen with arena + both robots, plus a small on-screen HUD text
   placeholder.

Files after Phase 2:

```text
RobotBattle/
├─ Game1.cs        (updated: window + draws the world)
├─ GameWorld.cs    (new: arena size, players, future game state)
└─ Player.cs       (new: position, size, colour, bounds)
```

**When you're ready, just reply "Phase 2" and I'll implement it the same way — code + explanation + how to test it.**


---



