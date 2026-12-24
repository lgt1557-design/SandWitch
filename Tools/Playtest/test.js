// analyze.js의 시험: 가짜 기록 여섯 경우와, 있으면 이 컴퓨터의 실제 기록.
//   node test.js [실제 기록 폴더]
const fs = require('fs'), path = require('path'), assert = require('assert');
const P = require('./analyze.js');
let seed = 7;
const random = () => (seed = (seed * 16807) % 2147483647) / 2147483647;
const H = {
  rounds: 'player,session,build,rules,round,bins,attempt,result,seconds,fullness,sandwiches,score,keysPerSecond,keys,wrong,backspace,lostStars,digest,penalty,bugs,chased,toTurtle,toHare,naps,plain,sleepy,zippy,full,start,limit,hare,turtle',
  sandwiches: 'player,session,build,rules,round,attempt,number,time,score,stars,fullness,eater,herb,hare,turtle',
  penalties: 'player,session,build,rules,round,attempt,time,amount',
  screens: 'player,session,build,rules,seconds,screen,round,attempt',
  answers: 'player,session,build,rules,round,attempt,result,difficulty,fun'
};
const RATE = { 1: 0.8, 2: 0.95, 3: 0.85 };

// 게임을 0.02초씩 직접 흘린다 (replay와 따로 짠 계산이라 서로 확인이 된다)
function play(speed, rate) {
  let points = 750, t = 0, made = [], next = 0, work = 0;
  const size = () => 14 + Math.floor(random() * 8);
  let keys = size();
  next = keys / speed;
  while (true) {
    t += 0.02;
    const f = points / 1500;
    points -= (f >= 0.75 ? 27 : f >= 0.5 ? 22 : 16) * rate * 0.02;
    if (t >= next) { const score = Math.round(keys * 11); made.push({ t, score, f: points / 1500 }); points += score; work += keys; keys = size(); next = t + keys / speed * (0.85 + random() * 0.3); }
    const result = points >= 1500 ? 'Full' : points <= 0 ? 'Starved' : t >= 120 ? 'TimeUp' : null;
    if (result) return { result, t: Math.min(t, 120), f: Math.max(0, Math.min(1, points / 1500)), made, kps: work / t };
  }
}

function fake(speeds, { patience = 4, herbRight = 0.8, fun = 4, everyone = false } = {}) {
  const rows = Object.fromEntries(Object.keys(H).map(t => [t, []]));
  speeds.forEach((speed, i) => {
    const me = [`p${i}`, `s${i}`, 'test1', 'r1'];
    const screen = (name, round = '', attempt = '') => rows.screens.push([...me, rows.screens.length, name, round, attempt]);
    screen('Launch'); screen('Tutorial', 0, 1);
    const round = (r, attempt, g, digest) => rows.rounds.push([...me, r, r ? 12 : 9, attempt, g.result, g.t.toFixed(1), g.f.toFixed(2), g.made.length, 0, g.kps.toFixed(2), 100, 3, 0, 1, digest, 0, r === 3 ? 10 : 0, r === 3 ? 8 : 0, 0, 0, 0, 0, 0, 0, 1500, 0.5, 120, 0, 0]);
    round(0, 1, { result: 'Done', t: 160 / speed, f: 0.5, made: [], kps: speed }, '0/0/0');
    for (let r = 1; r <= 4; r++) {
      let clear = false;
      for (let a = 1; a <= patience && !clear; a++) {
        screen('Round', r, a);
        const g = play(speed * (1 + 0.04 * (a - 1)), RATE[r] || 0.7);
        if (r === 4 && g.result === 'TimeUp') g.result = 'HareWon';
        round(r, a, g, [16, 22, 27].map(d => (d * (RATE[r] || 1)).toFixed(1)).join('/'));
        g.made.forEach((m, n) => {
          const eater = r === 4 && n > 3 ? (n % 2 ? 'Hare' : 'Turtle') : 'Witch', right = random() < herbRight;
          rows.sandwiches.push([...me, r, a, n + 1, m.t.toFixed(2), m.score, 4, m.f.toFixed(2), eater, eater === 'Witch' ? 'None' : (eater === 'Hare') === right ? 'Sleepy' : 'Zippy', 0, 0]);
        });
        clear = g.result === 'Full';
        rows.answers.push([...me, r, a, g.result, clear ? 'Right' : 'Hard', fun]);
      }
      if (!clear && !everyone) { screen('Quit', r); return; }
    }
    screen('Clear');
  });
  return rows;
}
const load = rows => {
  const data = P.empty();
  P.addFile(data, 'all.json', JSON.stringify(Object.fromEntries(Object.entries(rows).map(([t, r]) => [t, [H[t].split(','), ...r]]))));
  return data;
};
const many = (n, low, high) => Array.from({ length: n }, (_, i) => low + (high - low) * i / Math.max(1, n - 1));
const has = (a, round, text) => a.findings.some(f => f.round === round && f.what.includes(text));

const cases = {
  '모두 느림 (20명)'() {
    const a = P.analyze(load(fake(many(20, 1.2, 1.9))));
    assert.equal(a.stats[1].firstWin, 0); assert(a.stats[1].suggest.rate < 0.75); assert(a.stats[1].suggest.win >= 0.7); assert(has(a, 1, '못 깨고 멈췄다')); return a;
  },
  '모두 빠름 (20명)'() {
    const a = P.analyze(load(fake(many(20, 3.2, 4.5))));
    assert(a.stats[1].firstWin > 0.9); assert(a.stats[1].suggest.rate > 0.8); assert(has(a, 1, '보다 높다')); return a;
  },
  '반은 느리고 반은 빠름 (20명)'() {
    const a = P.analyze(load(fake([...many(10, 1.2, 1.5), ...many(10, 3.2, 3.8)])));
    assert(has(a, 1, '배 빠르다')); assert(a.stats[2].n === 10); return a;
  },
  '4명뿐'() {
    const a = P.analyze(load(fake(many(4, 2, 3))));
    assert.equal(a.stats[1].suggest.rate, null); assert(has(a, 1, '명뿐')); return a;
  },
  '8명: 조금만 바꾼다'() {
    const a = P.analyze(load(fake(many(8, 1.2, 1.7))));
    assert(Math.abs(a.stats[1].suggest.rate - 0.68) < 0.001); return a;
  },
  '1라운드에서 모두 그만둠'() {
    const a = P.analyze(load(fake(many(12, 1.0, 1.4), { patience: 1, fun: 1 })));
    assert.equal(a.stats[2].n, 0); assert(has(a, 1, '못 깨고 멈췄다')); assert(has(a, 1, '재미')); assert.equal(a.lastScreens['Quit 1'], 12); return a;
  },
  '빠지고 깨지고 두 번 온 줄'() {
    const rows = fake(many(16, 1.8, 3.2));
    rows.sandwiches = rows.sandwiches.filter(() => random() > 0.1); rows.answers = [];
    rows.rounds.push(rows.rounds[1], ['p1', 's1']); rows.rounds.push(rows.rounds[1].map((v, i) => i === 2 ? 'editor' : v));
    const data = load(rows); P.addFile(data, 'bad.json', '{'); P.addFile(data, 'x_rounds.csv', 'round,bins\n1,12\n');
    const a = P.analyze(data);
    assert.equal(a.dropped['깨진 줄'], 1); assert.equal(a.dropped['두 번 온 줄'], 1); assert.equal(a.dropped['개발자'], 1);
    assert.equal(a.dropped['익명 번호 없음 (옛 기록)'], 1); assert.deepEqual(a.unknown, ['bad.json']); return a;
  },
  '약초를 모름'() {
    const a = P.analyze(load(fake(many(16, 2.7, 3.4), { herbRight: 0.3 })));
    assert(has(a, 4, '맞는 약초')); return a;
  },
  '빈 기록'() { const a = P.analyze(P.empty()); assert.equal(a.players, 0); return a; }
};
// 2라운드는 못 온 느린 사람까지 넣어야 한다: 모두가 올 때의 추천과 비슷한가
cases['2라운드에 못 온 사람도 넣음'] = () => {
  const speeds = many(30, 1.4, 3.4), some = P.analyze(load(fake(speeds))), all = P.analyze(load(fake(speeds, { patience: 1, everyone: true })));
  assert(some.stats[2].absent > 3); assert.equal(all.stats[2].absent, 0);
  console.log(`      2라운드 추천: 온 사람 ${some.stats[2].n}명 + 어림 ${some.stats[2].absent}명 = ${some.stats[2].suggest.rate.toFixed(2)}, 모두 왔을 때 ${all.stats[2].suggest.rate.toFixed(2)}`);
  assert(Math.abs(some.stats[2].suggest.rate - all.stats[2].suggest.rate) <= 0.11); return some;
};
for (const [name, run] of Object.entries(cases)) {
  const a = run(), s = a.stats[1];
  console.log(`통과  ${name}: 1라운드 ${s.n}명, 첫 승률 ${s.firstWin === null ? '-' : Math.round(s.firstWin * 100) + '%'}, 추천 ${s.suggest.rate === null ? '없음' : s.suggest.rate.toFixed(2)}`);
}

// 추천한 값으로 실제로 다시 하면 목표와 비슷한가 (새로 뽑은 주문으로)
{
  const speeds = many(40, 1.4, 3.0), s = P.analyze(load(fake(speeds))).stats[1].suggest;
  let wins = 0, n = 0;
  for (let i = 0; i < 10; i++) for (const v of speeds) { n++; if (play(v, s.rate).result === 'Full') wins++; }
  console.log(`통과  추천 값 ${s.rate.toFixed(2)}로 새로 하면 ${Math.round(wins / n * 100)}% (예상 ${Math.round(s.win * 100)}%, 목표 70%)`);
  assert(Math.abs(wins / n - 0.7) < 0.1);
}

// 실제 기록: 옛 기록에는 샌드위치 줄이 없어서 조리대 줄로 되살린 뒤, 같은 소화력으로 다시 돌려 진짜 결과와 비교한다.
const folder = process.argv[2];
if (folder) {
  const read = f => { const [h, ...l] = fs.readFileSync(path.join(folder, f), 'utf8').replace(/^\ufeff/, '').trim().split(/\r?\n/).map(x => x.split(',')); return l.map(r => Object.fromEntries(h.map((k, i) => [k, r[i]]))); };
  let same = 0, all = 0;
  for (const f of fs.readdirSync(folder).filter(f => f.endsWith('_rounds.csv'))) {
    const zones = f.replace('_rounds', '_zones');
    if (!fs.existsSync(path.join(folder, zones))) continue;
    const zoneRows = read(zones);
    for (const r of read(f)) {
      if (r.result === 'Quit' || +r.round > 3 || !r.digest) continue;
      const mine = zoneRows.filter(z => z.round === r.round && z.bins === r.bins && z.attempt === r.attempt), sandwiches = [], penalties = [];
      let t = 0;
      for (let i = 0; i < mine.length; i++) {
        const z = mine[i]; t += +z.seconds;
        for (let b = 0; b < +z.backspace * (+r.penalty > 0); b++) penalties.push({ time: t, amount: +r.penalty });
        const m = mine[i - 1];
        if (z.zone !== 'Vegetable' || !m) continue;
        const right = q => Math.max(0, Math.min(+q.required, q.pressed - q.wrong));
        sandwiches.push({ time: t, score: (right(m) + right(z)) * 10 * [1, 1, 1.4, 1.1, 1][z.stage] * (4 - m.lostStars - z.lostStars) / 4 });
      }
      const a = P.replay({ full: 1500, start: 0.5, limit: 120, end: +r.seconds, sandwiches, penalties }, r.digest.split('/').map(Number), [0.5, 0.75]);
      const ok = a.win === (r.result === 'Full'); all++; same += ok;
      console.log(`${ok ? '같음' : '다름'}  ${f.slice(0, 15)} R${r.round}: 실제 ${r.result} ${r.seconds}초 ${r.fullness} / 계산 ${a.win ? 'Full' : 'Fail'} ${a.time.toFixed(1)}초 ${a.fullness.toFixed(2)}`);
    }
  }
  console.log(`실제 기록 ${all}판 중 ${same}판의 승패가 같음`);
}
