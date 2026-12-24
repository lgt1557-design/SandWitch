// 구글 시트의 Apps Script에 붙여 넣는 코드. 게임이 보낸 플레이 기록을 표마다 한 시트에 쌓는다.
// 읽는 길(doGet)은 일부러 만들지 않는다: 주소를 알아도 쓰기만 된다. 만드는 순서는 README.md
const KEY = 'CHANGE-ME';   // 게임에 넣는 값과 같게. 비밀번호가 아니라 엉뚱한 요청을 거르는 표시다
const COMMON = 'player,session,build,rules,';
const TABLES = {
  rounds: COMMON + 'round,bins,attempt,result,seconds,fullness,sandwiches,score,keysPerSecond,keys,wrong,backspace,lostStars,digest,penalty,bugs,chased,toTurtle,toHare,naps,plain,sleepy,zippy,full,start,limit,hare,turtle',
  zones: COMMON + 'round,bins,attempt,practice,stage,order,zone,recipe,required,pressed,wrong,backspace,lostStars,verdict,seconds,kpm,accuracy,score,pace,paceStage,grade,streak,fullness,bug,chased',
  keys: COMMON + 'round,bins,attempt,practice,stage,order,zone,key,isNew,prev,distance,seconds,right,expected',
  sandwiches: COMMON + 'round,attempt,number,time,score,stars,fullness,eater,herb,hare,turtle',
  penalties: COMMON + 'round,attempt,time,amount',
  screens: COMMON + 'seconds,screen,round,attempt',
  answers: COMMON + 'round,attempt,result,difficulty,fun'
};
const MAX_BYTES = 500000, MAX_ROWS = 3000;

// 받는 것: { key, id, tables: { rounds: [[...], ...], ... } }. 답: ok | again | bad
function doPost(e) {
  const reply = word => ContentService.createTextOutput(word);
  let body;
  try {
    if (e.postData.contents.length > MAX_BYTES) return reply('bad');
    body = JSON.parse(e.postData.contents);
  } catch (error) { return reply('bad'); }
  if (!body || body.key !== KEY || !/^[\w-]{8,64}$/.test(body.id) || !body.tables) return reply('bad');

  const ready = {};
  for (const name in body.tables) {
    const rows = body.tables[name];
    if (!Object.prototype.hasOwnProperty.call(TABLES, name) || !Array.isArray(rows) || rows.length > MAX_ROWS) return reply('bad');
    const width = TABLES[name].split(',').length;
    if (rows.some(r => !Array.isArray(r) || r.length !== width)) return reply('bad');
    // '=' 등으로 시작하는 글자가 시트에서 수식으로 실행되지 않게 한다
    if (rows.length) ready[name] = rows.map(r => r.map(v => { const s = String(v).slice(0, 200); return /^[=+@]/.test(s) ? ' ' + s : s; }));
  }

  const lock = LockService.getScriptLock();
  if (!lock.tryLock(20000)) return reply('again');   // 게임이 다음에 다시 보낸다
  try {
    // 답을 못 받은 게임이 같은 묶음을 다시 보내도 두 번 쌓지 않는다
    const sent = sheetOf('_batches', ['id', 'received']);
    if (sent.getRange('A:A').createTextFinder(body.id).matchEntireCell(true).findNext()) return reply('ok');
    for (const name in ready) append(sheetOf(name, TABLES[name].split(',')), ready[name]);
    append(sent, [[body.id, new Date().toISOString()]]);
    SpreadsheetApp.flush();
    return reply('ok');
  } finally { lock.releaseLock(); }
}

function sheetOf(name, header) {
  const book = SpreadsheetApp.getActive();
  let sheet = book.getSheetByName(name);
  if (!sheet) { sheet = book.insertSheet(name); append(sheet, [header]); sheet.setFrozenRows(1); }
  return sheet;
}

function append(sheet, rows) {
  const first = sheet.getLastRow() + 1, missing = first + rows.length - 1 - sheet.getMaxRows();
  if (missing > 0) sheet.insertRowsAfter(sheet.getMaxRows(), missing);
  // 글자로 넣는다. 안 그러면 소화력 "12/10/8"이 날짜로 바뀐다
  sheet.getRange(first, 1, rows.length, rows[0].length).setNumberFormat('@').setValues(rows);
}

// ---------- 시트 메뉴: 분석 도구에 넣을 파일 하나로 내려받기 ----------

function onOpen() {
  SpreadsheetApp.getUi().createMenu('플레이테스트').addItem('기록 내려받기', 'showDownload').addToUi();
}

function showDownload() {
  const html = `<button id="b" disabled>준비 중...</button><script>
    google.script.run.withFailureHandler(e => b.textContent = '실패: ' + e.message).withSuccessHandler(text => {
      b.textContent = 'playtest.json 받기'; b.disabled = false;
      b.onclick = () => { const a = document.createElement('a'); a.href = URL.createObjectURL(new Blob([text], { type: 'application/json' })); a.download = 'playtest.json'; a.click(); };
    }).exportAll();</script>`;
  SpreadsheetApp.getUi().showModalDialog(HtmlService.createHtmlOutput(html).setWidth(320).setHeight(80), '기록 내려받기');
}

function exportAll() {
  const all = {};
  for (const name in TABLES) {
    const sheet = SpreadsheetApp.getActive().getSheetByName(name);
    if (sheet) all[name] = sheet.getDataRange().getDisplayValues();
  }
  return JSON.stringify(all);
}
