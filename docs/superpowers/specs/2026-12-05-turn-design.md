# 승인된 턴제 구조
StageManager는 방 입장과 결과, TurnManager는 전투/턴 진행, HandManager는 기존 카드 처리를 담당한다. 기존 CardBattleContext를 상속하는 BattleContext, CardTarget을 상속하는 BattleMonster, 표시만 맡는 BattleUI를 추가한다. 기본 구문/일반 메서드/if/for/List/코루틴으로 작성한다.
카드 브랜치 자산을 재사용한다. 전투 시작마다 덱을 새로 만들지 않는다. 턴 시작·종료 효과는 HandManager.ChangeTurn에서 한 번만 실행한다. 카드 사용/버리기가 끝난 뒤 강제 종료 요청을 처리한다. 승리/패배/탈출을 구분한다. 몬스터는 죽으면 부활하지 않는다. 상점과 조우는 기존 임시 UI를 유지한다. 테스트 버튼은 실제 게임 로직과 분리한다. Git 푸시/팀원 원본 변경은 범위 밖이다.
