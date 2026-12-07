const fs = require('fs');
const path = require('path');
const { Client } = require('pg');

const REPO_ROOT = path.resolve(__dirname, '..', '..');
const ENV_PATH = path.join(REPO_ROOT, 'Backend', 'FakeWorld.Api', '.env');
const SQL_PATH = path.join(REPO_ROOT, 'Backend', 'FakeWorld.Api', 'Database', '001_init_fakeworld.sql');
const CONFIG_DIR = path.join(REPO_ROOT, 'Assets', 'StreamingAssets', 'Config');

function loadDatabaseUrl() {
  if (process.env.DATABASE_URL) {
    return process.env.DATABASE_URL.trim();
  }
  if (fs.existsSync(ENV_PATH)) {
    const lines = fs.readFileSync(ENV_PATH, 'utf8').split(/\r?\n/);
    for (const line of lines) {
      const trimmed = line.trim();
      if (!trimmed || trimmed.startsWith('#')) continue;
      const idx = trimmed.indexOf('=');
      if (idx > 0 && trimmed.slice(0, idx).trim() === 'DATABASE_URL') {
        return trimmed.slice(idx + 1).trim().replace(/^"|"$/g, '');
      }
    }
  }
  throw new Error('DATABASE_URL not found in environment or Backend/FakeWorld.Api/.env');
}

async function main() {
  const connectionString = loadDatabaseUrl();
  const client = new Client({
    connectionString,
    ssl: { rejectUnauthorized: false }
  });

  await client.connect();
  console.log('[FAKEWORLD DB] Connected to Neon PostgreSQL successfully.');

  // 1. Apply schema
  const schemaSql = fs.readFileSync(SQL_PATH, 'utf8');
  await client.query(schemaSql);
  console.log('[FAKEWORLD DB] Applied 001_init_fakeworld.sql schema.');

  // 2. Seed Cities
  const citiesCatalog = JSON.parse(fs.readFileSync(path.join(CONFIG_DIR, 'cities.json'), 'utf8'));
  for (const c of citiesCatalog.cities) {
    await client.query(
      `INSERT INTO cities (city_id, display_name, region_label, scene_name, is_playable, release_phase, config_json, updated_at)
       VALUES ($1, $2, $3, $4, $5, $6, $7::jsonb, NOW())
       ON CONFLICT (city_id) DO UPDATE SET
         display_name = EXCLUDED.display_name,
         region_label = EXCLUDED.region_label,
         scene_name = EXCLUDED.scene_name,
         is_playable = EXCLUDED.is_playable,
         release_phase = EXCLUDED.release_phase,
         config_json = EXCLUDED.config_json,
         updated_at = NOW()`,
      [c.id, c.displayName, c.regionLabel, c.sceneName, !!c.isPlayable, c.releasePhase || 6, JSON.stringify(c)]
    );
  }

  // 3. Seed NPCs (local + 5 famous-personality-inspired configurable slots)
  const npcsCatalog = JSON.parse(fs.readFileSync(path.join(CONFIG_DIR, 'npcs.json'), 'utf8'));
  for (const n of npcsCatalog.npcs) {
    await client.query(
      `INSERT INTO npc_configs (
         npc_id, display_name, city_id, home_city_id, is_active,
         is_celebrity_slot, uses_authorized_likeness, licensing_status,
         biographical_source, last_verified_date, location_disclaimer, config_json, updated_at
       )
       VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10::date, $11, $12::jsonb, NOW())
       ON CONFLICT (npc_id) DO UPDATE SET
         display_name = EXCLUDED.display_name,
         city_id = EXCLUDED.city_id,
         home_city_id = EXCLUDED.home_city_id,
         is_active = EXCLUDED.is_active,
         is_celebrity_slot = EXCLUDED.is_celebrity_slot,
         uses_authorized_likeness = EXCLUDED.uses_authorized_likeness,
         licensing_status = EXCLUDED.licensing_status,
         biographical_source = EXCLUDED.biographical_source,
         last_verified_date = EXCLUDED.last_verified_date,
         location_disclaimer = EXCLUDED.location_disclaimer,
         config_json = EXCLUDED.config_json,
         updated_at = NOW()`,
      [
        n.id,
        n.displayName,
        n.cityId || 'hanoi',
        n.homeCityId || n.cityId || 'hanoi',
        !!n.isActive,
        !!n.isCelebritySlot,
        !!n.usesAuthorizedLikeness,
        n.licensingStatus || 'OriginalAsset',
        n.biographicalSource || null,
        n.lastVerifiedDate || '2026-12-07',
        n.locationDisclaimer || null,
        JSON.stringify(n)
      ]
    );
  }

  // 4. Seed Quests
  const questsCatalog = JSON.parse(fs.readFileSync(path.join(CONFIG_DIR, 'quests.json'), 'utf8'));
  for (const q of questsCatalog.quests) {
    await client.query(
      `INSERT INTO quests (quest_id, title, giver_npc_id, turn_in_npc_id, objective_type, reward_coins, reward_xp, config_json, updated_at)
       VALUES ($1, $2, $3, $4, $5, $6, $7, $8::jsonb, NOW())
       ON CONFLICT (quest_id) DO UPDATE SET
         title = EXCLUDED.title,
         giver_npc_id = EXCLUDED.giver_npc_id,
         turn_in_npc_id = EXCLUDED.turn_in_npc_id,
         objective_type = EXCLUDED.objective_type,
         reward_coins = EXCLUDED.reward_coins,
         reward_xp = EXCLUDED.reward_xp,
         config_json = EXCLUDED.config_json,
         updated_at = NOW()`,
      [q.id, q.title, q.giverNpcId, q.turnInNpcId, q.objectiveType, q.rewardCoins || 0, q.rewardXp || 0, JSON.stringify(q)]
    );
  }

  // 5. Verify counts & DB version
  const verify = await client.query(`
    SELECT
      current_database() AS db_name,
      split_part(version(), ' ', 1) || ' ' || split_part(version(), ' ', 2) AS pg_version,
      (SELECT COUNT(*) FROM cities) AS cities_count,
      (SELECT COUNT(*) FROM npc_configs) AS npcs_count,
      (SELECT COUNT(*) FROM npc_configs WHERE is_celebrity_slot = TRUE) AS celebrity_slots_count,
      (SELECT COUNT(*) FROM quests) AS quests_count,
      (SELECT COUNT(*) FROM players) AS players_count
  `);

  console.log('[FAKEWORLD DB] Verification summary:', verify.rows[0]);
  await client.end();
}

main().catch((err) => {
  console.error('[FAKEWORLD DB] Migration failed:', err.message);
  process.exit(1);
});
