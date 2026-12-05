# 턴제와 카드 연결 — 2026-12-05

## 적용 범위
현재 프로젝트의 지도 씬 Assets/Scenes/Test.unity에 카드 전투를 연결했다. feature/cards 브랜치에서 Assets/CardSystem 자산과 메타 파일을 가져왔으며, 기존 카드 정렬용 Splines 2.8.4를 PackageManager API로 추가했다. 브랜치 기록을 merge하거나 commit/push한 것은 아니다.

지도/전투 화면은 같은 씬의 MapCanvas 아래 MapView/BattleView로 나눴다. 지도를 다시 생성하지 않고 화면만 전환한다. 전투 방과 보스 방은 실제 카드 전투로, 상점/조우는 기존 임시 완료 화면으로 연결한다.

## 읽을 순서
1. BattleResult enum과 Assets/Scripts/TurnManager.cs
2. Assets/Scripts/BattleContext.cs
3. Assets/Scripts/BattleMonster.cs
4. Assets/CardSystem/New Folder/HandManager.cs의 BeginStage / UseCard / FinishBattle / CanUseCards
5. Assets/CardSystem/Effects/CardEffectResolver.cs의 ConsumeEndTurnRequest
6. Assets/Scripts/StageManager.cs의 EnterRoom / ReturnFromBattle / StartNewRun
7. Assets/Scripts/BattleUI.cs — 표시와 버튼만 담당

## 기존 스크립트 변경
- TurnManager: 로그뿐이던 코드를 실제 진행 코드로 교체. StartBattle → StartPlayerTurn → RequestEndPlayerTurn → EndPlayerTurn → MonsterTurn → 다음 턴. RequestEndBattle/CheckBattleEnd/EndBattle/CancelBattle/ConfirmResult로 결과와 중단 처리.
- HandManager: turnManager 참조 추가. BeginStage/ChangeTurn을 재사용한다. CanUseCards에서 전투 진행 여부도 확인한다. FinishBattle은 드로우 중단, 카드 화면 정리, 더미 합치기와 임시 카드 제거를 담당한다. 턴 종료 효과는 여기서 다시 실행하지 않는다. UseCard에서 사용 카드가 버린 더미로 이동한 뒤 강제 종료 요청을 전달한다. 기존 단독 카드 테스트에서는 turnManager 없이 기존 방식으로 동작한다.
- CardEffectResolver: Use 끝에서 직접 ChangeTurn하던 코드를 제거. ConsumeEndTurnRequest로 요청을 HandManager에 전달한다. 기존 피해/상태/인장/소품 계산은 유지한다.
- StageManager: 전투 방 입장, 전투 결과 후 지도 복귀, 새 모험 초기화 추가. 체력/덱은 전투마다 초기화하지 않는다.
- MapTestController: 전투/보스에서는 임시 방 완료 창을 띄우지 않는다. 상점/조우는 유지한다.
- MapSceneBuilder: 전투 씬 구성 도구에서 재사용할 UI 생성 메서드만 public으로 변경.
- TurnTestController/DummyMonster/DummyBattleContext: 원본 테스트 코드는 보존하지만 실제 전투 씬에 배치하지 않는다.

## 추가 스크립트
- BattleContext: CardBattleContext 상속. 플레이어 체력/방어/마나, 대상 목록과 선택 대상 연결. EndStage는 턴 관리자에 승리/탈출 요청을 전달한다.
- BattleMonster: CardTarget 상속. 체력, 방어, 공격 수치, 주문 여부, 보스 여부. 죽으면 새 전투 준비 전까지 부활하지 않는다. Act는 기존 ResolveEnemyAction 호출.
- BattleUI: 상태 문구와 턴 종료/결과 확인 버튼. 턴 계산을 하지 않는다.
- Editor/TurnSceneSetup: 현재 지도 씬에 전투 UI/CSV/프리팹/스플라인을 연결하는 편집기 도구. 게임 실행 코드가 아니다. Tools > Map > Add Card Battle로 호출하며 이미 연결된 씬에는 중복 생성하지 않는다.
- Testing/Checks/check_turn_integration.py: 새 지도/전투 실제 연결 검사. 실행 중인 모험을 테스트 후 초기화한다.
- Testing/Checks/check_card_regression.py: 임시 더미를 만들어 기존 카드·강화 전체 검사를 실행하고, 종료 후 새 지도 상태로 복원한다.

## 규칙과 테스트값
- 기존 설정 유지: 첫 직업 전사, 턴당 기본 5장, 플레이어 체력 40, 턴당 마나 8.
- 전투용 임시 몬스터 3마리: 체력 100, 피해 6. 세 번째만 주문 공격. Inspector에서 수정 가능. 아트/AI/보스 패턴은 아직 미구현이다. 보스 방에서는 카드의 IsBoss 판단을 위해 임시 적들을 보스로 표시한다.
- 턴 종료 때 유지 카드 111은 기존 규칙대로 남긴다.
- 마나 회복은 TurnManager, 방어 초기화/예약 회복/소품/추가 드로우/턴 종료 효과는 기존 HandManager→Resolver 경로에서 한 번만 실행한다.
- 상태 이상은 적 행동 직전 기존 ResolveEnemyAction에서 처리한다. 퇴출은 사망으로 취급하지 않는다.
- 승리: 방 완료 후 지도. 패배: 방을 완료하지 않고 결과 화면에서 새 모험 시작. 탈출: 카드 효과의 체력 비용을 지불하고 보상 없이 방 완료 후 지도.
- 전투 보상/상점/조우/덱 관리 화면/실제 몬스터 콘텐츠는 아직 연결하지 않았다.
- 플레이어 체력, 보유 카드 객체, 인장/강화, 소품은 다음 전투에 유지. 새 모험에서만 초기화한다. 저장/불러오기는 범위 밖이다.

## 검증
- 새 연결 검사 check_turn_integration.py 전체 통과: 지도 입장/5장 드로우/실제 드래그·드롭/마나, 턴 종료 10회 요청 시 한 번만 몬스터 행동, 유지 카드 예외, 카드312 추가 드로우, 지속 피해로 사망, 승리/패배/탈출, 다음 전투의 카드 객체·강화·인장·체력 보존, 비활성화 중 드로우 중단.
- 기존 run_enhancement_checks.py 전체 통과: 51개 카드 진입점, 사냥개 14개 검사, 인장 7종/소품 7종/강화 5항목, 턴 간 효과와 조합 검사.
- 새 검사 첫 실행의 유지 카드 검사는 CLI 호출 사이 실제 몬스터 턴이 끝나 읽는 시점이 늦었던 테스트 타이밍 문제였다. 검증 구간만 Time.timeScale=0으로 고정한 후 1로 복원해서 검사했다. 실제 유지 카드 동작은 정상.
- 기존 검사 어댑터의 첫 드롭 검사는 임시 더미 부모가 CardDrop 바깥이었던 연결 문제였다. 더미를 실제 BattleView 아래로 두고 전체 재실행하여 통과했다. 게임 코드 수정은 필요하지 않았다.
- 지도 3회/48개 방 진행 검사 재통과. 이 검사는 실제 전투를 열지 않도록 stage.turns 참조를 검사 중에만 비우고 finally에서 복원한다.
- 보스 방의 IsBoss 전달, 드로우 중 종료 요청 차단, 실제 카드 피해로 보스 처치 및 막 완료까지 추가 확인.
- requesting-code-review 스킬의 독립 정적 리뷰: 중요한 결함 없음. 연결 이후 덱 관리 안내 문구를 수정했다.
- 최종 Unity 컴파일 실패 없음, Console 오류 0 / 경고 0. 이전 캡처 시의 Metal 경고는 실행 검증 오류와 구분했다.
- 실행 파일 빌드는 이번 범위에 포함하지 않았다. Git commit/push 하지 않았다.
