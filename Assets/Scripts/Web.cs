// The game inside a browser. It can play with bots, or join a desktop host whose own website it came from (WebHost.cs). It can't host for others.
// Everything a browser can't do (threads, sockets, quitting) asks Web.On first, or is left out with #if UNITY_WEBGL. Web.jslib is the JavaScript half.
using UnityEngine;

public static class Web {
#if UNITY_WEBGL
    public static readonly bool On = true;
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern double WebVersion();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int WebHosted();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int WebFreed();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern string WebName();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void WebGo(string address, string name);
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void WebOpen();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void WebClose();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int WebState();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int WebWaiting();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int WebSize();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void WebTake(byte[] b);
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void WebSend(byte[] b, int n);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { Loader.Version = (long)WebVersion(); Game.Boot(); }
    /// This page came from somebody's game, so there is a host to join.
    public static bool Hosted => WebHosted() != 0;
    /// The name typed on the public page, if that's where they came from. Once.
    public static string Name => WebName();
    /// The mouse got loose since the last time this was asked. If the game didn't do that, it was Esc, which the browser doesn't always pass on.
    public static bool Freed => WebFreed() != 0;
    public static void Go(string address, string name) => WebGo(address, name);
    public static void Open() => WebOpen(); public static void Close() => WebClose();
    public static bool Opening => WebState() == 0; public static bool Ready => WebState() == 1; public static bool Backlog => WebWaiting() > 0;
    public static byte[] Next() { int n = WebSize(); if (n < 0) return null; var b = new byte[n]; WebTake(b); return b; }
    public static void Send(byte[] b) => WebSend(b, b.Length);
#else
    public static readonly bool On = false;
    public static bool Hosted => false; public static bool Freed => false; public static string Name => ""; public static void Go(string address, string name) { }
#endif
    /// What people type or paste as a host's address -> where its website is. null: that's not an address.
    public static string Address(string s) {
        s = s.Trim(); if (s.StartsWith("http://")) s = s.Substring(7); int cut = s.IndexOfAny(new[] { '/', '?', '#' }); if (cut >= 0) s = s.Substring(0, cut);
        var p = s.Split(':'); int port = Loader.Port + 3; if (p.Length > 2 || !System.Text.RegularExpressions.Regex.IsMatch(p[0], @"^\d{1,3}(\.\d{1,3}){3}$|^localhost$") || p.Length == 2 && !int.TryParse(p[1], out port)) return null; return p[0] + ":" + port;
    }
}

public partial class UI {
    /// Straight to the page that matters, and straight in if they already typed a name.
    public void WebStart() { if (!Web.Hosted) return; menu = "battle"; var n = Web.Name; if (n == "") return; playerName = n.Length > 16 ? n.Substring(0, 16) : n; SaveName(); Net.Join("", playerName); }

    void WebBattlePage() {
        BackBtn(); Title(82, hosting == Mode.Royale ? "BAAD ROYALE" : "BAAD WARS", 60, Pink); float x = W / 2 - 410; const float y0 = 170;
        Box(new Rect(x, y0, 400, 350), Panel); Txt(new Rect(x + 24, y0 + 16, 350, 30), "YOUR SILLY NAME", 20, Color.white, TextAnchor.MiddleLeft); playerName = Field(new Rect(x + 24, y0 + 50, 352, 48), playerName, 16);
        if (Web.Hosted) {
            if (Btn(new Rect(x + 24, y0 + 120, 352, 104), "JOIN THE GAME", Go, 36, !Net.Joining)) { SaveName(); Net.Join("", playerName); }
            if (Btn(new Rect(x + 24, y0 + 250, 352, 60), "PLAY WITH BOTS", Lilac, 22)) { SaveName(); Net.Host(playerName, hosting); return; }
        } else {
            if (Btn(new Rect(x + 24, y0 + 120, 352, 84), "PLAY WITH BOTS", Go, 32)) { SaveName(); Net.Host(playerName, hosting); return; }
            Txt(new Rect(x + 24, y0 + 226, 350, 30), "OR JOIN A FRIEND'S IP", 18, Color.white, TextAnchor.MiddleLeft); ip = Field(new Rect(x + 24, y0 + 262, 232, 52), ip, 40);
            if (Btn(new Rect(x + 266, y0 + 262, 110, 52), "JOIN", Pink, 24, ip.Trim() != "")) { SaveName(); Net.Join(ip, playerName); }
        }
        x = W / 2 + 10; Box(new Rect(x, y0, 400, 350), Panel); Txt(new Rect(x, y0 + 10, 400, 34), "WITH FRIENDS", 24, Color.yellow);
        Txt(new Rect(x + 28, y0 + 60, 344, 270), Web.Hosted ? "This page comes from your friend's game.\n\nIn the middle of a match? Then you wait here, and you're let in when it's over.\n\nIf they close the game, this page stops working too." : "One friend needs the desktop game: they press HOST A GAME.\n\nTheir lobby shows an address at the top left. Type it here, or open it in your browser.\n\nYou both need to be on the same Wi-Fi.", 19, Cream, TextAnchor.UpperLeft);
        Txt(new Rect(0, 540, W, 40), Net.status, 22, Color.yellow);
    }
}
