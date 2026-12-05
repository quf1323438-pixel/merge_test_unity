# 지도 · 조우 · 상점 · 턴 연결 구조

2026-12-05 구조 검토안. 실제 구현 전 설계이며 현재 스크립트의 동작은 변경하지 않았다.

## 구현 수준

일반 필드, 명확한 메서드, if/switch/for/List로 작성한다. UI 참조는 SerializeField로 연결한다. LINQ, 서비스 로케이터, 전역 싱글턴, 별도 DI 프레임워크는 도입하지 않는다. 기존 CardBattleContext 추상 클래스는 팀원 플레이어·몬스터 구현과 카드 효과를 연결하는 용도로 유지한다.

## 화면과 데이터

한 실행 씬에서 지도·전투·상점·조우 패널을 전환한다. 카드 DB, 실제 덱, 런 데이터가 있는 오브젝트는 화면 전환으로 끄지 않는다. 지도 경로와 방문 상태도 해당 런 동안 유지한다. 새 게임을 선택했을 때만 지도와 시작 덱을 다시 생성한다.

GameUI는 패널 표시만, StageManager는 방 진입/완료 순서만, TurnManager는 전투 턴 순서만 담당한다. 상점 구매와 조우 강화는 같은 실제 소유 카드 객체를 사용한다.

## 기존 파일 수정

| 파일 | 맡을 일과 수정 |
|---|---|
| MapNode.cs | 기존 랜덤 경로 생성 재사용. 함수 지역변수였던 노드/연결 정보를 보관하고 다음 경로 검사에 사용. GenerateMap, CanSelectRoom, SelectRoom, CompleteCurrentRoom, RefreshNodes로 흐름 분리. 생성 버튼으로 진행 지도가 실수로 초기화되지 않도록 새 게임에서만 호출. 마지막 보스도 선택·완료 가능한 노드로 생성. 선은 raycastTarget=false. |
| RoomNode.cs | type 외 row/column/visited 상태, MapNode 참조와 연결 노드 목록 보유. Initialize, SetAvailable, SetVisited, OnPointerClick. 좌클릭이고 선택 가능한 노드일 때만 MapNode에 전달. 임의 FindAnyObjectByType 상점 탐색 제거. |
| StageManager.cs | 빈 일반 클래스를 MonoBehaviour로 변경. BeginRun, EnterRoom, CompleteRoom, ReturnToMap, EndRun. 현재 방 처리 중 다른 노드 선택 차단. 전투 패배는 실패 처리, 방 완료는 방문 확정 후 지도 복귀. 보스 완료는 결과 화면. 화면 복귀와 방 완료를 분리해 보상 중복/상점 재고 재생성 방지. |
| TurnManager.cs | StartBattle, BeginPlayerTurn, EndPlayerTurn, MonsterTurn, EndBattle. 드로우 완료 전 종료 버튼 비활성화. 몬스터 행동 묶음은 한 번만 실행. 전투 종료/컴포넌트 비활성화 때 진행 중 코루틴 중단. 카드 효과의 강제 턴 종료도 같은 경로로 몬스터 턴 시작. |
| Shop.cs | 기존 private Gold와 owned를 공용 런 골드/실제 덱 참조로 전환. EnterShop, RefreshOffers, SelectBuyCard, Purchase, SelectSellCard, Sell, LeaveShop. 빈 상품/4개 미만 상품/잘못된 인덱스/재고 소진/금액 부족 검사. 같은 방에 다시 표시해도 무료 재입고되지 않게 방 단위 재고 보관. 구매 시 복사본 한 장을 실제 덱에 추가. 판매 시 선택한 실제 카드 한 장만 제거. |
| ShopCards.cs | ID·가격 중심의 상품 설정으로 유지. 이름·이미지는 CardDatabase에서 조회해 중복 데이터 축소. 같은 ID 여러 장을 판매할 때는 실제 CardDefinition 객체로 구분. |
| Unknown.cs | EncounterController.cs로 이름과 클래스를 함께 정리. EnterEncounter, SelectCard, SelectSeal, SelectUpgrade, ConfirmEncounter, SkipEncounter. 검표원은 카드 한 장에 인장 하나, 인쇄공은 카드 한 장의 선택 수치 하나를 강화. 성공 후 현재 조우 소비 처리. 이미 끝낸 조우 재실행 차단. |

## 카드 브랜치 수정

| 파일 | 수정 범위 |
|---|---|
| HandManager.cs | PrepareDeck(job)은 새 게임에서만 호출. BeginStage()는 새 전투에서만 호출. 턴 드로우 장수를 TurnManager가 전달할 수 있도록 ChangeTurn에 호환 가능한 인자 또는 별도 BeginPlayerTurn(count) 추가. 카드 효과로 Monster 전환 시 TurnManager에 알리는 호출/이벤트를 추가. 새 호출 흐름이 기존 효과의 턴 종료 처리와 중복되지 않도록 검사. 판매용 RemoveOwnedCard는 전투 밖 실제 소유 카드인지 검증하며 한 장 제거. |
| Deck.cs | RemoveOwnedCard(card) 추가. 실제 객체 한 장을 네 더미에서 제거하되 소멸 여부와 임시 생성 카드 판매 제한을 검사. GetOwnedCards()는 재사용. |
| CardEffectResolver.cs | 효과 본문은 재사용. 카드에 의한 강제 턴 종료가 TurnManager로 이어지는 경로 정리. 컷!의 EndStage(false)는 보상 없이 현재 방 완료로 전달. 일반 승리와 도주를 구분. |
| CardBattleContext.cs | 기존 인터페이스 유지. 실제 체력·마나·적 목록과 전투 종료를 연결하는 기준으로 사용. |
| CardUpgradeRules.cs | 기존 5개 강화 항목 재사용. 피그마 08에는 공격력·마나비용·치명타가 언급되지만 비용/치명타 강화량·상한은 아직 미확정. 해당 항목을 추가하려면 카드 데이터와 실제 비용/치명타 계산을 함께 변경해야 한다. |
| CardDefinition.cs / CardSealEffects.cs / StagePropEffects.cs | 기존 인장 부여·효과·물리 카드 구분 재사용. 새 게임과 새 전투의 초기화 호출 시점만 검증. |
| TurnTestController / DummyBattleContext / DummyMonster / UpgradeTestController | 개별 테스트 씬용으로 유지. 실제 진행 화면의 턴과 강화는 새 담당 코드가 호출. 실제 몬스터는 사망 후 부활하는 더미와 구분. |

## 새 파일 최소 구성

| 파일 | 내용 |
|---|---|
| RunData.cs | 현재 직업, 골드, 런 종료 여부. 실제 덱은 기존 CardDatabase.CurrentDeck에 하나만 유지. BeginRun, TrySpendGold, AddGold. 플레이어 HP·몬스터 HP를 이 클래스에 중복 보관하지 않는다. |
| GameUI.cs | 지도·전투·상점·조우·결과 패널 참조. ShowMap, ShowBattle, ShowShop, ShowEncounter, ShowResult. 카드 데이터/전투 규칙은 넣지 않는다. |
| BattleContext.cs | 기존 CardBattleContext를 상속해 플레이어·몬스터 담당 코드에 연결. EndStage는 StageManager로 전달. 실제 플레이어/몬스터 스크립트가 아직 없으면 기존 더미 어댑터로 연결 검증하며 이를 정식 전투 완성으로 취급하지 않는다. |

## 호출 흐름

- 새 게임 → StageManager.BeginRun → 런 초기화 → HandManager.PrepareDeck → 지도 생성 → 지도 표시.
- 노드 클릭 → RoomNode → MapNode.CanSelectRoom → StageManager.EnterRoom.
- 전투 → 적 준비 → HandManager.BeginStage → TurnManager.StartBattle → 마나 충전 → 카드 드로우.
- 턴 종료 버튼 또는 카드 효과 → TurnManager의 공통 종료 흐름 → 손패 버리기/종료 효과 → 몬스터 행동 → 다음 플레이어 턴.
- 전투 승리 → 중복 종료 차단 → 보상 처리 → 방 완료 → 지도 복귀.
- 컷! → EndStage(false) → 보상 생략 → 방 완료 → 지도 복귀.
- 상점 → 실제 골드 지불 → 실제 덱에 복사본 추가. 판매 → 실제 객체 제거 성공 후 골드 지급.
- 검표원/인쇄공 → 실제 소유 카드 선택 → 기존 인장/강화 메서드 성공 → 조우 완료 → 지도 복귀.

## UI 재구성

지도는 아래에서 위로 진행하며 가능한 노드·현재/방문 노드·선택 불가 노드를 색상으로 구분한다. 경로의 선은 클릭을 막지 않는다. 스크롤은 실제 노드 범위로 계산한다.

상점은 플레이어·그림자 상인 이미지, 구매/판매 탭, 실제 카드 그림, 가격, 현재 골드, 지도 복귀 버튼을 표시한다. 구매 실패 원인은 짧은 문구로 알린다.

조우는 검표원/인쇄공 이미지와 소유 카드 목록, 선택한 카드의 전후 수치 또는 인장 효과, 확정/넘어가기 버튼을 표시한다. 그림자는 피그마 07에서 상점 NPC로 분류돼 있어 상점에서 사용한다.

전투는 기존 카드 화면을 활용하고 턴 표시/종료 버튼/승패 및 복귀 흐름을 새 진행 코드와 연결한다. 테스트용 +골드, MapTest, 빈 Button 등은 실제 화면에서 제거한다.

## 구현 전 남은 결정

- 지도 층수·경로 수는 원본의 15층/7열/4경로를 우선 유지할지 확인.
- 검표원·인쇄공의 등장 확률, 한 조우당 이용 횟수와 비용, 거절 허용 여부.
- 상점 가격·재고 수와 판매 시 최소 덱 제한. 원본 4상품/판매율50%는 테스트 설정이다.
- 인쇄공 비용·치명타 강화 여부 및 증가량/상한. 예시 카드 공격력6→8을 전체 카드의 기본 피해 변경으로 해석하지 않는다.
- 정식 플레이어·몬스터 API. HP·공격력의 저장 주체는 해당 담당 코드이며 카드/턴 코드가 별도 복사본을 만들지 않는다.

## 검증 순서

지도 건너뛰기·뒤로가기·연속 클릭 차단 → 방 완료 후 다음 경로 → 같은 상점 재진입 재고 유지 → 거래 실패 시 골드/덱 불변 → 같은 이름 카드의 개별 판매·강화 → 인장/강화 다음 전투 유지 → 강제 종료 카드의 몬스터 턴 1회 → 승리/도주/패배 및 보스 결과 → 해상도별 UI 확인.

현재 검토에서 새 코드를 구현하거나 브랜치를 합치지는 않았다. 지도 작업은 feature/map, 카드 작업은 feature/cards에 존재하며, 실제 연결 구현 전 통합 작업 브랜치에서 합칠 예정이다.
