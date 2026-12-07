# FAKEWORLD – YOUR SECOND WORLD

**3D Open World Multiplayer Social Simulation Game**  
Engine: **Unity 6 LTS (`6000.0.x`)** | Pipeline: **Universal Render Pipeline (URP 17)** | Language: **C#** | Platforms: **Windows PC & Android**

---

## 1. Overview

**FAKEWORLD – YOUR SECOND WORLD** is an original stylized 3D cartoon open-world social simulation set across connected Vietnamese-inspired cities. Players create their virtual identity, explore lively cities, meet locals and celebrity-inspired personalities, complete quests, socialize in real-time multiplayer, and build a second virtual life.

This repository delivers **Phase 1 (Core Playable World)** plus a **Working Two-Player Multiplayer Prototype** built on **Unity Netcode for GameObjects (NGO)**, **Unity Authentication**, and **Unity Multiplayer Services (Relay)**.

### Implemented in This Milestone (Phase 1 + 2-Player Multiplayer Prototype)

- **Vietnamese-Inspired 3D City — Hanoi (Old Quarter & Hoan Kiem Promenade):**
  - Shimmering emerald Hoan Kiem-inspired lake, grassy islet with 3-tiered **Turtle Tower (Thap Rua)**, walkable **Scarlet Arch Bridge**, and **Jade Lake Pavilion**.
  - Colorful **Old Quarter Tube Houses (Nha Ong)** with balconies, shutters, terracotta roofs, striped awnings, and shopfronts.
  - **Sidewalk Cafe Corner (Ca phe via he)** with low plastic stools, tables, coffee cups, and patio umbrellas.
  - **Lakeside Music Pavilion** guest stage, **FAKEWORLD Welcome Arch**, overhead **Festival Lantern Garlands**, **Banyan & Red Flamboyant blossom trees**, park benches, roads with zebra crosswalks, and dynamic night-glowing streetlamps.
- **Controllable Stylized 3D Third-Person Player & Orbital Camera:**
  - Cute articulated 3D cartoon avatar with customizable display name & outfit color and smooth procedural animations (idle breathing, bouncy walk/sprint, jump tuck, Wave `[1]`, Cheer `[2]`, Dance `[3]`, talking nod).
  - Camera-relative `CharacterController` locomotion with sprint, coyote-time jumping, and city bounds safety.
  - Smooth third-person orbital camera with mouse/gamepad/touch orbit, scroll zoom, SphereCast wall collision avoidance, and NPC dialogue framing.
  - Cross-platform **Unity Input System** supporting Windows PC (Keyboard/Mouse/Gamepad) and **Android** (on-screen virtual joystick, touch-drag camera look, Talk/Jump/Sprint touch buttons).
- **Configurable NPC & Famous-Personality Framework (JSON + ScriptableObjects + Live Admin):**
  - 4 interactive local Hanoi NPCs (`Linh`, `Co Lan`, `Chu Minh`, `Anh Tuan`) + 1 active famous-personality-inspired guest NPC (`Sky Star` — Thai Binh V-Pop superstar archetype on the Lakeside Music Pavilion), plus 4 additional configurable celebrity slots (`Binh Gold`, `Den Vau`, `Binz`, `Karik` archetypes) ready for Phase 3/6 cities or live Admin activation.
  - Daily schedules linked to the dynamic Day/Night clock, biographical sources, `lastVerifiedDate`, and authorized-likeness compliance metadata.
  - Live Admin management via **in-game `F9` Console** AND **Unity Editor Window (`FAKEWORLD -> Open NPC & Celebrity Admin Window`)** to add, edit, move, activate, or deactivate NPCs without touching code.
- **Branching Dialogue, Data-Driven Quests, Progression & UI:**
  - 5 playable Hanoi quests (`Welcome to FAKEWORLD`, `Iced Coffee for the Stage`, `Light Up the Old Quarter`, `Scarlet Bridge Panorama`, `Echoes of the Lakeside Stage`) with XP, Coins, Level-ups, and persistent JSON save files.
  - Responsive Main Menu (with live spinning 3D avatar showcase), Player Stats HUD, live 2D Mini-Map Radar, Quest Tracker, Toast Notifications, 6-City World Map Preview (`M`), and Settings/Day-Night Menu (`Esc`).
- **Two-Player Multiplayer Prototype (Netcode for GameObjects + Unity Relay):**
  - Instant **Host LAN / Join LAN (`127.0.0.1:7777` or LAN IP)** testing with zero cloud setup required.
  - Built-in **Unity Authentication + Unity Multiplayer Services (Relay)** Host & Join-by-Code flow.
  - Synchronizes player transform (`OwnerNetworkTransform`), display name, outfit color, walk/run/jump animations, emotes, and server-validated public chat (`[T]`) with anti-spam rate limiting and word moderation.

---

## 2. Quick Start (Unity 6 LTS)

### Prerequisites
1. Install **Unity Hub** and **Unity 6 LTS** (recommended `6000.0.40f1` or any `6000.0.x` LTS release) with:
   - **Windows Build Support**
   - **Android Build Support** (SDK, NDK, OpenJDK — optional until building for Android)
2. Ensure internet access on first open so Unity Package Manager resolves `Packages/manifest.json` (`URP 17`, `Input System`, `Netcode for GameObjects`, `Multiplayer Services`, `Authentication`, `AI Navigation`, `Cinemachine`, `uGUI`).

### Opening & One-Click Setup
1. In Unity Hub, click **Add -> Add project from disk** and select this folder (`d:\fakecity`).
2. Open the project in **Unity 6 LTS** and wait for package import to finish cleanly.
3. In the Unity Editor top menu bar, click:
   ```
   FAKEWORLD -> Setup Project & Build All Assets, Prefabs & Scenes (Phase 1 + 2P Multiplayer)
   ```
   This single step automatically generates and wires:
   - `Assets/_Project/Settings/FakeWorld_URPAsset.asset` & `FakeWorld_UniversalRenderer.asset` (assigned to Graphics & Quality settings)
   - `Assets/_Project/ScriptableObjects/` (`CityDefinitionSO`, `NpcProfileSO`, `QuestDefinitionSO`)
   - `Assets/_Project/Prefabs/Player/SoloPlayer.prefab` & `NetworkPlayer.prefab`
   - `Assets/_Project/Prefabs/Networking/DefaultNetworkPrefabs.asset` & `NetworkManager.prefab`
   - Editable `MainMenu.unity` and `HanoiOldQuarter.unity` scenes + Build Settings registration.
4. Open `Assets/_Project/Scenes/MainMenu.unity` and press **Play**!

> **Note:** Even if you press **Play** in `MainMenu.unity` or `HanoiOldQuarter.unity` before running the menu setup, Solo Mode self-bootstraps the full playable city and UI automatically. Running the one-click setup menu is required to bake `NetworkPlayer.prefab` and `NetworkManager.prefab` for 2-Player Multiplayer.

---

## 3. Controls (Windows PC & Android)

| Action | Windows PC (Keyboard / Mouse) | Gamepad | Android (Touch HUD) |
| :--- | :--- | :--- | :--- |
| Move | `W A S D` / Arrow Keys | Left Stick | Bottom-Left Virtual Joystick |
| Sprint | Hold `Shift` | L3 / RB | `SPRINT` toggle button |
| Jump | `Space` | South (`A` / Cross) | `JUMP` button |
| Orbit Camera | Hold Right-Click (or Left-Drag) + Mouse | Right Stick | Drag right half of screen |
| Zoom Camera | Mouse Scroll Wheel | — | — |
| Talk / Interact | `E` or `F` | West (`X` / Square) | `TALK / ACT` button |
| Emotes | `1` Wave, `2` Cheer, `3` Dance | D-Pad Up/Right/Down | Bottom bar buttons |
| World Map (6 Cities) | `M` | Select / View | `[M] Map` button |
| Multiplayer Chat | `T` or `Enter` | — | `[T] Chat` button |
| Live NPC Admin Console | `F9` | — | Pause Menu -> Admin |
| Pause / Settings | `Esc` | Start / Menu | `[Esc] Menu` button |

*(To preview Android Touch Controls on Windows PC, open `[Esc] Menu` and toggle **On-Screen Touch Controls (Android): ON**.)*

---

## 4. Testing Two-Player Multiplayer

### Option A: Instant Local / LAN Test on One PC (Zero Cloud Setup)
1. Run `FAKEWORLD -> Setup Project & Build All Assets, Prefabs & Scenes` first so `NetworkPlayer.prefab` and `NetworkManager.prefab` are baked.
2. Build a Windows Standalone executable via `File -> Build Profiles -> Windows -> Build` (e.g., `Builds/Windows/FAKEWORLD.exe`).
3. Launch `FAKEWORLD.exe`, pick a Display Name & Outfit Color, and click **Host 2P (LAN / Local)** (`Port 7777`).
4. In the **Unity Editor**, press **Play** in `MainMenu.unity`, pick a different Name & Outfit Color, keep IP `127.0.0.1` and Port `7777`, and click **Join 2P (LAN / Local)**.
5. Both players appear side-by-side at Hanoi Welcome Plaza! Test moving, jumping, emotes (`1`/`2`/`3`), and live moderated chat (`T`).
   - *(Tip: You can also test two devices on the same Wi-Fi/LAN by entering the Host PC's local IPv4 address such as `192.168.1.25`.)*

### Option B: Online Multiplayer via Unity Relay
1. In Unity Editor, open **Edit -> Project Settings -> Services** and link your Unity Gaming Services Project ID.
2. Enable **Authentication** and **Multiplayer Services (Relay)** in the Unity Cloud Dashboard.
3. Player 1 clicks **Host Online (Unity Relay)** and shares the generated 6-character Join Code shown on the chat status bar.
4. Player 2 enters the Join Code in the Main Menu and clicks **Join Online (Relay Code)**.

---

## 5. Project Structure — Where Every Script, Prefab & Asset Belongs

```
d:\fakecity\
├── Packages\manifest.json                         # Unity 6 LTS, URP 17, InputSystem, NGO 2.2, UGS Multiplayer/Auth, AI Nav, Cinemachine
├── ProjectSettings\                               # Unity 6 ProjectSettings (activeInputHandler=Both, runInBackground=true, Android ARM64/IL2CPP)
├── Docs\
│   ├── ARCHITECTURE.md                            # Phases 1-6 architecture + ASP.NET Core & PostgreSQL backend blueprint
│   └── CELEBRITY_NPC_COMPLIANCE.md                # Likeness licensing policy, location rules, biographical sources & verification log
└── Assets\
    ├── StreamingAssets\Config\                    # Live-editable JSON configs (Desktop / Editor)
    │   ├── cities.json                            # 6 Vietnamese-inspired cities (Hanoi active; 5 expansion cities)
    │   ├── npcs.json                              # Local NPCs + 5 configurable celebrity-inspired slots with sources & verified dates
    │   └── quests.json                            # 5 playable Hanoi quests
    ├── Resources\Config\                          # Synchronized JSON fallback for Android APK synchronous loading
    └── _Project\
        ├── Scenes\
        │   ├── MainMenu.unity                     # Entry scene (Build Index 0)
        │   └── HanoiOldQuarter.unity              # Playable Phase 1 city + 2P multiplayer scene (Build Index 1)
        ├── Shaders\
        │   └── StylizedCartoonURP.shader          # Custom lightweight URP 17 cel/rim cartoon shader
        ├── Settings\                              # Generated URP 17 Pipeline & Renderer Assets
        ├── Prefabs\
        │   ├── Player\                            # Generated SoloPlayer.prefab & NetworkPlayer.prefab
        │   └── Networking\                        # Generated DefaultNetworkPrefabs.asset & NetworkManager.prefab
        ├── ScriptableObjects\                     # Generated Cities/, Npcs/, Quests/ ScriptableObject assets
        └── Scripts\
            ├── FakeWorld.Runtime.asmdef           # Main runtime assembly with versionDefines
            ├── Core\
            │   ├── GameConstants.cs               # Brand constants, scene names, default networking ports
            │   ├── GameSessionConfig.cs           # Cross-scene launch mode, player profile & PlayerPrefs settings
            │   ├── StylizedMaterialFactory.cs     # URP 17 stylized cartoon/emissive/water material factory & cache
            │   ├── StylizedCharacterMeshBuilder.cs# Builds cute articulated 3D cartoon avatars & props (Non La, Mic, Coffee, Lantern)
            │   └── FakeWorldGameManager.cs        # Progression (XP/Level/Coins), notifications, UI modal cursor stack, persistence
            ├── Data\
            │   ├── CityModels.cs                  # City JSON DTOs + CityDefinitionSO
            │   ├── NpcModels.cs                   # NPC/Celebrity JSON DTOs (sources, verifiedDate, schedule) + NpcProfileSO
            │   ├── QuestModels.cs                 # Quest JSON DTOs + QuestDefinitionSO
            │   ├── ConfigRepository.cs            # Multi-source JSON loader, Admin override persistence & ScriptableObject merger
            │   └── PlayerPersistenceService.cs    # IPlayerPersistenceService, LocalJsonPersistenceService & ASP.NET Core adapter stub
            ├── Input\
            │   └── PlayerInputReader.cs           # Unity Input System reader (PC KB/Mouse, Gamepad & Android touch bridge)
            ├── Player\
            │   ├── IInteractable.cs               # Shared world interaction contract
            │   ├── ThirdPersonPlayerController.cs # CharacterController locomotion, sprint, coyote jump, emotes, city bounds
            │   ├── ProceduralCharacterAnimator.cs # Expressive cartoon limb animations (idle, walk, sprint, jump, Wave/Cheer/Dance)
            │   ├── ThirdPersonCameraController.cs # Smooth orbital camera, zoom, SphereCast collision avoidance & dialogue focus
            │   └── PlayerInteractionScanner.cs    # Nearest interactable detector & prompt dispatcher
            ├── World\
            │   ├── HanoiCityBuilder.cs            # Builds Hanoi Old Quarter, Hoan Kiem Lake, Turtle Tower, Scarlet Bridge, Tube Houses, Cafe & Stage
            │   ├── DayNightCycleController.cs     # Dynamic 24h lighting, sky/fog ramps & automatic night lamp/lantern glow
            │   ├── CollectibleLantern.cs          # Interactive festival lantern quest collectible
            │   ├── LandmarkTrigger.cs             # Scenic discovery & VisitLocation quest trigger
            │   └── CitySceneBootstrap.cs          # Self-healing Hanoi scene orchestrator (Solo + 2P Multiplayer)
            ├── NPC\
            │   ├── NpcAgentController.cs          # Interactive scheduled NPC with quest badges & talking gestures
            │   └── NpcManager.cs                  # Runtime NPC spawner & Admin CRUD manager (add/edit/move/toggle)
            ├── Dialogue\
            │   └── DialogueManager.cs             # Branching dialogue flow, quest offers/turn-ins & celebrity verification info
            ├── Quests\
            │   └── QuestManager.cs                # Quest tracker (TalkToNpc, VisitLocation, CollectItems, EmoteNearNpc)
            ├── Networking\
            │   ├── OwnerNetworkTransform.cs       # NGO NetworkTransform subclass for responsive 2P movement
            │   ├── NetworkPlayerAvatar.cs         # NGO NetworkBehaviour syncing name, outfit, animations, emotes & moderated chat RPCs
            │   ├── RelaySessionService.cs         # Unity Authentication + Unity 6 Multiplayer Services (Relay) wrapper
            │   └── FakeWorldNetworkManager.cs     # LAN & Relay session coordinator
            ├── UI\
            │   ├── UiBuilderUtility.cs            # Responsive CanvasScaler uGUI & Android virtual joystick/touch pad factory
            │   ├── MainMenuController.cs          # Main Menu with 3D avatar showcase, Solo/2P Lobby & World Map preview
            │   ├── GameHudController.cs           # Player card, mini-map radar, quest tracker, emote bar, World Map, Settings & Touch UI
            │   ├── DialogueUiController.cs        # Typewriter dialogue UI with verification badge & choice buttons
            │   ├── MultiplayerChatUiController.cs # Live chat log & connection status bar
            │   └── RuntimeNpcAdminUi.cs           # In-game F9 Live NPC & Celebrity Admin Console
            └── Editor\
                ├── FakeWorld.Editor.asmdef        # Editor-only assembly
                ├── FakeWorldProjectGenerator.cs   # One-click URP, ScriptableObjects, Prefabs & Scenes builder
                └── FakeWorldNpcAdminWindow.cs     # Unity Editor Admin Window syncing JSON & ScriptableObjects
```

---

## 6. Backend API & Neon PostgreSQL Setup

FAKEWORLD uses a **server-authoritative backend** (`Backend/FakeWorld.Api/` — ASP.NET Core 8 Web API + `Npgsql` PostgreSQL) so Unity PC/Android clients never embed database credentials.

### Configure Secrets Locally (Never Commit `.env`!)
1. Copy `Backend/FakeWorld.Api/.env.example` to `Backend/FakeWorld.Api/.env` (git-ignored) and set `DATABASE_URL` to your Neon PostgreSQL connection string.
2. Apply schema & seed initial cities, NPCs, and quests into PostgreSQL:
   ```powershell
   npm --prefix Backend/DbTools install
   node Backend/DbTools/migrate_and_seed.js
   ```
3. Run the Backend API (choose either option — both serve identical endpoints on `http://localhost:5080`):
   - **Instant Node.js Dev API (works immediately without installing .NET SDK):**
     ```powershell
     node Backend/DbTools/dev_api_server.js
     ```
   - **ASP.NET Core 8 Web API (requires .NET 8 SDK — install via `winget install Microsoft.DotNet.SDK.8`):**
     ```powershell
     dotnet run --project Backend/FakeWorld.Api
     ```
   - Health & DB check: `GET http://localhost:5080/health`
   - Config endpoints: `GET /api/v1/config/cities`, `GET /api/v1/config/npcs`, `GET /api/v1/config/quests`
   - Live Admin NPC sync: `PUT /api/v1/admin/npcs/{npcId}`
   - Player progress sync: `GET/PUT /api/v1/players/{playerId}`
   - Unity automatically syncs with `http://localhost:5080` via `BackendApiClient.cs` when online and falls back cleanly to local JSON when offline.

---

## 7. Building for Android

1. Open **File -> Build Profiles** and switch platform to **Android**.
2. Verify in **Project Settings -> Player -> Android**:
   - Scripting Backend: **IL2CPP** (pre-configured)
   - Target Architectures: **ARM64** (pre-configured)
   - Orientation: **Landscape Left / Right** (pre-configured)
   - Minimum API Level: **Android 7.0 (API 24)** (pre-configured)
3. Connect an Android device with USB Debugging enabled and click **Build And Run**.
4. Touch Controls activate automatically on mobile devices (`Application.isMobilePlatform`) and can also be toggled in the `[Esc]` Settings menu.

---

## 8. Phased Development Roadmap

- **Phase 1 (Complete):** Core Hanoi Old Quarter 3D world, third-person player & camera, interactive & celebrity-inspired NPCs, dialogue, quests, Main Menu, HUD, Android touch controls, Admin NPC tooling, and **2-Player Netcode for GameObjects Multiplayer Prototype**.
- **Phase 2:** Full Avatar Customization Studio (faces, hairstyles, clothing slots, accessories), humanoid rigged Animator swap, and extended player profiles.
- **Phase 3:** Full Famous Personality NPC Roster expansion, multi-step storylines, timed daily events, and admin web sync.
- **Phase 4:** Economy & Life Simulation (clothing/furniture/vehicle/pet shops, inventory, customizable player houses, driving physics for motorcycles/cars/bicycles/scooters, server-validated trading with ASP.NET Core + PostgreSQL).
- **Phase 5:** Scalable Online Multiplayer (server-authoritative movement validation, friends list, private messaging, parties, reporting & chat moderation service).
- **Phase 6:** Remaining 5 Vietnamese Cities (`Thai Binh`, `Hai Phong`, `Quang Ninh`, `Da Nang`, `Ho Chi Minh City`), mini-games (fishing, racing, obstacle courses, photography, treasure hunting), dynamic weather, and PC/Android profiling & LOD optimization.
