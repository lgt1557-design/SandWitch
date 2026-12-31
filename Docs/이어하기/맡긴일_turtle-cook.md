# 조리 직원 거북이의 동작과 발판을 게임에 잇기 (2026-12-31에 맡김)

> 브랜치 `claude/turtle-cook-…`. 가게 세션이 맡긴 글 그대로다. 끝나면 지운다.

## 배경
SandWitch는 1인 개발 Unity 게임이고 공모전 제출이 2027-01-11이다. 지금은 쿼터뷰 샌드위치 가게(씬 `Lunch.unity`)를 만든다. 다른 계정의 세션이 사용량 한도로 멈춘 일을 이어받는다. 사용자는 2026-12-31에 거북이의 동작은 B 섞고 톡톡, 자리는 "가"(발판에 서고 팁 항아리와 완성한 쟁반도 비켜 놓기), 발판 모양은 추천인 B 낮은 발판으로 정했다. 동작 `Cook`과 `CookRest`는 `Char_Turtle.fbx`에, 발판은 `Assets/_Project/Art/Env/Shop/Prop_CookStool.fbx`와 `T_Shop_CookStool_Color.png`로 이미 들어 있다. 세 세션이 동시에 일하고(turtle-cook, guest-flow, recipe-slots), 병합과 Unity 확인, 사용자에게 묻는 일은 가게 세션(이 세션을 연 세션)이 맡는다.

## 할 일
`Docs/이어하기/거북이동작_넘겨주기.md`를 먼저 읽고 "남은 일" 2, 3, 4, 6, 7번을 한다. 5번 발판은 끝났다. `Docs/가게_다음작업.md` 1장과 `Docs/가게_초안.md`의 조리 직원 부분도 읽는다.

할 일
- `TurtleSitting.controller`에 `Cook`, `CookRest` 상태를 더한다. 손님 거북이와 함께 쓰므로 있는 상태는 그대로 둔다.
- `StaffCook.cs`: 일을 맡으면 `Cook`, 비면 `CookRest`로 짧게 `CrossFade`한다. 이어서 다음 일을 맡으면 끊지 않는다. 두 거북이의 시작을 어긋나게 한다.
- `StaffCookSetup.cs`: 메뉴 한 번으로 거북이의 새 자리와 높이, 발판(재질 포함, 거북이와 함께 켜지고 꺼짐), 팁 항아리, 완성한 쟁반의 자리까지 씬에 들어가게 한다. 여러 번 눌러도 결과가 같아야 한다. 발판의 높이는 `stool.py`에서 0.30(바닥 0.05 포함인지 문서의 0.25와 견주어 확인), 원점은 바닥 가운데다.
- `CounterTop`과 `SandwichesView`: 놓는 자리를 자리 셋의 목록으로 바꿔 항아리를 건너뛰게 한다. 넷 이상 쌓일 때 어떻게 되는지 확인하고, 겹치지 않는 간단한 방법을 넣고 보고한다.
- `Docs/스테이지_코드_설명서.md`는 이 작업이 바꾼 스크립트의 설명만 고친다. 변경 이력과 `Docs/스테이지_기획서.md`는 가게 세션이 적는다.
- `거북이동작_넘겨주기.md`를 고쳐 누를 메뉴의 이름, Play로 볼 것, 확인하지 못한 것을 적는다.

고치지 말 것: `Lunch.unity`(메뉴로만 바뀌게 한다), `GuestQueue`, `LunchGuest`, `GuestSeats`, `LunchGuestsView`, `LunchRun`, `StaffServer`, `LunchRules`(guest-flow가 고친다), `ShopDay`, `ShopProgress`, 저장 코드, `GameText.csv`, 조리대와 상점 코드(recipe-slots가 고친다), `SandwichBoard`, `SandwichModel`, `Jua SDF.asset`. 꼭 필요하면 고치지 말고 무엇이 필요한지 보고한다.

규칙: `CLAUDE.md`를 따른다. Unity 에디터(Unity MCP)와 Blender는 쓰지 않는다. 컴파일은 메인 폴더 `C:/SandWitch/SandWitch_Unity/Library`의 참조를 읽기만 해서 Unity 밖에서 확인한다. VARCO 크레딧을 쓰지 않는다. 고를 것은 사용자에게 묻지 말고 추천안을 넣은 뒤 가게 세션에 보고한다. 자기 브랜치에 한국어 메시지로 커밋까지만 하고 푸시와 병합은 하지 않는다.

끝났다는 기준: 컴파일 오류가 없고, 커밋되어 있고, 누를 메뉴와 확인할 것과 확인하지 못한 것을 짧게 보고했다.
