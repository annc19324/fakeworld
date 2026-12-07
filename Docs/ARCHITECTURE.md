# FAKEWORLD – Technical Architecture & Backend Blueprint

## 1. Modular Unity 6 LTS Architecture

FAKEWORLD separates gameplay domains into clean namespaces inside `FakeWorld.Runtime.asmdef` (with editor tooling isolated in `FakeWorld.Editor.asmdef`):

| Module | Namespace | Responsibility |
| :--- | :--- | :--- |
| **Core** | `FakeWorld.Core` | Brand constants, cross-scene `GameSessionConfig`, URP stylized material factory, procedural stylized avatar builder, `FakeWorldGameManager` progression & UI modal stack. |
| **Data** | `FakeWorld.Data` | Serializable DTOs & ScriptableObjects (`CityDefinitionSO`, `NpcProfileSO`, `QuestDefinitionSO`), multi-layer `ConfigRepository` (Admin overrides -> StreamingAssets -> Resources -> ScriptableObjects), and `IPlayerPersistenceService`. |
| **Input** | `FakeWorld.Input` | Unified Unity Input System reader bridging PC Keyboard/Mouse, Gamepad, and Android Touch HUD widgets. |
| **Player** | `FakeWorld.Player` | `CharacterController` locomotion, procedural animator (drop-in swappable with rigged `Animator` in Phase 2), collision-avoiding orbital camera, and `IInteractable` scanner. |
| **World** | `FakeWorld.World` | Modular city builders (`HanoiCityBuilder`), dynamic 24-hour `DayNightCycleController`, collectible pedestals, landmark triggers, and `CitySceneBootstrap`. |
| **NPC / Dialogue / Quests** | `FakeWorld.NPC`, `FakeWorld.Dialogue`, `FakeWorld.Quests` | Scheduled interactive NPCs, celebrity verification badges, branching dialogue state machine, and multi-objective quest engine. |
| **Networking** | `FakeWorld.Networking` | Netcode for GameObjects 2.x (`OwnerNetworkTransform`, `NetworkPlayerAvatar`, `FakeWorldNetworkManager`) + Unity Authentication & Unity Multiplayer Services (`RelaySessionService`). |
| **UI** | `FakeWorld.UI` | Responsive `CanvasScaler` (1920x1080 Match 0.5) PC/Android interfaces: Main Menu, HUD, Mini-Map, Dialogue, Chat, 6-City World Map, Settings, and Live F9 Admin Console. |

---

## 2. Multiplayer Authority Strategy

- **Phase 1 Two-Player Prototype:**
  - Uses `OwnerNetworkTransform` for low-latency owner movement while **profile metadata (display name, outfit color) and public chat** are strictly validated through `[ServerRpc]` with rate limiting and word filtering.
  - Supports instant **LAN/Localhost** testing via `UnityTransport` (`127.0.0.1:7777`) and **Online Internet Sessions** via Unity 6 Unified Multiplayer Services (`SessionOptions.WithRelayNetwork()`).
- **Phase 5 Production Upgrade Path:**
  - Migrate movement to server-authoritative tick verification (`NetworkTransform` default server authority + client-side prediction) or dedicated Unity Multiplay servers.
  - Authenticate every client with **Unity Authentication** JWT tokens verified against the ASP.NET Core backend before granting economy, trading, or housing mutations.

---

## 3. Phase 4–5 Backend Blueprint (ASP.NET Core Web API + PostgreSQL)

`IPlayerPersistenceService` (in `Assets/_Project/Scripts/Data/PlayerPersistenceService.cs`) already decouples Unity gameplay code from storage. In Phase 4/5, swap `LocalJsonPersistenceService` with `BackendApiPersistenceAdapter` targeting an **ASP.NET Core 8/9 Web API** backed by **PostgreSQL**.

### Recommended PostgreSQL Schema

```sql
CREATE TABLE players (
    player_id        UUID PRIMARY KEY,
    auth_provider_id VARCHAR(128) UNIQUE NOT NULL,
    display_name     VARCHAR(32) NOT NULL,
    level            INT NOT NULL DEFAULT 1,
    xp               INT NOT NULL DEFAULT 0,
    coins            BIGINT NOT NULL DEFAULT 250,
    avatar_json      JSONB NOT NULL,
    last_city_id     VARCHAR(64) NOT NULL DEFAULT 'hanoi',
    updated_at       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE npc_configs (
    npc_id                  VARCHAR(96) PRIMARY KEY,
    city_id                 VARCHAR(64) NOT NULL,
    is_active               BOOLEAN NOT NULL DEFAULT TRUE,
    is_celebrity_slot       BOOLEAN NOT NULL DEFAULT FALSE,
    uses_authorized_likeness BOOLEAN NOT NULL DEFAULT FALSE,
    last_verified_date      DATE NOT NULL,
    config_json             JSONB NOT NULL,
    updated_by              VARCHAR(64),
    updated_at              TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE player_inventory (
    inventory_item_id UUID PRIMARY KEY,
    player_id         UUID REFERENCES players(player_id) ON DELETE CASCADE,
    item_catalog_id   VARCHAR(96) NOT NULL,
    category          VARCHAR(32) NOT NULL, -- clothing, vehicle, furniture, pet
    quantity          INT NOT NULL DEFAULT 1,
    equipped          BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE trade_audit_log (
    trade_id          UUID PRIMARY KEY,
    sender_player_id  UUID NOT NULL,
    receiver_player_id UUID NOT NULL,
    payload_json      JSONB NOT NULL,
    status            VARCHAR(24) NOT NULL,
    created_at        TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
```

### Core REST Endpoints (ASP.NET Core Web API)

- `POST /api/v1/auth/session` — Exchanges Unity Authentication token for signed FAKEWORLD session JWT.
- `GET /api/v1/players/me` & `PUT /api/v1/players/me/profile` — Loads/updates player progression and avatar customization.
- `GET /api/v1/config/npcs?cityId=hanoi` — Fetches live server-configured NPCs (syncing seamlessly with `NpcCatalog`).
- `PUT /api/v1/admin/npcs/{npcId}` — Admin-only role-protected endpoint to add, edit, move, activate, or deactivate NPCs globally.
- `POST /api/v1/economy/purchase` & `POST /api/v1/economy/trade` — Server-authoritative transactional PostgreSQL operations preventing client-side currency tampering.
- `POST /api/v1/moderation/report` — Logs chat/player reports for moderation review.
