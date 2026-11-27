using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.Networking;

namespace GorillaTracker
{
    /// <summary>
    /// GorillaTracker: sends ONLY the local player's own room info (room code, name, players, mode, map,
    /// public/private, region) to the GorillaTracker bot. Never reads or sends other players' data.
    /// </summary>
    [BepInPlugin(Guid, ModName, ModVersion)]
    public partial class Plugin : BaseUnityPlugin
    {
        public const string Guid = "com.imdevud.gorillatracker";
        public const string OldGuid = "com.gtagtracker.mod";
        public const string ModName = "GorillaTracker";
        public const string ModVersion = "1.6.0";
        public const string DefaultApiUrl = "https://gtag-tracker.onrender.com";

        private const float HeartbeatInterval = 30f; // resend unchanged info every 30 s so the bot knows you're online
        private const float SettleDelay = 0.5f;      // wait a moment after a Photon event so the room info is complete
        private const int RequestTimeout = 15;       // seconds (Render free plan can be slow to wake)

        private ConfigEntry<string> apiUrl;
        private ConfigEntry<string> token;

        internal BepInEx.Logging.ManualLogSource Log => Logger;
        internal string ApiBase => apiUrl.Value.Trim().TrimEnd('/');
        internal string Endpoint => ApiBase + "/update";
        internal string TokenValue => token.Value.Trim();

        private float sendAt = 0f;   // set by Photon callbacks (RoomEvents); <0 = nothing pending
        private float nextAllowedSend;
        private float lastSent = -9999f;
        private string lastKey;
        private string lastRawMode;
        private bool sending;
        private int failStreak;
        private float nextConfigReload;
        private bool warnedNotConfigured;
        private float lastOkTime = -1f;

        private void Awake()
        {
            apiUrl = Config.Bind("General", "ApiUrl", DefaultApiUrl,
                "Address of the GorillaTracker bot. You normally never need to change this.");
            if (string.IsNullOrWhiteSpace(apiUrl.Value) || apiUrl.Value.Contains("YOUR-APP"))
                apiUrl.Value = DefaultApiUrl;
            token = Config.Bind("General", "Token", "",
                "Your personal token. Easiest: press T in game and paste it there. Get it in Discord with /link. Keep it secret.");
            MigrateOldConfig();
            InitMenu();
            gameObject.AddComponent<RoomEvents>().Owner = this;
            Logger.LogInfo($"{ModName} {ModVersion} loaded. Press {menuKey.Value} in game for the menu.");
        }

        /// <summary>
        /// The mod used to be called "GTag Tracker" (config com.gtagtracker.mod.cfg).
        /// Carry the token over once so nobody has to link again after the rename.
        /// </summary>
        private void MigrateOldConfig()
        {
            try
            {
                if (!string.IsNullOrWhiteSpace(token.Value)) return;
                string old = System.IO.Path.Combine(Paths.ConfigPath, OldGuid + ".cfg");
                if (!System.IO.File.Exists(old)) return;
                foreach (string line in System.IO.File.ReadAllLines(old))
                {
                    var m = System.Text.RegularExpressions.Regex.Match(line, @"^\s*Token\s*=\s*(\S+)\s*$");
                    if (!m.Success) continue;
                    token.Value = m.Groups[1].Value;
                    Logger.LogInfo("Token carried over from the old GTag Tracker config.");
                    return;
                }
            }
            catch (Exception e)
            {
                Logger.LogDebug("Old config not migrated: " + e.Message);
            }
        }

        private bool IsConfigured =>
            !string.IsNullOrWhiteSpace(token.Value) &&
            !string.IsNullOrWhiteSpace(apiUrl.Value) &&
            !apiUrl.Value.Contains("YOUR-APP");


        /// <summary>Called by RoomEvents when Photon reports a change (joined/left room, player joined/left, ...).</summary>
        internal void MarkDirty()
        {
            float at = Time.unscaledTime + SettleDelay;
            if (sendAt < 0f || at < sendAt) sendAt = at;
        }

        private void Update()
        {
            MenuKeyCheck();

            float now = Time.unscaledTime;

            if (!IsConfigured)
            {
                if (!warnedNotConfigured)
                {
                    warnedNotConfigured = true;
                    Logger.LogWarning($"Not linked. Press {menuKey.Value} in game and paste your /link token.");
                }
                // Let the user paste the token into the cfg without restarting the game.
                if (now >= nextConfigReload)
                {
                    nextConfigReload = now + 15f;
                    try { Config.Reload(); } catch { /* ignore */ }
                    if (IsConfigured) Logger.LogInfo("Config found, starting to send room info.");
                }
                return;
            }

            // No polling: only send when Photon told us something changed, after (re)linking,
            // or for the 30 s "still online" heartbeat.
            bool eventDue = sendAt >= 0f && now >= sendAt;
            bool heartbeatDue = now - lastSent >= HeartbeatInterval;
            if (!eventDue && !heartbeatDue && lastKey != null) return;
            if (sending || now < nextAllowedSend) return;
            sendAt = -1f;

            RoomSnapshot snap;
            try
            {
                snap = RoomSnapshot.Read();
            }
            catch (Exception e)
            {
                Logger.LogDebug("Could not read room info: " + e.Message);
                return;
            }

            if (snap.InRoom && snap.RawMode != lastRawMode)
            {
                lastRawMode = snap.RawMode;
                Logger.LogInfo($"Room {snap.Room}: gameMode='{snap.RawMode}' -> map={snap.Map}, mode={snap.Mode}");
            }

            string key = snap.Key();
            if (key != lastKey || heartbeatDue)
            {
                lastKey = key;
                lastSent = now;
                StartCoroutine(Send(snap.ToJson(true)));
            }
        }

        private IEnumerator Send(string json)
        {
            sending = true;
            using (var req = BuildRequest(json))
            {
                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    if (failStreak > 0) Logger.LogInfo("Connected to tracker bot again.");
                    failStreak = 0;
                    lastOkTime = Time.unscaledTime;
                }
                else
                {
                    failStreak++;
                    // Retry soon, with backoff: 5, 10, 20, 30, 30 ... seconds.
                    float wait = Mathf.Min(30f, 5f * Mathf.Pow(2f, Mathf.Min(failStreak - 1, 3)));
                    nextAllowedSend = Time.unscaledTime + wait;
                    lastKey = null; // force resend
                    if (req.responseCode == 401)
                        Logger.LogError($"Token rejected (401). Get a new one with /link and paste it in the {menuKey.Value} menu.");
                    else if (failStreak == 1 || failStreak % 10 == 0)
                        Logger.LogWarning($"Send failed ({req.responseCode} {req.error}). Retrying in {wait:0}s.");
                }
            }
            sending = false;
        }

        private UnityWebRequest BuildRequest(string json, string tokenOverride = null, string url = null)
        {
            var req = new UnityWebRequest(url ?? Endpoint, "POST")
            {
                uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json)),
                downloadHandler = new DownloadHandlerBuffer(),
                timeout = RequestTimeout
            };
            req.SetRequestHeader("Content-Type", "application/json");
            req.SetRequestHeader("Authorization", "Bearer " + (tokenOverride ?? token.Value).Trim());
            return req;
        }

        private void OnApplicationQuit()
        {
            SaveMenuPos();
            if (!IsConfigured) return;
            // Best effort "offline" message; the bot also marks you offline after ~75 s without updates.
            try
            {
                var req = BuildRequest(RoomSnapshot.Offline().ToJson(false));
                req.timeout = 2;
                var op = req.SendWebRequest();
                var sw = Stopwatch.StartNew();
                while (!op.isDone && sw.ElapsedMilliseconds < 2000)
                    System.Threading.Thread.Sleep(20);
                req.Dispose();
            }
            catch { /* ignore */ }
        }
    }

    /// <summary>
    /// Photon tells us when something about our own room changes, so the mod doesn't have to keep checking.
    /// Every event just asks the plugin to send a fresh snapshot.
    /// </summary>
    internal sealed class RoomEvents : MonoBehaviourPunCallbacks
    {
        internal Plugin Owner;

        private void Changed() => Owner?.MarkDirty();

        public override void OnConnectedToMaster() => Changed();                 // region known / back from a room
        public override void OnDisconnected(DisconnectCause cause) => Changed();
        public override void OnJoinedRoom() => Changed();
        public override void OnLeftRoom() => Changed();
        public override void OnPlayerEnteredRoom(Player newPlayer) => Changed();
        public override void OnPlayerLeftRoom(Player otherPlayer) => Changed();
        public override void OnRoomPropertiesUpdate(ExitGames.Client.Photon.Hashtable changed) => Changed(); // game mode
        public override void OnPlayerPropertiesUpdate(Player target, ExitGames.Client.Photon.Hashtable changed)
        {
            if (target != null && target.IsLocal) Changed();                      // your own name changed
        }
    }

    internal sealed class RoomSnapshot
    {
        public bool InRoom;
        public string Room = "";
        public string Name = "";
        public int Players;
        public int MaxPlayers;
        public string Mode = "";
        public string Map = "";
        public string RawMode = "";
        public bool Modded;
        public bool IsPublic;
        public string Region = "";

        public static RoomSnapshot Offline() => new RoomSnapshot();

        public static RoomSnapshot Read()
        {
            var s = new RoomSnapshot
            {
                Name = PhotonNetwork.LocalPlayer?.NickName ?? PhotonNetwork.NickName ?? "",
                Region = CleanRegion(PhotonNetwork.CloudRegion)
            };

            Room room = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
            if (room == null) return s;

            s.InRoom = true;
            s.Room = room.Name ?? "";
            s.Players = room.PlayerCount;
            s.MaxPlayers = room.MaxPlayers;
            s.IsPublic = room.IsVisible;

            if (room.CustomProperties != null &&
                room.CustomProperties.TryGetValue("gameMode", out object gm) && gm != null)
                s.RawMode = gm.ToString();

            GameModeParser.Parse(s.RawMode, GameZone.JoinTriggerZone, out s.Map, out s.Mode, out s.Modded);
            return s;
        }

        private static string CleanRegion(string r)
        {
            if (string.IsNullOrEmpty(r)) return "";
            int slash = r.IndexOf('/');
            if (slash >= 0) r = r.Substring(0, slash);
            return r.Trim().ToUpperInvariant();
        }

        public string Key() =>
            string.Join("|", InRoom, Room, Name, Players, MaxPlayers, RawMode, IsPublic, Region);

        public string ToJson(bool online)
        {
            var sb = new StringBuilder(256);
            sb.Append('{');
            Prop(sb, "online", online); sb.Append(',');
            Prop(sb, "in_room", InRoom); sb.Append(',');
            Prop(sb, "room", Room); sb.Append(',');
            Prop(sb, "name", Name); sb.Append(',');
            Prop(sb, "players", Players); sb.Append(',');
            Prop(sb, "max_players", MaxPlayers); sb.Append(',');
            Prop(sb, "mode", Mode); sb.Append(',');
            Prop(sb, "map", Map); sb.Append(',');
            Prop(sb, "raw_mode", RawMode); sb.Append(',');
            Prop(sb, "modded", Modded); sb.Append(',');
            Prop(sb, "public", IsPublic); sb.Append(',');
            Prop(sb, "region", Region); sb.Append(',');
            Prop(sb, "mod_version", Plugin.ModVersion);
            sb.Append('}');
            return sb.ToString();
        }

        private static void Prop(StringBuilder sb, string k, bool v) { Str(sb, k); sb.Append(':').Append(v ? "true" : "false"); }
        private static void Prop(StringBuilder sb, string k, int v) { Str(sb, k); sb.Append(':').Append(v.ToString(CultureInfo.InvariantCulture)); }
        private static void Prop(StringBuilder sb, string k, string v) { Str(sb, k); sb.Append(':'); Str(sb, v ?? ""); }

        private static void Str(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }

    /// <summary>
    /// Turns the room's "gameMode" property (e.g. "forestDEFAULTINFECTION", may also contain
    /// "MODDED_") into a readable map and mode. Unknown parts fall back to "Unknown";
    /// the raw string is also sent so the bot can show it.
    /// </summary>
    internal static class GameModeParser
    {
        // Zone names as used by the game (GTZone), longest first so "citywithskyjungle" wins over "city".
        private static readonly string[][] Maps =
        {
            new[] { "citywithskyjungle", "City" },
            new[] { "monkeblocksshared", "Monke Blocks" },
            new[] { "monkeblocks", "Monke Blocks" },
            new[] { "ghostreactor", "Ghost Reactor" },
            new[] { "cityNoBuildings", "City" },
            new[] { "forestwithcity", "Forest" },
            new[] { "custommaps", "Virtual Stump" },
            new[] { "hoverboard", "Hoverpark" },
            new[] { "metropolis", "Metropolis" },
            new[] { "skyjungle", "Clouds" },
            new[] { "spacemap", "Space" },
            new[] { "eventzone", "Event" },
            new[] { "basement", "Basement" },
            new[] { "mountain", "Mountains" },
            new[] { "critters", "Critters" },
            new[] { "rotating", "Rotating" },
            new[] { "tutorial", "Tutorial" },
            new[] { "canyon", "Canyons" },
            new[] { "arcade", "Arcade" },
            new[] { "forest", "Forest" },
            new[] { "ranked", "Ranked" },
            new[] { "attic", "Attic" },
            new[] { "bayou", "Bayou" },
            new[] { "beach", "Beach" },
            new[] { "arena", "Arena" },
            new[] { "mines", "Mines" },
            new[] { "drill", "Drill" },
            new[] { "city", "City" },
            new[] { "cave", "Caves" },
            new[] { "mall", "Mall" },
        };

        // GameModeType names, longest first so "SUPERINFECT" wins over "INFECT".
        private static readonly string[][] Modes =
        {
            new[] { "INFECTIONCOMPETITIVE", "Competitive Infection" },
            new[] { "SUPERINFECT", "Super Infection" },
            new[] { "SUPERCASUAL", "Super Casual" },
            new[] { "PAINTBRAWL", "Paintbrawl" },
            new[] { "FREEZETAG", "Freeze Tag" },
            new[] { "INFECTION", "Infection" },
            new[] { "HUNTDOWN", "Hunt" },
            new[] { "GUARDIAN", "Guardian" },
            new[] { "PROPHUNT", "Prop Hunt" },
            new[] { "AMBUSH", "Ambush" },
            new[] { "CASUAL", "Casual" },
            new[] { "INFECT", "Infection" },
            new[] { "GHOST", "Ghost" },
            new[] { "CUSTOM", "Custom" },
            new[] { "HUNT", "Hunt" },
        };

        public static void Parse(string raw, Func<string> fallbackZone, out string map, out string mode, out bool modded)
        {
            map = "Unknown";
            mode = "Unknown";
            modded = false;
            if (string.IsNullOrEmpty(raw)) return;

            string lower = raw.ToLowerInvariant();
            modded = lower.Contains("modded");

            // Current format: "zone;QUEUE;Mode;MODDED_;;"  e.g. "forest;DEFAULT;Infection;;;" or "private;DEFAULT;Casual;MODDED_;;"
            if (raw.IndexOf(';') >= 0)
            {
                string[] parts = raw.Split(';');
                string zone = parts[0].Trim();
                if (zone.Equals("private", StringComparison.OrdinalIgnoreCase) || zone.Length == 0)
                    zone = SafeCall(fallbackZone);
                map = LookupMap(zone) ?? "Unknown";

                string modePart = parts.Length > 2 ? parts[2].Trim() : "";
                mode = LookupMode(modePart) ?? (modePart.Length > 0 ? modePart : "Unknown");
                return;
            }

            // Map: prefer a prefix match, otherwise anywhere in the string.
            int mapEnd = 0;
            foreach (var m in Maps)
            {
                string z = m[0].ToLowerInvariant();
                if (lower.StartsWith(z)) { map = m[1]; mapEnd = z.Length; break; }
            }
            if (mapEnd == 0)
            {
                foreach (var m in Maps)
                {
                    int i = lower.IndexOf(m[0].ToLowerInvariant(), StringComparison.Ordinal);
                    if (i >= 0) { map = m[1]; break; }
                }
            }

            // Mode: search after the map part so "custommaps" is not read as CUSTOM.
            mode = LookupMode(raw.Substring(mapEnd)) ?? "Unknown";
        }

        private static string LookupMap(string zone)
        {
            if (string.IsNullOrEmpty(zone)) return null;
            string z = zone.ToLowerInvariant();
            foreach (var m in Maps)
                if (z == m[0].ToLowerInvariant()) return m[1];
            foreach (var m in Maps)
                if (z.StartsWith(m[0].ToLowerInvariant())) return m[1];
            return null;
        }

        private static string LookupMode(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            string up = text.ToUpperInvariant().Replace("MODDED", "");
            foreach (var m in Modes)
                if (up.Contains(m[0])) return m[1];
            return null;
        }

        private static string SafeCall(Func<string> f)
        {
            try { return f?.Invoke() ?? ""; } catch { return ""; }
        }
    }

    /// <summary>
    /// Reads the zone you joined from (PhotonNetworkController.Instance.currentJoinTrigger.networkZone)
    /// via reflection, so a game update that renames it only makes the map "Unknown" instead of breaking the mod.
    /// Used for private rooms, whose gameMode starts with "private" instead of the map.
    /// </summary>
    internal static class GameZone
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        private static bool resolved;
        private static FieldInfo instanceField, triggerField, zoneField;

        public static string JoinTriggerZone()
        {
            if (!resolved)
            {
                resolved = true;
                var t = Type.GetType("GorillaNetworking.PhotonNetworkController, Assembly-CSharp");
                instanceField = t?.GetField("Instance", Any);
                triggerField = t?.GetField("currentJoinTrigger", Any);
                zoneField = triggerField?.FieldType.GetField("networkZone", Any);
            }
            if (instanceField == null || triggerField == null || zoneField == null) return "";
            object inst = instanceField.GetValue(null);
            object trig = inst != null ? triggerField.GetValue(inst) : null;
            return trig != null ? zoneField.GetValue(trig) as string ?? "" : "";
        }
    }
}
