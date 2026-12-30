using System;
using System.Net;

namespace VRBoxing.Khoa
{
    internal static class ArenaRouting
    {
        // The public endpoint is part of the build. Never read it from a clipboard or PlayerPrefs.
        internal const string Online = "wss://ximi-vr-boxing.onrender.com/ws";
        internal const string Local = "ws://127.0.0.1:8787/ws";
        internal const float WakeWindow = 95f;

        internal static bool TryLan(string address, out string endpoint)
        {
            endpoint = null;
            string raw = (address ?? "").Trim();
            if (raw.Length == 0 || raw.Length > 120) return false;
            if (!raw.Contains("://"))
                raw = "ws://" + raw + (raw.Contains(":") ? "" : ":8787") + "/ws";
            if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri) ||
                uri.Scheme != "ws" || uri.UserInfo.Length > 0 ||
                uri.Query.Length > 0 || uri.Fragment.Length > 0 ||
                (uri.AbsolutePath != "/" && uri.AbsolutePath != "/ws")) return false;
            if (!uri.IsLoopback)
            {
                if (!IPAddress.TryParse(uri.Host, out var ip)) return false;
                var b = ip.GetAddressBytes();
                if (b.Length != 4 || !(b[0] == 10 || b[0] == 192 && b[1] == 168 ||
                    b[0] == 172 && b[1] >= 16 && b[1] <= 31)) return false;
            }
            endpoint = uri.GetLeftPart(UriPartial.Authority) + "/ws";
            return true;
        }
    }
}
