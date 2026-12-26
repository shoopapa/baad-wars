// The JavaScript half of Web.cs. window.BAAD is set by web/page.html.
mergeInto(LibraryManager.library, {
  $Baad: { ws: null, got: [] },
  WebVersion: function () { return Number(window.BAAD.version); },
  WebHosted: function () { return window.BAAD.hosted ? 1 : 0; },
  WebName: function () {
    var n = new URLSearchParams(location.hash.slice(1)).get("name") || "";
    if (n) history.replaceState(null, "", location.pathname); // a reload shouldn't walk in again by itself
    var size = lengthBytesUTF8(n) + 1, p = _malloc(size); stringToUTF8(n, p, size); return p;
  },
  WebGo: function (address, name) { window.BAAD.playing = false; location.href = "http://" + UTF8ToString(address) + "/#name=" + encodeURIComponent(UTF8ToString(name)); },
  WebFreed: function () { var f = window.BAAD.freed; window.BAAD.freed = false; return f ? 1 : 0; },
  WebOpen__deps: ["$Baad"],
  WebOpen: function () {
    if (Baad.ws) Baad.ws.close();
    Baad.got = []; var ws = Baad.ws = new WebSocket("ws://" + location.host + "/ws"); ws.binaryType = "arraybuffer";
    ws.onopen = function () { if (Baad.ws === ws) window.BAAD.playing = true; };
    ws.onmessage = function (e) { if (Baad.ws === ws) Baad.got.push(new Uint8Array(e.data)); };
    ws.onclose = function () { if (Baad.ws === ws) window.BAAD.playing = false; };
  },
  WebClose__deps: ["$Baad"],
  WebClose: function () { if (Baad.ws) Baad.ws.close(); Baad.ws = null; Baad.got = []; window.BAAD.playing = false; },
  WebState__deps: ["$Baad"],
  WebState: function () { return Baad.ws ? Baad.ws.readyState : 3; },
  WebWaiting__deps: ["$Baad"],
  WebWaiting: function () { return Baad.ws ? Baad.ws.bufferedAmount : 0; },
  WebSize__deps: ["$Baad"],
  WebSize: function () { return Baad.got.length ? Baad.got[0].length : -1; },
  WebTake__deps: ["$Baad"],
  WebTake: function (p) { HEAPU8.set(Baad.got.shift(), p); },
  WebSend__deps: ["$Baad"],
  WebSend: function (p, n) { if (Baad.ws && Baad.ws.readyState === 1) Baad.ws.send(HEAPU8.slice(p, p + n)); }
});
