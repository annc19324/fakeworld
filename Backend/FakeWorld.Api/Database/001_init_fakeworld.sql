-- FAKEWORLD - YOUR SECOND WORLD
-- Initial PostgreSQL Schema (Compatible with Neon Serverless PostgreSQL 16+)

CREATE TABLE IF NOT EXISTS cities (
    city_id          VARCHAR(64) PRIMARY KEY,
    display_name     VARCHAR(160) NOT NULL,
    region_label     VARCHAR(120) NOT NULL,
    scene_name       VARCHAR(120) NOT NULL,
    is_playable      BOOLEAN NOT NULL DEFAULT FALSE,
    release_phase    INT NOT NULL DEFAULT 6,
    config_json      JSONB NOT NULL,
    updated_at       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS npc_configs (
    npc_id                   VARCHAR(96) PRIMARY KEY,
    display_name             VARCHAR(120) NOT NULL,
    city_id                  VARCHAR(64) NOT NULL,
    home_city_id             VARCHAR(64),
    is_active                BOOLEAN NOT NULL DEFAULT TRUE,
    is_celebrity_slot        BOOLEAN NOT NULL DEFAULT FALSE,
    uses_authorized_likeness BOOLEAN NOT NULL DEFAULT FALSE,
    licensing_status         VARCHAR(96) NOT NULL DEFAULT 'OriginalAsset',
    biographical_source      TEXT,
    last_verified_date       DATE NOT NULL DEFAULT CURRENT_DATE,
    location_disclaimer      TEXT,
    config_json              JSONB NOT NULL,
    updated_at               TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_npc_configs_city_active
    ON npc_configs (city_id, is_active);

CREATE TABLE IF NOT EXISTS quests (
    quest_id         VARCHAR(96) PRIMARY KEY,
    title            VARCHAR(160) NOT NULL,
    giver_npc_id     VARCHAR(96) NOT NULL,
    turn_in_npc_id   VARCHAR(96) NOT NULL,
    objective_type   VARCHAR(48) NOT NULL,
    reward_coins     INT NOT NULL DEFAULT 0,
    reward_xp        INT NOT NULL DEFAULT 0,
    config_json      JSONB NOT NULL,
    updated_at       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS players (
    player_id        VARCHAR(64) PRIMARY KEY,
    auth_provider_id VARCHAR(128) UNIQUE,
    display_name     VARCHAR(32) NOT NULL DEFAULT 'Explorer',
    outfit_color_hex VARCHAR(16) NOT NULL DEFAULT '#38B6FF',
    level            INT NOT NULL DEFAULT 1,
    xp               INT NOT NULL DEFAULT 0,
    coins            BIGINT NOT NULL DEFAULT 250,
    current_city_id  VARCHAR(64) NOT NULL DEFAULT 'hanoi',
    progress_json    JSONB NOT NULL DEFAULT '{}'::jsonb,
    created_at       TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS player_inventory (
    inventory_item_id UUID PRIMARY KEY,
    player_id         VARCHAR(64) NOT NULL REFERENCES players(player_id) ON DELETE CASCADE,
    item_catalog_id   VARCHAR(96) NOT NULL,
    category          VARCHAR(32) NOT NULL,
    quantity          INT NOT NULL DEFAULT 1,
    equipped          BOOLEAN NOT NULL DEFAULT FALSE,
    acquired_at       TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE INDEX IF NOT EXISTS idx_player_inventory_player
    ON player_inventory (player_id);

CREATE TABLE IF NOT EXISTS trade_audit_log (
    trade_id           UUID PRIMARY KEY,
    sender_player_id   VARCHAR(64) NOT NULL,
    receiver_player_id VARCHAR(64) NOT NULL,
    payload_json       JSONB NOT NULL,
    status             VARCHAR(24) NOT NULL,
    created_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);

CREATE TABLE IF NOT EXISTS moderation_reports (
    report_id          BIGSERIAL PRIMARY KEY,
    reporter_player_id VARCHAR(64) NOT NULL,
    reported_player_id VARCHAR(64),
    category           VARCHAR(48) NOT NULL,
    message_excerpt    TEXT,
    details            TEXT,
    status             VARCHAR(24) NOT NULL DEFAULT 'open',
    created_at         TIMESTAMPTZ NOT NULL DEFAULT NOW()
);
