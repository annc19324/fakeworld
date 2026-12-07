const fs = require('fs');
const http = require('http');
const path = require('path');
const { URL } = require('url');
const { Pool } = require('pg');

const REPO_ROOT = path.resolve(__dirname, '..', '..');
const ENV_PATH = path.join(REPO_ROOT, 'Backend', 'FakeWorld.Api', '.env');
const PORT = parseInt(process.env.PORT || '5080', 10);

function loadEnv() {
  if (!fs.existsSync(ENV_PATH)) return;
  const lines = fs.readFileSync(ENV_PATH, 'utf8').split(/\r?\n/);
  for (const line of lines) {
    const trimmed = line.trim();
    if (!trimmed || trimmed.startsWith('#')) continue;
    const idx = trimmed.indexOf('=');
    if (idx <= 0) continue;
    const key = trimmed.slice(0, idx).trim();
    const val = trimmed.slice(idx + 1).trim().replace(/^"|"$/g, '');
    if (!process.env[key]) process.env[key] = val;
  }
}

loadEnv();

const connectionString = process.env.DATABASE_URL;
if (!connectionString) {
  console.error('[FAKEWORLD API] DATABASE_URL missing. Set it in Backend/FakeWorld.Api/.env');
  process.exit(1);
}

const pool = new Pool({
  connectionString,
  ssl: { rejectUnauthorized: false }
});

function sendJson(res, status, data) {
  const payload = JSON.stringify(data);
  res.writeHead(status, {
    'Content-Type': 'application/json; charset=utf-8',
    'Access-Control-Allow-Origin': '*',
    'Access-Control-Allow-Methods': 'GET,PUT,POST,OPTIONS',
    'Access-Control-Allow-Headers': 'Content-Type,X-Admin-Key'
  });
  res.end(payload);
}

function readBody(req) {
  return new Promise((resolve, reject) => {
    let body = '';
    req.on('data', chunk => {
      body += chunk;
      if (body.length > 1024 * 1024) {
        req.destroy();
        reject(new Error('Payload too large'));
      }
    });
    req.on('end', () => resolve(body));
    req.on('error', reject);
  });
}

const server = http.createServer(async (req, res) => {
  if (req.method === 'OPTIONS') {
    res.writeHead(204, {
      'Access-Control-Allow-Origin': '*',
      'Access-Control-Allow-Methods': 'GET,PUT,POST,OPTIONS',
      'Access-Control-Allow-Headers': 'Content-Type,X-Admin-Key'
    });
    res.end();
    return;
  }

  try {
    const reqUrl = new URL(req.url, `http://localhost:${PORT}`);
    const pathname = reqUrl.pathname;

    if (req.method === 'GET' && pathname === '/health') {
      const q = await pool.query(`
        SELECT current_database() AS database,
               version() AS postgres_version,
               (SELECT COUNT(*)::int FROM cities) AS cities,
               (SELECT COUNT(*)::int FROM npc_configs) AS npcs,
               (SELECT COUNT(*)::int FROM quests) AS quests,
               (SELECT COUNT(*)::int FROM players) AS players
      `);
      const row = q.rows[0];
      return sendJson(res, 200, {
        status: 'ok',
        runtime: 'node-dev-api',
        database: row.database,
        postgresVersion: row.postgres_version,
        counts: {
          cities: row.cities,
          npcs: row.npcs,
          quests: row.quests,
          players: row.players
        }
      });
    }

    if (req.method === 'GET' && pathname === '/api/v1/config/cities') {
      const q = await pool.query('SELECT config_json FROM cities ORDER BY release_phase ASC, city_id ASC');
      return sendJson(res, 200, { schemaVersion: '1.0.0', cities: q.rows.map(r => r.config_json) });
    }

    if (req.method === 'GET' && pathname === '/api/v1/config/npcs') {
      const cityId = reqUrl.searchParams.get('cityId');
      const includeInactive = reqUrl.searchParams.get('includeInactive') !== 'false';
      const q = await pool.query(
        `SELECT config_json FROM npc_configs
         WHERE ($1::text IS NULL OR city_id = $1)
           AND ($2::bool = TRUE OR is_active = TRUE)
         ORDER BY is_celebrity_slot DESC, npc_id ASC`,
        [cityId || null, includeInactive]
      );
      return sendJson(res, 200, { schemaVersion: '1.0.0', npcs: q.rows.map(r => r.config_json) });
    }

    if (req.method === 'GET' && pathname === '/api/v1/config/quests') {
      const q = await pool.query('SELECT config_json FROM quests ORDER BY quest_id ASC');
      return sendJson(res, 200, { schemaVersion: '1.0.0', quests: q.rows.map(r => r.config_json) });
    }

    const adminNpcMatch = pathname.match(/^\/api\/v1\/admin\/npcs\/([^/]+)$/);
    if (req.method === 'PUT' && adminNpcMatch) {
      const requiredKey = process.env.FAKEWORLD_ADMIN_KEY;
      if (requiredKey && req.headers['x-admin-key'] !== requiredKey) {
        return sendJson(res, 401, { error: 'Unauthorized' });
      }
      const npcId = decodeURIComponent(adminNpcMatch[1]);
      const data = JSON.parse(await readBody(req));
      await pool.query(
        `INSERT INTO npc_configs (
           npc_id, display_name, city_id, home_city_id, is_active,
           is_celebrity_slot, uses_authorized_likeness, licensing_status,
           biographical_source, last_verified_date, location_disclaimer, config_json, updated_at
         )
         VALUES ($1,$2,$3,$4,$5,$6,$7,$8,$9,$10::date,$11,$12::jsonb,NOW())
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
          npcId,
          data.displayName || npcId,
          data.cityId || 'hanoi',
          data.homeCityId || data.cityId || 'hanoi',
          data.isActive !== false,
          !!data.isCelebritySlot,
          !!data.usesAuthorizedLikeness,
          data.licensingStatus || 'OriginalAsset',
          data.biographicalSource || null,
          data.lastVerifiedDate || new Date().toISOString().slice(0, 10),
          data.locationDisclaimer || null,
          JSON.stringify(data.configJson || data)
        ]
      );
      return sendJson(res, 200, { updated: true, npcId });
    }

    const playerMatch = pathname.match(/^\/api\/v1\/players\/([^/]+)$/);
    if (playerMatch) {
      const playerId = decodeURIComponent(playerMatch[1]);
      if (req.method === 'GET') {
        const q = await pool.query('SELECT progress_json FROM players WHERE player_id = $1', [playerId]);
        if (q.rows.length === 0) return sendJson(res, 404, { error: 'Player not found' });
        return sendJson(res, 200, q.rows[0].progress_json);
      }
      if (req.method === 'PUT') {
        const raw = await readBody(req);
        const parsed = JSON.parse(raw);
        await pool.query(
          `INSERT INTO players (player_id, display_name, outfit_color_hex, level, xp, coins, current_city_id, progress_json, updated_at)
           VALUES ($1,$2,$3,$4,$5,$6,$7,$8::jsonb,NOW())
           ON CONFLICT (player_id) DO UPDATE SET
             display_name = EXCLUDED.display_name,
             outfit_color_hex = EXCLUDED.outfit_color_hex,
             level = EXCLUDED.level,
             xp = EXCLUDED.xp,
             coins = EXCLUDED.coins,
             current_city_id = EXCLUDED.current_city_id,
             progress_json = EXCLUDED.progress_json,
             updated_at = NOW()`,
          [
            playerId,
            String(parsed.displayName || 'Explorer').slice(0, 32),
            String(parsed.outfitColorHex || '#38B6FF').slice(0, 16),
            Math.max(1, parseInt(parsed.level || 1, 10)),
            Math.max(0, parseInt(parsed.xp || 0, 10)),
            Math.max(0, parseInt(parsed.coins || 250, 10)),
            String(parsed.currentCityId || 'hanoi').slice(0, 64),
            JSON.stringify(parsed)
          ]
        );
        return sendJson(res, 200, { saved: true, playerId });
      }
    }

    if (req.method === 'POST' && pathname === '/api/v1/moderation/reports') {
      const data = JSON.parse(await readBody(req));
      const q = await pool.query(
        `INSERT INTO moderation_reports (reporter_player_id, reported_player_id, category, message_excerpt, details)
         VALUES ($1,$2,$3,$4,$5) RETURNING report_id`,
        [data.reporterPlayerId || 'unknown', data.reportedPlayerId || null, data.category || 'chat', data.messageExcerpt || null, data.details || null]
      );
      return sendJson(res, 201, { reportId: q.rows[0].report_id });
    }

    sendJson(res, 404, { error: 'Not Found', path: pathname });
  } catch (err) {
    console.error('[FAKEWORLD API] Request error:', err.message);
    sendJson(res, 500, { error: err.message });
  }
});

server.listen(PORT, '127.0.0.1', () => {
  console.log(`[FAKEWORLD API] Listening on http://localhost:${PORT} (Neon PostgreSQL connected)`);
});
