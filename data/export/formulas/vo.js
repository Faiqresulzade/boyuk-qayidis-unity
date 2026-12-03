// vo: source of the old game's functions (2.9.16), read from the running page. Reference for the C# port.

// ---- __voK
function __voK(t) {
  t = String(t || "").normalize("NFC").trim().toLowerCase().replace(/\d+/g, "#").replace(/\s+/g, " ");
  var b = new TextEncoder().encode(t), h = 0x811c9dc5;
  for (var i = 0; i < b.length; i++) { h ^= b[i]; h = Math.imul(h, 0x01000193) >>> 0; }
  return ("0000000" + h.toString(16)).slice(-8);
}

// ---- __voSay
function __voSay(t) {
  try {
    var K = window.__VOK;
    if (!K || typeof t !== "string" || (typeof __LANG !== "undefined" && __LANG === "en")) return;
    if (x.settings && x.settings.voice === false) return;
    var c = [t], i = t.indexOf(": ");
    i > 0 && i < 24 && c.push(t.slice(i + 2));
    var sp = t.indexOf(" "); sp > 0 && sp < 20 && c.push(t.slice(sp + 1));
    for (var j = 0; j < c.length; j++) {
      var k = __voK(c[j]);
      if (K[k]) {
        __voA && __voA.pause();
        __voA = new Audio("vo/" + k + ".mp3");
        __voA.volume = .95;
        __voA.play().catch(function () {});
        return;
      }
    }
  } catch (e) {}
}
