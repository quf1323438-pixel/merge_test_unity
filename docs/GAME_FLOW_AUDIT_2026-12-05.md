# 게임 흐름 검수 — 2026-12-05

## 확인하고 수정한 오류

### 1. 최초 Play에 지도 대신 갈색 화면과 골드만 보임
- 재현: Test 씬을 Play만 실행. MapView와 방 데이터는 활성인데 화면은 갈색이었다. Console 오류는0이었다.
- 원인: Editor/TurnSceneSetup.Build에서 기존 UI 자식을 뒤에서부터 새 부모로 옮겨 형제 순서를 뒤집었다. Background가 마지막 형제로 이동하면서 지도·범례·덱 버튼 위에 그려졌다.
- 수정: 생성 도구가 기존 자식 순서를 List에 보관한 뒤 같은 순서로 옮기도록 변경했다. 저장된 Test.unity도 Background → Parchment → LegendBorder → DeckButton → RoomTestOverlay 순서로 수정했다. 지도만 앞으로 옮기는 임시 처리가 아니라 뒤집힌 전체 순서를 복구했다.
- 이전 검사의 누락: StartNewRun을 직접 호출하고 데이터/클릭만 검사해서, 클릭은 가능하지만 그림이 가려진 상태를 놓쳤다.
- 새 검사: check_cold_start.py는 게임 초기화 메서드를 호출하지 않고 Play를 시작한다. 지도의 실제 렌더 픽셀, 초기 화면, 첫 방의 EventSystem 클릭, 첫5장 드로우, 결과 이후 지도 렌더, 재Play를 검사한다.

### 2. 보스 종료 후 이동 불가능한 지도에 남음
- 재현: 보스 승리 → 기존 ‘지도로 돌아가기’ → 모든 방 이동이 막히고 새 모험 시작 버튼이 없었다.
- 원인: 실제 전투 결과 UI와 임시 MapTestController의 ‘제1막 완료’ 코드가 분리돼 있었고, 새 모험은 패배 경로에만 연결돼 있었다.
- 수정: TurnManager.EndBattle에서 마지막 방의 완료를 기록한다. BattleUI는 마지막 전투 결과에 ‘제1막 완료/종료’와 ‘새 모험 시작’을 표시한다. ConfirmResult는 모험 완료 또는 패배 시 새 모험으로 연결한다.
- 보스 탈출도 기존의 ‘보상 없이 스테이지 종료’ 규칙을 유지하며 완료 안내에서 새 모험을 시작한다. 보스 탈출 금지 같은 새 게임 규칙은 추가하지 않았다.
- 새 검사: check_run_completion.py에서 보스 승리/실제 탈출 카드/패배와 결과 버튼의 골드·체력·덱·지도 초기화를 검사한다.

## 변경 파일
- Assets/Editor/TurnSceneSetup.cs: 부모 변경 시 UI 순서 보존.
- Assets/Scenes/Test.unity: 저장된 지도 UI 형제 순서 복구.
- Assets/Scripts/TurnManager.cs: 모험 완료 및 새 모험 연결.
- Assets/Scripts/BattleUI.cs: 최종 결과 화면.
- Assets/CardSystem/Testing/Checks/check_cold_start.py: 최초 Play 렌더 검사.
- Assets/CardSystem/Testing/Checks/check_run_completion.py: 마지막 방 종료 회귀 검사.

## 추가로 구분해야 할 미구현/경미 사항
- 별도 타이틀/시작 메뉴는 아직 없으며 Test 씬의 지도에서 시작한다.
- 몬스터3마리와 보스 표시는 전투용 임시 콘텐츠다. 실제 보스 AI/아트/보상과 저장 게임은 아직 미구현이다.
- 덱 관리 버튼은 예정 안내만 표시한다.
- 강화 설정 N=0인 항목은 버튼이 선택 가능하지만 적용은 거절하고 방문 횟수를 소비하지 않는다. 현재 기본값에서는 발생하지 않는 경미한 표시상 한계로 기존 문서에 기록돼 있다.

## 검증 결과
- check_run_completion.py: 보스 승리/탈출/패배와 새 모험 버튼 통과.
- check_turn_integration.py: 카드 드래그·턴 종료·상태·승패·다음 전투 보존 등 전체 통과.
- check_card_regression.py: 기존51개 카드와 사냥개/인장/강화/턴 간 상호작용 전체 통과.
- check_services.py: 구매/판매/재화/조우1회/실제 강화 적용 등 전체 통과.
- check_cold_start.py: 최초 Play 렌더, 첫 방의 화면좌표 클릭, 최초5장 드로우, 결과 후 지도 렌더, 두 번째 새 Play 모두 통과. StartNewRun을 호출하지 않는다.
- 첫 캡처 검사에서 Update 도중 동기 캡처가 이전 프레임을 읽는 불안정성이 있어, 렌더 완료 후 저장되는 비동기 PNG를 읽는 방식으로 수정했다. 실제 Unity 창에서도 지도가 보이는 것을 별도 확인했다.
- EventSystem1개, InputSystemUIInputModule 활성, 포인터/좌클릭 액션 활성 확인.
- 수정된 시작 화면: docs/qa/startup-fixed.png.
 검수 범위는 현재 씬의 시작·지도·전투·조우·상점·모험 종료이며 모든 게임 규칙/밸런스의 완전성을 보증하는 검사는 아니다. 실행 파일 빌드는 별도 수행하지 않았다.
