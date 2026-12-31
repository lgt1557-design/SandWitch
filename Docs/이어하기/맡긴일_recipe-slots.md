# 느린 해금, 15칸 조리대, 새 재료와 메뉴 (2026-12-31에 맡김)

> 브랜치 `claude/recipe-slots-…`. 가게 세션이 맡긴 글 그대로다. 끝나면 지운다.

## 배경
SandWitch는 1인 개발 Unity 게임이고 공모전 제출이 2027-01-11이다. 지금은 쿼터뷰 샌드위치 가게(씬 `Lunch.unity`)를 만든다. 사용자는 재료가 너무 빨리 열린다고 했고, 2026-12-31에 `Docs/레시피와_칸_제안.md` 5장의 넷을 모두 추천대로 정했다: 오른쪽에 T G B를 더해 구역마다 15칸, 재료 여섯과 메뉴 여섯 그대로, 하루에 하나쯤 열리는 평판 11,500(임시), 하던 저장은 연 단계를 지키고 이어 가기. 세 세션이 동시에 일하고(turtle-cook, guest-flow, recipe-slots), 병합과 Unity 확인, 사용자에게 묻는 일은 가게 세션(이 세션을 연 세션)이 맡는다.

## 할 일
`Docs/레시피와_칸_제안.md`를 끝까지 읽고 4장의 조각 1, 2, 3, 4를 순서대로 만든다. 조각마다 따로 커밋한다. 5번(숫자 다시 계산)은 하지 않는다. `Docs/가게_초안.md` 7장과 9장, `Docs/게임데이터.md`도 필요한 곳을 읽는다.

1. 느린 해금: `LunchRules.asset`의 `steps`를 3장의 표대로 바꾸고 야채와 매운 이탈리안을 나눈다. 저장 버전은 지금 10이니 11로 올리고, 버전 10 이하의 저장은 이미 연 단계를 세어 새 숫자에서 그 단계의 평판으로 옮긴다. 열었던 메뉴가 다시 닫히면 안 된다. 평판이 없던 더 옛 저장도 전처럼 읽혀야 한다. 새 메뉴의 단계는 그 메뉴가 있는 조각에서 더한다. `ShopDayCheck`에 옮기기 검사를 더한다.
2. 15칸: T G B를 `PlaytestRules.asset`의 15칸 판, `StockDeskView`, `OrderGuideView`, 상점, 손질대, 조리대 화면에 넣는다. 아직 안 열린 칸은 지금처럼 비워 둔다. 그림 주문은 12칸 안에서 그대로 둔다. 예전 숲 스테이지와 시작 화면이 같은 표를 쓰면 그쪽이 바뀌지 않게 한다. 조리대 몸통은 `Prop_Counter12Low`를 한 칸 넓힌 것을 Blender로 만든다(화면 없이 실행. Blender는 이 세션만 쓴다). 지금 것과 나란히 찍은 그림을 `Docs/Art/시안/`에 남긴다.
3. 바비큐 베이컨과 버섯 치즈.
4. 새우 아보카도, 게살, 연어 루꼴라, 바다 모둠. 훈제연어의 데이터와 그림을 넣는다. 덩어리 모양 여섯은 만들지 않는다(지금의 둥근 덩어리로 둔다).

씬을 고쳐야 하면 `Lunch.unity`를 직접 고치지 말고 에디터 메뉴로 만든다. 여러 번 눌러도 결과가 같아야 한다. 이름과 글은 한국어와 영어를 모두 넣는다. 음식 이름의 코드는 Sandwich로 쓴다.

고쳐도 되는 것: `ShopDay`, `ShopProgress`, `ShopSaveData`와 저장 코드, `ShopDayCheck`, `PlaytestRules`와 그 에셋, 재료와 메뉴의 데이터, `StockDeskView`, `StockDeskSetup`, `OrderGuideView`, 조리대 화면의 코드, `GameText.csv`, 새 에디터 메뉴. `LunchRules.asset`은 `steps:`만 고친다. 위쪽 손님 수치와 `LunchRules.cs`는 guest-flow가 고친다.
고치지 말 것: `Lunch.unity`, `GuestQueue`, `LunchGuest`, `GuestSeats`, `LunchGuestsView`, `LunchOrders`, `LunchRun`, `StaffServer`, `Waiter`(guest-flow), `StaffCook`, `StaffCookSetup`, `CounterTop`, `SandwichesView`(turtle-cook), `Jua SDF.asset`. 꼭 필요하면 고치지 말고 무엇이 필요한지 보고한다.

문서: `Docs/스테이지_코드_설명서.md`는 이 작업이 바꾼 스크립트의 설명만, `Docs/게임데이터.md`는 새 재료와 메뉴만 고친다. `Docs/이어하기/새재료와15칸_넘겨주기.md`에 누를 메뉴, Play로 볼 것, 남은 아트, 정할 것과 추천을 적는다. 기획서, `가게_초안.md`, `가게_다음작업.md`는 가게 세션이 적는다.

규칙: `CLAUDE.md`를 따른다. Unity 에디터(Unity MCP)는 쓰지 않는다. 컴파일은 메인 폴더 `C:/SandWitch/SandWitch_Unity/Library`의 참조를 읽기만 해서 Unity 밖에서 확인한다. 사용자의 저장 파일(`AppData/LocalLow/Shaha/SandWitch`)은 읽기만 한다. VARCO 크레딧을 쓰지 않는다. 고를 것은 사용자에게 묻지 말고 추천안을 넣은 뒤 보고한다. 자기 브랜치에 한국어 메시지로 커밋까지만 하고 푸시와 병합은 하지 않는다.

끝났다는 기준: 네 조각이 커밋되어 있고, 컴파일이 통과하고, 누를 메뉴와 볼 것과 확인하지 못한 것을 짧게 보고했다. 막히면 끝난 조각까지 커밋하고 보고한다.
