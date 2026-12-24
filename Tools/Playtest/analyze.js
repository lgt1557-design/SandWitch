// 플레이테스트 기록 분석. 화면은 report.html, 시험은 test.js. 기록의 칸은 README.md에 있다.
// 소화 규칙(replay)은 게임의 WitchHunger.cs와 같아야 한다. 게임 규칙을 바꾸면 여기도 바꾼다.
const Playtest = (() => {
  const TABLES = ['rounds', 'zones', 'keys', 'sandwiches', 'penalties', 'screens', 'answers'];
  const DEFAULTS = {
    base: [16, 22, 27], steps: [0.5, 0.75],          // 소화력(초당 점수)과 단계가 바뀌는 게이지
    targets: { 1: 0.7, 2: 0.55, 3: 0.45, 4: 0.45 },  // 첫 도전에 깨는 비율의 목표
    group: null, developers: [], shortSeconds: 10
  };
  const LIMITS = { few: 5, enough: 15, maxChange: 0.15, off: 0.1 };   // 사람 수의 기준, 적을 때 바꾸는 폭, 목표와의 차이

  const num = v => { const n = parseFloat(v); return Number.isFinite(n) ? n : 0; };
  const won = r => r.result === 'Full' || r.result === 'Done';   // Done: 튜토리얼을 끝냄
  const share = (list, test) => list.length ? list.filter(test).length / list.length : 0;
  const quantile = (list, q) => {
    if (!list.length) return null;
    const s = [...list].sort((a, b) => a - b), at = (s.length - 1) * q, i = Math.floor(at);
    return s[i] + (s[Math.min(i + 1, s.length - 1)] - s[i]) * (at - i);
  };
  const median = list => quantile(list, 0.5);

  // 승률의 95% 범위 (Wilson). 사람이 적으면 넓다.
  function range(wins, n) {
    if (!n) return [0, 1];
    const z = 1.96, p = wins / n, d = 1 + z * z / n, c = p + z * z / (2 * n);
    const w = z * Math.sqrt(p * (1 - p) / n + z * z / (4 * n * n));
    return [Math.max(0, (c - w) / d), Math.min(1, (c + w) / d)];
  }

  // ---------- 읽기 ----------

  const empty = () => ({ tables: Object.fromEntries(TABLES.map(t => [t, []])), broken: 0, unknown: [] });

  function addRows(data, table, header, rows) {
    for (const row of rows) {
      if (row.length !== header.length) { data.broken++; continue; }
      data.tables[table].push(Object.fromEntries(header.map((h, i) => [h, String(row[i])])));
    }
  }

  // 시트에서 내려받은 json 하나, 또는 게임이 남긴 csv 여러 개.
  function addFile(data, name, text) {
    text = text.replace(/^\ufeff/, '');
    if (name.endsWith('.json')) {
      let all;
      try { all = JSON.parse(text); } catch { data.unknown.push(name); return; }
      for (const table of TABLES)
        if (Array.isArray(all[table]) && all[table].length) addRows(data, table, all[table][0], all[table].slice(1));
      return;
    }
    const table = TABLES.find(t => name.endsWith(`_${t}.csv`));
    const lines = text.split(/\r?\n/).filter(l => l !== '');
    if (!table || !lines.length) { data.unknown.push(name); return; }
    addRows(data, table, lines[0].split(','), lines.slice(1).map(l => l.split(',')));
  }

  const groupOf = r => `${r.build} / ${r.rules}`;   // 수치가 다른 기록을 섞지 않는다
  const groups = data => [...new Set(data.tables.rounds.concat(data.tables.screens).filter(r => r.player).map(groupOf))];

  // ---------- 거르기 ----------

  function clean(data, options) {
    const dropped = { '깨진 줄': data.broken, '익명 번호 없음 (옛 기록)': 0, '개발자': 0, '다른 빌드·수치': 0, '10초도 안 함': 0, '두 번 온 줄': 0 };
    const all = groups(data).filter(g => !g.startsWith('editor'));
    const group = options.group || all[all.length - 1] || null;
    const keep = (r, count) => {
      const why = !r.player ? '익명 번호 없음 (옛 기록)'
        : r.build === 'editor' || options.developers.includes(r.player) ? '개발자'
        : groupOf(r) !== group ? '다른 빌드·수치' : null;
      if (why && count) dropped[why]++;
      return !why;
    };
    const tables = {};
    for (const t of TABLES) tables[t] = data.tables[t].filter(r => keep(r, t === 'rounds'));
    const seen = new Set();
    tables.rounds = tables.rounds.filter(r => {
      const id = attemptId(r);
      if (seen.has(id)) { dropped['두 번 온 줄']++; return false; }
      seen.add(id);
      if (r.result === 'Quit' && num(r.seconds) < options.shortSeconds) { dropped['10초도 안 함']++; return false; }
      return true;
    });
    return { tables, dropped, group };
  }

  const attemptId = r => [r.player, r.round, r.attempt].join('|');

  // ---------- 다시 돌리기 ----------

  // 실제로 먹인 샌드위치(시각, 점수)와 벌칙을 다른 소화력으로 다시 계산한다.
  // 기록이 끝난 뒤가 필요하면 그 사람의 샌드위치를 되풀이해 이어 붙인다(guessed).
  function replay(attempt, digest, steps) {
    const { full, start, limit, end, sandwiches, penalties } = attempt;
    if (sandwiches.length < 2) return { known: false };
    const feed = sandwiches.map(s => ({ time: s.time, points: s.score }));
    const lose = penalties.map(p => ({ time: p.time, points: -p.amount }));
    const gaps = feed.slice(1).map((s, i) => ({ gap: s.time - feed[i].time, points: s.points }));
    let time = feed[feed.length - 1].time;
    for (let i = 0; time < limit; i++) {
      const next = gaps[i % gaps.length];
      time = Math.max(time + Math.max(next.gap, 0.5), i === 0 ? end : 0);   // 만들던 것은 기록이 끝난 뒤에 완성된다
      feed.push({ time, points: next.points });
    }
    const penaltyRate = lose.reduce((sum, p) => sum + p.points, 0) / Math.max(end, 1);
    const events = feed.concat(lose).sort((a, b) => a.time - b.time);
    let points = full * start, now = 0, at = 0;
    const dt = 0.05, result = (win, t) => ({ known: true, win, time: t, fullness: Math.max(0, Math.min(1, points / full)), guessed: t > end + 0.5 });
    while (now < limit) {
      now += dt;
      const fullness = points / full;
      let step = 0;
      while (step < steps.length && fullness >= steps[step]) step++;
      points -= digest[step] * dt;
      if (now > end) points += penaltyRate * dt;
      while (at < events.length && events[at].time <= now) {
        points += events[at++].points;
        if (points >= full) return result(true, now);
      }
      if (points <= 0) return result(false, now);
    }
    return result(false, limit);
  }

  function attemptsOf(tables, round) {
    const parts = {};
    for (const [table, map] of [['sandwiches', s => ({ time: num(s.time), score: num(s.score) })], ['penalties', p => ({ time: num(p.time), amount: num(p.amount) })]])
      for (const row of tables[table]) {
        const id = attemptId(row);
        (parts[id] = parts[id] || { sandwiches: [], penalties: [] })[table].push(map(row));
      }
    return tables.rounds.filter(r => +r.round === round).map(r => {
      const part = parts[attemptId(r)] || { sandwiches: [], penalties: [] };
      part.sandwiches.sort((a, b) => a.time - b.time);
      return { row: r, end: num(r.seconds), full: num(r.full), start: num(r.start), limit: num(r.limit), ...part };
    });
  }

  // 소화력 배수마다의 예상 승률. 사람마다 첫 도전만 쓴다.
  function sweep(firsts, options) {
    const list = [];
    for (let i = 4; i <= 30; i++) {
      const rate = i / 20;
      const runs = firsts.map(a => replay(a, options.base.map(d => d * rate), options.steps)).filter(r => r.known);
      list.push({ rate, n: runs.length, win: share(runs, r => r.win), guessed: share(runs, r => r.guessed) });
    }
    return list;
  }

  // 앞 라운드를 못 깨서 이 라운드에 못 온 사람. 앞을 쉽게 바꾸면 이 사람들도 오므로 소화력을 정할 때 넣는다.
  // 1라운드 첫 판을, 온 사람들이 1라운드보다 느려진 비율만큼 늘려서 어림한다. Backspace는 1라운드에서 한 만큼 벌칙을 준다.
  function missing(firsts, round1) {
    const speed = a => num(a.row.keysPerSecond), here = new Map(firsts.map(a => [a.row.player, a]));
    const ratios = round1.filter(a => here.has(a.row.player) && speed(a) > 0 && speed(here.get(a.row.player)) > 0).map(a => speed(here.get(a.row.player)) / speed(a));
    if (ratios.length < LIMITS.few) return [];
    const slower = median(ratios), penalty = median(firsts.map(a => num(a.row.penalty)));
    return round1.filter(a => !here.has(a.row.player)).map(a => {
      const end = a.end / slower, count = num(a.row.backspace);
      return { ...a, end, sandwiches: a.sandwiches.map(s => ({ ...s, time: s.time / slower })),
        penalties: penalty > 0 ? Array.from({ length: count }, (_, i) => ({ time: end * (i + 1) / (count + 1), amount: penalty })) : [] };
    });
  }

  // ---------- 라운드마다 ----------

  function roundStats(tables, round, speedOf, options, round1 = []) {
    const attempts = attemptsOf(tables, round);
    const byPlayer = new Map();
    for (const a of attempts) byPlayer.set(a.row.player, (byPlayer.get(a.row.player) || []).concat(a));
    for (const list of byPlayer.values()) list.sort((a, b) => a.row.attempt - b.row.attempt);
    const people = [...byPlayer.values()], firsts = people.map(l => l[0]);
    const cleared = people.filter(l => l.some(a => won(a.row)));
    const wins = firsts.filter(a => won(a.row)).length;
    const fails = attempts.filter(a => !won(a.row));
    const speeds = firsts.map(a => num(a.row.keysPerSecond)).filter(s => s > 0);
    const known = firsts.filter(a => speedOf.has(a.row.player));
    const middle = median(known.map(a => speedOf.get(a.row.player)));
    const slow = known.filter(a => speedOf.get(a.row.player) <= middle);
    const answers = tables.answers.filter(a => +a.round === round);
    const stats = {
      round, n: people.length, wins, firstWin: people.length ? wins / people.length : null, firstRange: range(wins, people.length),
      slowWin: slow.length ? share(slow, a => won(a.row)) : null,
      cleared: cleared.length, stuck: people.length - cleared.length,
      tries: median(cleared.map(l => l.findIndex(a => won(a.row)) + 1)), maxTries: Math.max(0, ...people.map(l => l.length)),
      fails: fails.length, failed: {}, speed: [0.2, 0.5, 0.8].map(q => quantile(speeds, q)),
      hard: share(answers, a => a.difficulty === 'Hard'), easy: share(answers, a => a.difficulty === 'Easy'),
      fun: median(answers.filter(a => num(a.fun) > 0).map(a => num(a.fun))), answers: answers.length, people, attempts, firsts
    };
    for (const a of fails) stats.failed[a.row.result] = (stats.failed[a.row.result] || 0) + 1;
    if (round >= 1 && round <= 3) {
      stats.rate = median(firsts.map(a => num(a.row.digest) / options.base[0]));   // "12.8/17.6/21.6"의 첫 값
      const absent = missing(firsts, round1);
      stats.absent = absent.length;
      stats.sweep = sweep(firsts.concat(absent), options);
      stats.suggest = suggest(stats, options.targets[round]);
    }
    return stats;
  }

  // 목표를 이루는 가장 센 소화력. 사람이 적으면 조금만 바꾸고, 너무 적으면 정하지 않는다.
  function suggest(stats, target) {
    const known = stats.sweep[0].n - stats.absent;   // 어림한 사람은 사람 수로 치지 않는다
    if (known < LIMITS.few) return { rate: null, why: `쓸 수 있는 첫 도전 기록이 ${known}명뿐` };
    const good = stats.sweep.filter(s => s.win >= target);
    const best = good.length ? good[good.length - 1] : stats.sweep[0];
    let rate = best.rate, why = good.length ? '' : '가장 약한 소화력으로도 목표에 못 미침. 수치 말고 규칙·안내를 본다';
    if (known < LIMITS.enough) {
      const low = stats.rate * (1 - LIMITS.maxChange), high = stats.rate * (1 + LIMITS.maxChange);
      if (rate < low || rate > high) why = `계산으로는 ${rate.toFixed(2)}. ${known}명이라 한 번에 15%까지만`;
      rate = Math.min(high, Math.max(low, rate));
    }
    const near = stats.sweep.reduce((a, b) => Math.abs(b.rate - rate) < Math.abs(a.rate - rate) ? b : a);
    return { rate, win: near.win, guessed: near.guessed, why };
  }

  // 4라운드: 자는 마녀 대신 동물이 먹은 샌드위치에 맞는 약초를 넣었나 (토끼 = 진정제, 거북이 = 각성제)
  function herbs(tables) {
    const fed = tables.sandwiches.filter(s => +s.round === 4 && (s.eater === 'Hare' || s.eater === 'Turtle'));
    return { n: fed.length, right: share(fed, s => s.herb === (s.eater === 'Hare' ? 'Sleepy' : 'Zippy')) };
  }

  // ---------- 무엇부터 고칠까 (계획 문서 4장) ----------
  // order 1: 그만두는 곳, 2: 규칙을 모르는 곳, 3: 수치
  function findings(stats, herb, options) {
    const list = [], pct = v => `${Math.round(v * 100)}%`;
    const advice = s => s.suggest.rate === null ? '소화력을 아직 정하지 않는다: ' + s.suggest.why : `소화력 추천: ${s.rate.toFixed(2)} → ${s.suggest.rate.toFixed(2)}` + (s.absent ? ' (못 온 사람까지 넣은 값)' : '');
    const add = (order, round, what, todo) => list.push({ order, round, what, todo });
    for (const s of stats) {
      if (!s.n) continue;
      const left = s.stuck / s.n, target = options.targets[s.round];
      if (s.n < LIMITS.few) {
        add(0, s.round, `${s.n}명뿐이다`, '수치를 정하지 않는다. 한 명씩 읽고 사람을 더 모은다');
        continue;
      }
      if (s.round === 0) {
        if (left >= 0.2) add(1, 0, `${pct(left)}가 튜토리얼을 끝내지 못했다`, '튜토리얼을 줄이거나 안내를 고친다');
        continue;
      }
      if (left >= 0.25) add(1, s.round, `${pct(left)}가 못 깨고 멈췄다 (가장 많이 한 사람 ${s.maxTries}번)`, '가장 먼저 고친다. 이 라운드를 확실히 쉽게 한다');
      if (s.answers >= LIMITS.few && s.fun <= 2) add(1, s.round, `재미의 가운데 값이 ${s.fun}`, '소화력이 아니라 규칙·연출을 고친다');

      const lost = s.people.filter(l => !won(l[0].row));
      if (s.round === 1 && lost.length >= 3 && share(lost, l => l[1] && won(l[1].row)) >= 0.5)
        add(2, 1, '첫 판을 진 사람의 절반 이상이 바로 다음 판에 깼다', '게이지를 몰랐을 수 있다. 소화력보다 게이지 안내를 고친다');
      const starved = s.attempts.filter(a => a.row.result === 'Starved');
      if (starved.length >= 3 && median(starved.map(a => num(a.row.lostStars) / Math.max(1, a.sandwiches.length))) >= 1)
        add(2, s.round, '굶어서 진 판에서 샌드위치마다 별을 1개 넘게 잃었다', '규칙을 모르는 것이다. 주문서와 안내를 고친다');
      if (s.round === 3) {
        const bugs = s.attempts.reduce((n, a) => n + num(a.row.bugs), 0), chased = s.attempts.reduce((n, a) => n + num(a.row.chased), 0);
        if (bugs >= 10 && chased / bugs < 0.5) add(2, 3, `벌레를 ${pct(chased / bugs)}만 내쫓았다`, '[ 표시를 더 눈에 띄게 하거나 벌레 비중을 바꾼다');
      }
      if (s.round === 4 && herb.n >= 10) {
        if (herb.right < 0.6) add(2, 4, `동물에게 맞는 약초를 준 비율이 ${pct(herb.right)}`, '쪽지와 안내를 고친다. 경주 수치는 그 뒤에');
        else if ((s.failed.HareWon || 0) >= s.fails / 2 && s.firstWin < target - LIMITS.off) add(3, 4, '약초는 맞게 줬는데 토끼가 이겼다', '토끼를 느리게 하거나 약효를 올린다');
      }
      if (s.round === 4 && s.fails >= 3 && (s.failed.Starved || 0) >= s.fails / 2) add(3, 4, '진 판의 절반 이상이 굶어서 졌다', '4라운드 소화력을 내린다');

      if (s.firstWin < target - LIMITS.off) {
        if (s.answers >= LIMITS.few && s.hard < 0.3 && left < 0.25) add(3, s.round, `첫 승률 ${pct(s.firstWin)}로 낮지만 어렵다는 답이 적고 계속 했다`, '좋은 어려움일 수 있다. 그대로 두고 지켜본다');
        else add(3, s.round, `첫 승률 ${pct(s.firstWin)}, 목표 ${pct(target)}보다 낮다`, s.round === 4 ? '위의 진 이유를 보고 정한다' : advice(s));
      } else if (s.firstWin > target + LIMITS.off) {
        if (s.answers >= LIMITS.few && s.hard >= 0.5) add(3, s.round, '잘 깨는데 절반이 어렵다고 했다', '수치보다 규칙과 눈의 피로를 먼저 본다');
        else add(3, s.round, `첫 승률 ${pct(s.firstWin)}, 목표 ${pct(target)}보다 높다`, s.round === 4 ? '두 동물의 빠르기 차이를 키운다' : advice(s));
      }
      const timeUp = s.attempts.filter(a => a.row.result === 'TimeUp');
      if (timeUp.length >= 3 && share(timeUp, a => num(a.row.fullness) >= options.steps[1]) >= 0.5)
        add(3, s.round, '시간이 다 된 판의 절반 이상이 게이지 75%를 넘기고 멈췄다', '맨 위 소화력(27)만 내리는 것도 비교한다');
      if (s.round === 1 && s.speed[0] && s.speed[2] / s.speed[0] >= 1.8)
        add(3, 1, `빠른 사람이 느린 사람보다 ${(s.speed[2] / s.speed[0]).toFixed(1)}배 빠르다`, '수치 하나로 못 맞춘다. 느린 쪽에 맞추고, 여러 번 지면 돕는 방법을 정한다');
    }
    return list.sort((a, b) => a.order - b.order || a.round - b.round);
  }

  function analyze(data, given = {}) {
    const options = { ...DEFAULTS, ...given };
    const { tables, dropped, group } = clean(data, options);
    const speedOf = new Map();   // 튜토리얼의 속도 = 기본 실력
    for (const r of tables.rounds) if (+r.round === 0 && won(r) && num(r.keysPerSecond) > 0 && !speedOf.has(r.player)) speedOf.set(r.player, num(r.keysPerSecond));
    const first = roundStats(tables, 1, speedOf, options);
    const stats = [0, 1, 2, 3, 4].map(round => round === 1 ? first : roundStats(tables, round, speedOf, options, round > 1 ? first.firsts : []));
    const last = new Map();      // 사람마다 마지막으로 본 화면
    for (const s of tables.screens) last.set(s.player, s.screen + (s.round !== '' && +s.round > 0 ? ` ${s.round}` : ''));
    const lastScreens = {};
    for (const s of last.values()) lastScreens[s] = (lastScreens[s] || 0) + 1;
    const players = new Set(tables.screens.concat(tables.rounds).map(r => r.player)).size;
    const herb = herbs(tables);
    return { options, group, dropped, unknown: data.unknown, players, stats, herb, lastScreens, findings: findings(stats, herb, options) };
  }

  return { TABLES, DEFAULTS, empty, addFile, groups, analyze, replay };
})();
if (typeof module !== 'undefined') module.exports = Playtest;
