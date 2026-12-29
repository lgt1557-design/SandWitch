// 손님 머리 위의 구름 말풍선 그림을 뽑는다: node Docs/UI/만들기/구름말풍선_build.js (저장소 맨 위에서)
// 다른 종이 그림처럼 갈색 펜 선, 크림색 바탕, 아래쪽의 납작한 그늘. 몸통 아래로 작은 구름 두 개가 손님 쪽으로 이어진다.
const fs = require('fs'), zlib = require('zlib');
const W = 384, H = 312, OUT = 'Assets/_Project/Art/UI/Paper/UI_CloudBubble.png';
const INK = [61, 40, 20], PAPER = [255, 249, 235], SHADE = [240, 222, 188], LINE = 9;
const body = [[92, 142, 62], [140, 82, 60], [214, 70, 62], [284, 98, 58], [304, 156, 56], [244, 190, 56], [160, 194, 56], [190, 134, 86]];
const puffs = [[176, 268, 20], [198, 298, 10]];
const wob = (x, y) => 1.3 * Math.sin(x * .061 + y * .043) + .9 * Math.sin(x * .13 - y * .11);   // 손으로 그은 선처럼 조금 흔들린다
const dist = (x, y, list) => Math.min(...list.map(c => Math.hypot(x - c[0], y - c[1]) - c[2]));
const cover = d => Math.max(0, Math.min(1, .5 - d));
const px = Buffer.alloc((W * 4 + 1) * H);
for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
  const all = body.concat(puffs), w = wob(x, y);
  const d = dist(x + .5, y + .5, all) + w * .5, inner = d + LINE + w * .6;
  const lit = cover(Math.max(dist(x + 6, y + 15, all) + LINE + w, -1e3));   // 왼쪽 위에서 비추는 빛. 오른쪽 아래가 그늘
  const a = cover(d), f = cover(inner), o = y * (W * 4 + 1) + 1 + x * 4;
  for (let i = 0; i < 3; i++) px[o + i] = Math.round(INK[i] * (1 - f) + (SHADE[i] * (1 - lit) + PAPER[i] * lit) * f);
  px[o + 3] = Math.round(a * 255);
}
const table = Array.from({ length: 256 }, (_, n) => { for (let k = 0; k < 8; k++) n = n & 1 ? 0xedb88320 ^ (n >>> 1) : n >>> 1; return n >>> 0; });
const crc = b => { let c = 0xffffffff; for (const v of b) c = table[(c ^ v) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
const chunk = (name, data) => { const t = Buffer.concat([Buffer.from(name), data]), n = Buffer.alloc(4), e = Buffer.alloc(4); n.writeUInt32BE(data.length); e.writeUInt32BE(crc(t)); return Buffer.concat([n, t, e]); };
const head = Buffer.alloc(13); head.writeUInt32BE(W, 0); head.writeUInt32BE(H, 4); head.set([8, 6, 0, 0, 0], 8);
fs.writeFileSync(OUT, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(px)), chunk('IEND', Buffer.alloc(0))]));
