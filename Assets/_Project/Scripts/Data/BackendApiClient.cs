using System;
using System.Text;
using System.Threading.Tasks;
using FakeWorld.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace FakeWorld.Data
{
    /// <summary>
    /// HTTP client bridging Unity (PC & Android) with FAKEWORLD's ASP.NET Core Web API + Neon PostgreSQL backend.
    /// Never embeds database credentials in the Unity client; fails gracefully to local JSON when offline.
    /// </summary>
    public static class BackendApiClient
    {
        private const int RequestTimeoutSeconds = 4;

        public static async Task<bool> CheckHealthAsync()
        {
            if (!GameSessionConfig.EnableBackendSync)
            {
                return false;
            }

            string url = $"{GameSessionConfig.BackendApiBaseUrl}/health";
            (bool ok, _) = await SendRequestAsync(UnityWebRequest.kHttpVerbGET, url, null, null);
            return ok;
        }

        public static async Task<PlayerProgressData> FetchPlayerProgressAsync(string playerId)
        {
            if (!GameSessionConfig.EnableBackendSync || string.IsNullOrWhiteSpace(playerId))
            {
                return null;
            }

            string url = $"{GameSessionConfig.BackendApiBaseUrl}/api/v1/players/{UnityWebRequest.EscapeURL(playerId)}";
            (bool ok, string body) = await SendRequestAsync(UnityWebRequest.kHttpVerbGET, url, null, null);
            if (!ok || string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<PlayerProgressData>(body);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FAKEWORLD API] Could not deserialize remote player progress: {ex.Message}");
                return null;
            }
        }

        public static async Task<bool> SavePlayerProgressAsync(PlayerProgressData data)
        {
            if (!GameSessionConfig.EnableBackendSync || data == null || string.IsNullOrWhiteSpace(data.playerId))
            {
                return false;
            }

            string url = $"{GameSessionConfig.BackendApiBaseUrl}/api/v1/players/{UnityWebRequest.EscapeURL(data.playerId)}";
            string json = JsonUtility.ToJson(data);
            (bool ok, _) = await SendRequestAsync(UnityWebRequest.kHttpVerbPUT, url, json, null);
            return ok;
        }

        public static async Task<NpcCatalog> FetchNpcsAsync(string cityId = null)
        {
            if (!GameSessionConfig.EnableBackendSync)
            {
                return null;
            }

            string query = string.IsNullOrWhiteSpace(cityId)
                ? "?includeInactive=true"
                : $"?cityId={UnityWebRequest.EscapeURL(cityId)}&includeInactive=true";
            string url = $"{GameSessionConfig.BackendApiBaseUrl}/api/v1/config/npcs{query}";

            (bool ok, string body) = await SendRequestAsync(UnityWebRequest.kHttpVerbGET, url, null, null);
            if (!ok || string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<NpcCatalog>(body);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FAKEWORLD API] Could not parse remote NPC catalog: {ex.Message}");
                return null;
            }
        }

        public static async Task<bool> SyncAdminNpcAsync(NpcData npc, string adminApiKey = null)
        {
            if (!GameSessionConfig.EnableBackendSync || npc == null || string.IsNullOrWhiteSpace(npc.id))
            {
                return false;
            }

            string url = $"{GameSessionConfig.BackendApiBaseUrl}/api/v1/admin/npcs/{UnityWebRequest.EscapeURL(npc.id)}";
            string configJson = JsonUtility.ToJson(npc);
            string payload =
                $"{{\"id\":{EscapeJsonString(npc.id)}," +
                $"\"displayName\":{EscapeJsonString(npc.displayName)}," +
                $"\"cityId\":{EscapeJsonString(npc.cityId)}," +
                $"\"homeCityId\":{EscapeJsonString(npc.homeCityId)}," +
                $"\"isActive\":{(npc.isActive ? "true" : "false")}," +
                $"\"isCelebritySlot\":{(npc.isCelebritySlot ? "true" : "false")}," +
                $"\"usesAuthorizedLikeness\":{(npc.usesAuthorizedLikeness ? "true" : "false")}," +
                $"\"licensingStatus\":{EscapeJsonString(npc.licensingStatus)}," +
                $"\"biographicalSource\":{EscapeJsonString(npc.biographicalSource)}," +
                $"\"lastVerifiedDate\":{EscapeJsonString(npc.lastVerifiedDate)}," +
                $"\"locationDisclaimer\":{EscapeJsonString(npc.locationDisclaimer)}," +
                $"\"configJson\":{configJson}}}";

            (bool ok, _) = await SendRequestAsync(UnityWebRequest.kHttpVerbPUT, url, payload, adminApiKey);
            return ok;
        }

        private static async Task<(bool success, string responseBody)> SendRequestAsync(
            string method,
            string url,
            string jsonBody,
            string adminApiKey)
        {
            using (UnityWebRequest req = new UnityWebRequest(url, method))
            {
                req.timeout = RequestTimeoutSeconds;
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("Accept", "application/json");

                if (!string.IsNullOrEmpty(jsonBody))
                {
                    byte[] rawBytes = Encoding.UTF8.GetBytes(jsonBody);
                    req.uploadHandler = new UploadHandlerRaw(rawBytes);
                    req.SetRequestHeader("Content-Type", "application/json");
                }

                if (!string.IsNullOrWhiteSpace(adminApiKey))
                {
                    req.SetRequestHeader("X-Admin-Key", adminApiKey);
                }

                TaskCompletionSource<bool> tcs = new TaskCompletionSource<bool>();
                UnityWebRequestAsyncOperation op = req.SendWebRequest();
                op.completed += _ => tcs.TrySetResult(true);
                await tcs.Task;

                bool ok = req.result == UnityWebRequest.Result.Success;
                return (ok, ok ? req.downloadHandler.text : string.Empty);
            }
        }

        private static string EscapeJsonString(string value)
        {
            if (value == null)
            {
                return "null";
            }

            string escaped = value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", "\\r")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
            return $"\"{escaped}\"";
        }
    }
}
