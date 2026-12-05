# 지도 UI 재구성 — 2026-12-05

## 적용 범위
- Assets/Scenes/Test.unity의 기존 UI를 지도 전용 UI로 교체했다.
- 원본 씬과 변경 전 MapNode/RoomNode/StageManager는 /Users/jonngm/Projects/merge-review-backup/map-rebuild에 보존했다.
- 기존 Figma PNG 두루마리, 전투/상점/조우 아이콘과 한국어 폰트를 사용했다.
- ‘갑작스럽게 시작된 모험’ 문구는 넣지 않았다.
- 1920×1080 기준이며 다른 화면 비율에서는 전체 구도를 유지하도록 CanvasScaler Expand를 적용했다.
- 좌측 15층+보스 지도는 휠/드래그로 스크롤한다. 우측 범례와 덱 관리 버튼은 고정이다.

## 리뷰 순서와 변경 메서드
1. Assets/Scripts/RoomNode.cs: 방 종류·층·열·방문 여부·다음 방 목록을 보관한다. OnPointerClick은 MapNode에 선택 요청, RefreshVisual은 상태 표시를 담당한다.
2. Assets/Scripts/MapNode.cs: GenerateMap은 7열/15층/4경로와 마지막 보스를 생성한다. CreateRoom은 공통 프리팹 생성, DrawLine은 클릭을 가로막지 않는 점선 생성이다. CanSelectRoom은 시작/인접/방문/진행 상태 검사, SelectRoom은 입장 요청, RefreshNodes는 전체 표시 갱신이다. OnClicked는 이전 이름을 유지한 새 지도 생성 진입점이다.
3. Assets/Scripts/StageManager.cs: 빈 클래스를 MonoBehaviour로 바꿨다. EnterRoom은 진행 중인 방을 저장하고 추가 입장을 막는다. CompleteRoom은 방문 기록과 다음 경로를 열고 보스 완료를 기록한다. ResetStage는 새 지도 초기화다. RoomType에 Boss를 맨 뒤에 추가했다.
4. Assets/Scripts/MapTestController.cs (신규): 실제 방 기능 구현 전 테스트 안내 UI다. Update는 입장 감지, Confirm은 방 완료/안내 닫기, ShowDeckNotice는 덱 연결 예정 안내다. 실제 방 화면 연결 시 제거할 수 있다.
5. Assets/Editor/MapSceneBuilder.cs (신규): 씬/프리팹을 생성한 편집기 전용 도구다. 게임 실행 코드는 아니다. Tools > Map > Rebuild Map Scene은 씬을 새로 만들므로 기존 씬 편집 내용을 덮어쓴다.
6. Assets/Editor/MapProgressChecks.cs (신규): Play 상태에서 Tools > Map > Check Progress (Play Mode)로 진행 검사를 다시 실행한다. 테스트는 새 지도를 생성하며 현재 진행을 초기화하므로 입장한 방을 먼저 완료해야 한다.

연결: RoomNode 클릭 → MapNode.SelectRoom/CanSelectRoom → StageManager.EnterRoom → 임시 방 완료 버튼 → StageManager.CompleteRoom → MapNode.RefreshNodes.

## 검증 결과
- Unity 6000.0.62f1에서 C# 컴파일 성공.
- 무작위 지도 3회, 각 16개 방(15층+보스), 총 48개 방 진행 검사 통과.
- 시작 방만 선택, 연결된 다음 층만 선택, 진행 중 중복 입장 차단, 방문 방 재입장 차단, 중복 완료 안전성, 보스 완료 후 이동 차단 검사 통과.
- EventSystem.RaycastAll로 첫 방 아이콘을 감지하고 PointerClick 이벤트를 보내 실제 입장 처리 확인.
- 방 완료 Button.onClick, ScrollRect.OnScroll, 덱 관리 안내 열기/닫기 확인.
- Game View 실제 캡처에서 한글/아이콘/두루마리/범례/현재 위치 확인. 현재 창 화면비에서도 두루마리 전체가 보임.
- 캡처 시 네이티브 Metal memoryless depth 경고 2개 발생. 검사 시 스크립트 오류 0개. 실행 파일 빌드는 이번 검증 범위에 포함하지 않음.

## 남은 범위
- 실제 전투, 실제 상점, 미지와의 조우, 보상은 아직 연결하지 않았다.
- 덱 관리 버튼은 카드 브랜치 연결 예정 안내만 표시한다. ‘카드 제외 최대 5장’은 목표 UI 문구이며 여기서 규칙을 구현한 것은 아니다.
- 지도 상태는 현재 실행 안에서만 유지한다. 저장/불러오기 및 다음 막 전환은 아직 없다.
- Git 커밋/푸시는 하지 않았다.
