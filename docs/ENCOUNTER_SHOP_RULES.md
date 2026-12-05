# 미지와의 조우 · 상점 · 골드

## 기획과 승인 규칙 (2026-12-05)
Figma `덱빌링 로그라이크 기획`의 3차(20261111): 08 NPC(329:32), 09 조우 화면(331:2), 07 그림자상점(329:27), 거래 예시(347:7)를 브라우저에서 열람했다. Figma MCP는 보기 권한 파일을 읽지 못해 브라우저로 확인했다. 원본 파일은 수정하지 않았다.

- 미지와의 조우는 검표원/인쇄공 중 무작위 1명. 카드 한 장에 한 번 무료 적용하고 방을 끝낸다. 적용하지 않고 나가기도 가능하다.
- 검표원: 보유 카드 한 장에 인장 하나. 이미 인장이 있으면 교체 불가. 인장 7개 중 선택.
- 인쇄공: 매번 한 카드의 한 항목만 강화. 한 카드가 다음 방문에서 다시 강화받는 것은 허용한다.
- 시작 골드120, 상점 기본 가격45. `Shop.prices`에 ID별 가격을 넣으면 기본 가격보다 우선한다.
- 판매가 = 기본/개별 구매 가격 × sellRate(기본0.5), 소수점 버림. 예:45→22.
- 상점 상품 풀은 기존 ShopCards.csv. 현재 일반 카드16종이며 직업 외 카드는 필터링한다. 방문당 최대3개를 중복 없이 추첨하고 각1개씩 판매한다. 탭 전환으로 재입고하지 않는다.
- 구매는 CSV 원본을 복제한 영구 카드 한 장을 실제 덱에 추가한다. 판매는 선택한 실제 객체 한 장만 제거한다. 강화 카드도 판매 가격 계산은 같은 기본 가격이다.
- 골드 부족/품절/잘못된 카드/중복 확정은 골드나 횟수, 카드 데이터를 변경하지 않는다.

## 재화 위치
Assets/RoomServices/RunData.cs가 골드의 유일한 저장소다. MapSystem에 붙어 화면 전환 때 꺼지지 않는다. Gold는 읽기만 가능하고 변경은 TrySpendGold/AddGold로 한다. 새 모험에서 ResetRun, 다음 방/전투에서는 유지한다. 실제 덱은 CardDatabase.CurrentDeck 하나를 계속 사용한다. 골드를 Shop에 중복 저장하지 않는다.
저장 게임과 전투 보상은 아직 없다. 나중에 보상이 확정되면 RunData.AddGold를 호출하면 된다.

## 변경 가능한 강화량
CardUpgradeRules Inspector에서 설정한다. 이미 적용한 카드에는 누적 값을 보관하므로 설정을 바꿔도 과거 강화량은 바뀌지 않는다.
- 피해 N1=2, 회복 N2=2, 방어 N3=2, 브레이크 N4=5, 드로우 N5=1.
- 비용 N6=1 감소, 최소0. base cost를 덮어쓰지 않고 카드 한 장의 costReduction에 저장한다.
- 치명타 N7=5%p 증가, 최대100%. 직접 피해가 있는 카드만 가능. 사냥개/함정/지속 피해/반격에는 이 카드 강화 확률을 적용하지 않는다.
- 기존 특정 연계 카드의 기본 치명타15%와 강화 확률을 더하고 최종100%로 제한한다. 기존 치명타 배율1.5배 유지.
- 임시 무료1회 상태와 영구 비용 감소는 별개다. CreateCopy는 costReduction/criticalChanceBonus를 복사하지만 freeUntilPlayed는 복사하지 않는다.
- 그림의 인쇄 문구는 원본 그대로 두고 중앙의 실제 비용·누적 강화·인장 표시로 전후를 비교한다. 전투 카드에는 기존 강화 배지에 새 항목도 표시한다.

## 스크립트와 리뷰 순서
1. RunData: Gold/ResetRun/TrySpendGold/AddGold.
2. Shop: Enter/GetPrice/GetSellPrice/TryBuy/TrySell. 이전 private Gold와 가짜 owned 목록을 제거했다.
3. EncounterController: Enter/CanApply/TrySeal/TryUpgrade. 실제 소유 카드인지와 방문 횟수를 검사한다.
4. CardUpgradeRules: Cost/Critical 두 enum을 뒤에 추가하고 CanUpgrade/TryUpgrade 확장.
5. CardDefinition: 새 강화 필드2개와 CreateCopy. Deck.RemoveOwnedCard: ID가 아니라 참조로 제거.
6. CardEffectResolver: GetCost에 영구 비용 감소, ApplyOnce에 카드별 치명타 보너스 반영.
7. CardServiceUI: 방 표시/목록/선택/전후 미리보기/확정 버튼. 미리보기는 복사본에만 적용한다.
8. ServiceChoiceButton: 버튼에 종류와 번호를 보관해서 일반 메서드 Choose로 연결한다.
9. StageManager: 상점/조우 입장과 ReturnFromService, 새 모험 재화 초기화 연결.
10. Editor/ServiceSceneSetup: 아트 가져오기와 실제 uGUI/프리팹/버튼 구성 도구. 실제 게임 로직은 아니다.

기존 Unknown.cs는 내용이 없는 팀원 원본으로 보존했으며 새 씬에서 사용하지 않는다. MapTestController는 더 이상 실제 방을 완료시키지 않고 기존 덱 관리 예정 안내에만 사용한다. 덱 관리 화면 구현은 이번 범위가 아니다.

## UI와 이미지
- Figma 무대/플레이어/검표원/인쇄공/그림자 상인 구도를 사용했다. 중앙에 실제 카드 이미지와 구매/판매 또는 적용 전후를 배치했다.
- 조우 원본 그림에는 실제 선택 버튼이 없으므로 같은 극장 색상의 인장/강화 선택, 소유 카드 스크롤, 무료 확정, 지도 복귀 조작을 추가했다.
- 원본 데스크톱 파일이 iCloud dataless였으므로 동일 로컬 .fig의 PNG 바이트를 추출해 Assets/RoomServices/Art에 보관했다. Sources.json에 출처 이미지 키를 기록한다. 새 이미지 생성/리터칭 없음.
- NPC는 투명 3인 원본을 RawImage.uvRect로 표시하며 원본을 잘라 다시 저장하지 않는다.

## 검증 결과
- check_services.py 통과: 골드/재고/구매/판매/부족골드/품절/인장 격리/조우1회/잘못된 선택 미소비/비용 하한/치명타 상한/실제 전투의0비용·치명타/새 모험 초기화.
- 정적 독립 리뷰: 중요한 결함 없음. N을0으로 설정하면 해당 항목 버튼은 선택 가능하나 실제 확정은 거절하고 횟수를 소비하지 않는 경미한 표시상 한계가 있다.
- check_turn_integration.py / check_card_regression.py / check_services.py 연속 실행 전체 통과. 기존51개 카드 진입점, 사냥개, 인장/소품/강화/턴 간 상호작용 회귀 통과.
- EventSystem.RaycastAll → 실제 카드 선택 Button → 실제 구매 Button 클릭 경로, 판매 목록 스크롤 확인. 같은 프레임 교체 전 비활성 타일을 읽었던 초기 검사 코드는 활성 타일 기준으로 고쳐 확인했다.
- 강화가 누적된 카드 설명이 버튼과 겹치는 사례를 실제 캡처로 재현한 뒤 카드/설명 배치를 수정했다. TMP preferredHeight≤표시영역 검사 통과, 상점·검표원·인쇄공 실제 화면 캡처 비교 완료.
- 실행 파일 빌드와 Git commit/push는 하지 않았다.

최종 저장 검사: Test.unity 저장 완료(dirty=false), 누락 스크립트0, 컴파일 오류없음, Console 오류0/경고0. 기본 지도 화면으로 복원. 원본은 /Users/jonngm/Projects/merge-review-backup/pre-services에 보존.
