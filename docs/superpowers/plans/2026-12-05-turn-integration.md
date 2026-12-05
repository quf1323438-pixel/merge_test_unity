# Turn Integration Implementation Plan
> 실행: executing-plans, 현재 Unity 프로젝트에서 직접 진행. 사용자 요청에 따라 초급 C# 유지.
**Goal:** 지도 → 카드 전투 → 턴 순환 → 승패/탈출 → 지도 복귀.
**Architecture:** TurnManager가 진행을 맡고 HandManager.CurrentTurn은 카드 상태로 재사용. BattleContext가 실제 수치와 결과 요청을 연결. 기존 카드 규칙을 재사용하고 임시 테스트 자동 진행은 배제.
**Tech Stack:** Unity 6000.0.62f1, uGUI, TMP, Input System, Splines 2.8.4.
**Spec:** docs/superpowers/specs/2026-12-05-turn-design.md
## Constraints
- 일반 메서드/if/for/코루틴 사용. 기존 지도/카드 자산 보존, 푸시 안 함.
## Review Focus
- 카드 강제 종료와 일반 버튼 중복; 효과 도중 종료 정리; 드로우 중 종료; 사망과 퇴출 구분; 두 번째 전투에서 덱/체력 보존.
## Tasks
- [x] 1. 카드 자산/필수 패키지 연결, 기존 지도 백업. 편집기 검사로 새 TurnManager.StartBattle이 없어서 실패 확인.
- [x] 2. TurnManager(StartBattle, RequestEndPlayerTurn, EndBattle), BattleContext, BattleMonster, BattleUI 추가. HandManager/Resolver 종료 요청과 정리 연결. StageManager/UI 연결.
- [x] 3. Unity Editor API로 지도 씬에 카드 전투 UI 추가, 기존 카드 프리팹/CSV/스플라인 연결.
- [x] 4. 실제 실행 검사: N장 드로우, 카드 사용/마나, 유지 카드 제외 버리기, 적 순차 행동, 중복 종료, 강제 종료, 사망·승리·탈출, 전투 재입장 시 덱 보존, 비활성화 중단. 리뷰 문서 기록.
## Pre-flight
StageManager→TurnManager.StartBattle, TurnManager→HandManager.BeginStage/ChangeTurn, CardEffectResolver→BattleContext 종료 요청, BattleContext→TurnManager.Update 소비, TurnManager→StageManager 결과 통지. 기존 ChangeTurn 직접 강제 호출은 제거. 같은 프레임 카드 사용 완료 뒤 Update에서 요청 소비.

## Execution ledger
- Baseline RED: StartBattle method missing (live Editor expected failure).
- Integration GREEN: check_turn_integration.py 전체 통과.
- Review: requesting-code-review 독립 검토에서 중요한 결함 없음. 덱 관리 안내 문구는 연결 이후 상태를 반영할 필요가 있음.
- Ruling: 현재 열린 프로젝트에서 작업하고 기존 지도는 외부 백업으로 보존. 작업 중인 파일을 commit하거나 새 worktree로 옮기지 않음(사용자 현재 프로젝트 구현 요청).

- Final GREEN: 기존 카드/강화 전체 검사, 지도 검사, 보스/드로우 잠금 검사 통과. Console 오류/경고 0.
