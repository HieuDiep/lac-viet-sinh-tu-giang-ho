using System;
using System.Globalization;

namespace LacViet.Network
{
    /// <summary>How a build starts networking when launched from the command line (automated tests, dedicated server).</summary>
    public enum MpLaunchMode
    {
        /// <summary>Show the menu; the player chooses.</summary>
        Menu,
        /// <summary>Dedicated server, direct UDP (LAN / port-forwarded). No local player.</summary>
        Server,
        /// <summary>Host (server + local player), direct UDP.</summary>
        Host,
        /// <summary>Client to a direct server address.</summary>
        Client,
        /// <summary>Create an internet room through Unity Relay; the room code is logged and written to -mpCodeFile.</summary>
        RelayHost,
        /// <summary>Join an internet room by code (-mpCode or read from -mpCodeFile).</summary>
        RelayJoin,
        /// <summary>Quick join an open internet room, or create one.</summary>
        Quick,
    }

    /// <summary>
    /// Parsed command line. Example dedicated server: <c>LacViet.exe -batchmode -nographics -mpMode server -mpPort 7777</c>.
    /// Example test client: <c>LacViet.exe -mpMode client -mpAddress 127.0.0.1 -mpBot -mpQuitAfter 60 -mpLog c1.log</c>.
    /// </summary>
    public sealed class MpLaunchArgs
    {
        public MpLaunchMode Mode = MpLaunchMode.Menu;
        public string Address = "127.0.0.1";
        public ushort Port = 7777;
        public string Code;
        public string CodeFile;
        public string Profile;
        /// <summary>Drive the local player with the test autopilot (walk to the nearest enemy and fight).</summary>
        public bool Bot;
        /// <summary>Quit after this many seconds (0 = never).</summary>
        public float QuitAfter;
        /// <summary>Append telemetry lines to this file (positions, health, kills) as test evidence.</summary>
        public string LogPath;

        public bool IsAutomated => Mode != MpLaunchMode.Menu;

        public static MpLaunchArgs Parse(string[] args)
        {
            var r = new MpLaunchArgs();
            if (args == null) return r;
            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                string next = i + 1 < args.Length ? args[i + 1] : null;
                switch (a.ToLowerInvariant())
                {
                    case "-mpmode":
                        if (next != null && TryParseMode(next, out MpLaunchMode m)) { r.Mode = m; i++; }
                        break;
                    case "-mpaddress":
                        if (next != null) { r.Address = next; i++; }
                        break;
                    case "-mpport":
                        if (next != null && ushort.TryParse(next, NumberStyles.Integer, CultureInfo.InvariantCulture, out ushort p)) { r.Port = p; i++; }
                        break;
                    case "-mpcode":
                        if (next != null) { r.Code = next.Trim().ToUpperInvariant(); i++; }
                        break;
                    case "-mpcodefile":
                        if (next != null) { r.CodeFile = next; i++; }
                        break;
                    case "-mpprofile":
                        if (next != null) { r.Profile = next; i++; }
                        break;
                    case "-mpbot":
                        r.Bot = true;
                        break;
                    case "-mpquitafter":
                        if (next != null && float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture, out float q)) { r.QuitAfter = Math.Max(0f, q); i++; }
                        break;
                    case "-mplog":
                        if (next != null) { r.LogPath = next; i++; }
                        break;
                }
            }
            return r;
        }

        public static bool TryParseMode(string s, out MpLaunchMode mode)
        {
            switch ((s ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "server": mode = MpLaunchMode.Server; return true;
                case "host": mode = MpLaunchMode.Host; return true;
                case "client": mode = MpLaunchMode.Client; return true;
                case "relayhost": mode = MpLaunchMode.RelayHost; return true;
                case "relayjoin": mode = MpLaunchMode.RelayJoin; return true;
                case "quick": mode = MpLaunchMode.Quick; return true;
                case "menu": mode = MpLaunchMode.Menu; return true;
                default: mode = MpLaunchMode.Menu; return false;
            }
        }
    }
}
