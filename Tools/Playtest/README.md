# 플레이테스트 기록: 받기와 분석

계획은 `Docs/플레이테스트/레벨디자인_계획.md`. 여기는 도구와 기록의 형식이다.

| 파일 | 하는 일 |
|---|---|
| `receive.gs` | 구글 시트에 붙여 넣는 코드. 게임이 보낸 기록을 표마다 쌓는다 |
| `report.html` | 브라우저로 열고 기록 파일을 넣으면 보고서가 나온다. 인터넷이 필요 없다 |
| `analyze.js` | 보고서의 계산. 소화 규칙은 게임의 `WitchHunger.cs`와 같아야 한다 |
| `test.js` | 가짜 기록으로 하는 시험. `node test.js [실제 기록 폴더]` |

## 구글 시트 만들기 (한 번만, 사용자가)

1. 구글 시트를 새로 만들고 **확장 프로그램 → Apps Script**를 연다.
2. 있던 코드를 지우고 `receive.gs`를 통째로 붙여 넣는다. 맨 위 `KEY`를 아무 글자로 바꾸고 저장한다.
3. **배포 → 새 배포 → 웹 앱**. 실행: **나**, 액세스 권한: **모든 사용자**. 처음에는 권한 확인 창이 뜬다.
4. 나온 웹 앱 주소(`/exec`로 끝남)와 `KEY`를 Claude에게 알려 주면 게임에 넣는다.
5. 코드를 고치면 **배포 관리 → 수정 → 새 버전**으로 올려야 바뀐다. 주소는 그대로다.

시트 자체는 공유하지 않는다. 주소로는 쓰기만 되고 읽을 수 없다. 다만 게임 파일을 뜯으면 주소와 `KEY`가 보이므로, 누군가 가짜 기록을 보낼 수는 있다.

## 분석하기

1. 시트를 다시 열면 **플레이테스트 → 기록 내려받기** 메뉴가 있다. `playtest.json`을 받는다.
2. `report.html`을 더블 클릭해 열고 그 파일을 넣는다. zip으로 받은 csv들을 한꺼번에 넣어도 된다.

## 기록의 형식

모든 표의 앞 네 칸은 같다. 칸의 순서는 `receive.gs`의 `TABLES`가 기준이다. 쉼표는 값에 쓰지 않는다.

| 칸 | 뜻 |
|---|---|
| player | 처음 켤 때 무작위로 만든 번호. 이름이 아니다 |
| session | 켤 때마다 새 번호 |
| build | 빌드 번호. 에디터에서는 `editor`라고 쓰고, 분석에서 저절로 빠진다 |
| rules | 수치 묶음의 이름. `PlaytestRules`의 수치를 바꾸면 이것도 바꾼다 |

| 표 | 한 줄 | 조심할 것 |
|---|---|---|
| rounds | 라운드 한 판 | round 0 = 튜토리얼(끝내면 result `Done`). attempt는 게임을 껐다 켜도 이어서 센다. full·start·limit = 게이지 만점·시작·제한 시간. hare·turtle = 끝났을 때 달린 바퀴 |
| zones, keys | 조리대 확정, 키 하나 | 지금 게임의 기록과 같다 |
| sandwiches | 완성한 샌드위치 | time = 라운드 시작부터의 초(장면 제외). fullness = 먹기 전. eater = Witch / Hare / Turtle. herb = None / Sleepy / Zippy |
| penalties | Backspace 벌칙 | time은 위와 같다. amount = 깎인 점수(양수) |
| screens | 화면이 바뀔 때 | seconds = 게임을 켠 뒤. screen = Launch, Thanks, Intro, Settings, Tutorial, Gauge, Round, Result, Clear, Quit |
| answers | 라운드 뒤 질문 | difficulty = Easy / Right / Hard, fun = 1~5. 건너뛰면 줄이 없다 |

게임이 보내는 묶음: `{ "key": KEY, "id": "묶음마다 다른 번호", "tables": { "rounds": [[...]], ... } }`. 답이 `ok`면 지우고, 아니면 파일에 두었다가 **같은 id로** 다시 보낸다.
