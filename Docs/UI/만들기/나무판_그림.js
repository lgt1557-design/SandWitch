// 상점과 채용 창의 나무 판과 핀을 그린다. node만 있으면 된다. 저장소 맨 위에서: node Docs/UI/만들기/나무판_그림.js
// 모양은 Docs/UI/가게화면_새단장_시안.html 2번. 나무 판은 테두리를 두고 가운데만 늘려 쓰므로, 널빤지의 금은 게임에서 따로 긋는다(UiArt.NewBoard).
const fs = require('fs'), zlib = require('zlib');
const INK = [29, 20, 16, 255], OUT = 'Assets/_Project/Art/UI/Paper/';

// 여러 각형을 차례로 겹쳐 칠한다. 한 점을 4x4로 나눠 가장자리를 부드럽게 한다
function draw(name, w, h, shapes) {
  const N = 4, raw = Buffer.alloc((w * 4 + 1) * h);
  const inside = (p, x, y) => { let on = false; for (let i = 0, j = p.length - 1; i < p.length; j = i++) if (p[i][1] > y !== p[j][1] > y && x < (p[j][0] - p[i][0]) * (y - p[i][1]) / (p[j][1] - p[i][1]) + p[i][0]) on = !on; return on; };
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
    let r = 0, g = 0, b = 0, a = 0;
    for (let s = 0; s < N * N; s++) {
      const px = x + (s % N + 0.5) / N, py = y + ((s / N | 0) + 0.5) / N; let c = [0, 0, 0, 0];
      for (const { points, color } of shapes) if (inside(points, px, py)) {
        const t = color[3] / 255, u = c[3] * (1 - t), k = t + u;
        c = [0, 1, 2].map(i => (color[i] * t + c[i] * u) / k).concat(k);
      }
      r += c[0] * c[3]; g += c[1] * c[3]; b += c[2] * c[3]; a += c[3];
    }
    const at = y * (w * 4 + 1) + 1 + x * 4;
    if (a > 0) { raw[at] = Math.round(r / a); raw[at + 1] = Math.round(g / a); raw[at + 2] = Math.round(b / a); raw[at + 3] = Math.round(a / (N * N) * 255); }
  }
  const chunk = (type, data) => { const body = Buffer.concat([Buffer.from(type), data]), head = Buffer.alloc(4), tail = Buffer.alloc(4); head.writeUInt32BE(data.length); tail.writeUInt32BE(zlib.crc32(body)); return Buffer.concat([head, body, tail]); };
  const size = Buffer.alloc(13); size.writeUInt32BE(w, 0); size.writeUInt32BE(h, 4); size.set([8, 6, 0, 0, 0], 8);
  fs.writeFileSync(OUT + name + '.png', Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', size), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]));
}
const round = (x, y, rx, ry) => Array.from({ length: 48 }, (_, i) => [x + rx * Math.cos(i * Math.PI / 24), y + ry * Math.sin(i * Math.PI / 24)]);

// 늘어나는 가운데(모서리 48 안쪽)는 곧고, 모서리만 조금 비뚤다
draw('UI_WoodBoard', 256, 256, [
  { points: [[16, 18], [252, 14], [254, 254], [14, 252]], color: [29, 20, 16, 90] },
  { points: [[2, 5], [48, 2], [208, 2], [243, 0], [245, 48], [243, 208], [246, 243], [208, 245], [48, 245], [4, 247], [2, 208], [2, 48]], color: INK },
  { points: [[12, 14], [48, 12], [208, 12], [235, 11], [233, 48], [233, 208], [234, 234], [208, 234], [48, 234], [13, 235], [12, 208], [12, 48]], color: [125, 72, 37, 255] },
  { points: [[12, 14], [48, 12], [208, 12], [222, 11], [220, 48], [220, 208], [221, 219], [208, 219], [48, 219], [13, 220], [12, 208], [12, 48]], color: [184, 115, 63, 255] },
]);
draw('UI_Pin', 72, 72, [
  { points: round(43, 47, 25, 20), color: [29, 20, 16, 90] },
  { points: round(32, 32, 30, 29), color: INK },
  { points: round(32, 32, 22, 21), color: [176, 118, 24, 255] },
  { points: round(30, 30, 20, 19), color: [224, 160, 44, 255] },
  { points: round(24, 23, 7, 5), color: [255, 243, 214, 255] },
]);
