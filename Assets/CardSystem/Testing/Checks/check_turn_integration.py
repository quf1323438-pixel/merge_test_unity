"""Unity에서 Test 씬을 Play한 상태로 실행. 현재 모험은 검사 후 초기화된다."""
from pathlib import Path
import json
import subprocess
import time

project = Path(__file__).resolve().parents[4]
prefix = '''var s=UnityEngine.Object.FindAnyObjectByType<StageManager>();
var t=s.turns;var h=t.hand;var b=t.battle;var e=b.GetComponent<CardEffectResolver>();
var db=b.GetComponent<CardDatabase>();
void Check(bool ok,string why){if(!ok)throw new System.Exception(why);}
CardView Give(string id){h.GiveCard(db.FindCard(id));var cards=UnityEngine.GameObject.Find("HandArea").GetComponentsInChildren<CardView>();return cards[cards.Length-1];}
'''

def run(code):
    result = subprocess.run(['unity','command','script','eval',prefix+code,
        '--project-path',str(project),'--format','json','--timeout','60'],capture_output=True,text=True)
    if result.returncode:
        raise RuntimeError(result.stdout+result.stderr)
    return json.loads(result.stdout)

def wait(expression):
    for _ in range(30):
        if run('return '+expression+';') is True:
            return
        time.sleep(.1)
    raise AssertionError('Timeout: '+expression)

def start(job='Warrior'):
    run('UnityEngine.Time.timeScale=1;s.StartNewRun(CharacterClass.'+job+');t.enemyActionDelay=0.03f;s.map.SelectRoom(s.map.rooms[0]);return true;')
    wait('h.CanUseCards()')

def passed(name):
    print('PASS: '+name,flush=True)

start()
run('''Check(t.IsBattleRunning && t.TurnNumber==1 && h.CurrentTurn==BattleTurn.Player,"first player turn");
Check(db.CurrentDeck.handCards.Count==5 && b.Mana==8,"five cards and mana");
Check(b.GetComponentsInChildren<CardView>().Length==5,"card UI count");
Check(UnityEngine.Object.FindAnyObjectByType<TurnTestController>()==null,"old test controller active");return true;''')
passed('map entry, five card draw, mana, no duplicate turn controller')

# 실제 드래그/드롭 이벤트로 선택된 첫 적 대신 두 번째 적을 공격한다.
run('''var view=Give("001");var target=(BattleMonster)b.enemies[1];
var data=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
data.button=UnityEngine.EventSystems.PointerEventData.InputButton.Left;
data.pressPosition=data.position=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,view.transform.position);
data.pointerDrag=view.gameObject;
UnityEngine.EventSystems.ExecuteEvents.Execute(view.gameObject,data,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
UnityEngine.EventSystems.ExecuteEvents.Execute(view.gameObject,data,UnityEngine.EventSystems.ExecuteEvents.beginDragHandler);
Check(view.GetComponent<CardDrag>().IsDragging,"drag start");
data.position=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,target.transform.position);
var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
Check(hits.Count>0 && hits[0].gameObject.GetComponentInParent<BattleMonster>()==target,"enemy raycast");
data.pointerCurrentRaycast=hits[0];
UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,UnityEngine.EventSystems.ExecuteEvents.dropHandler);
Check(target.Health==95 && b.enemies[0].Health==100,"hit drop target");
Check(b.Mana==7,"card mana cost");return true;''')
passed('actual card drag/drop, damage and mana')

# 유지 카드만 남고 나머지는 버려지는지 몬스터 행동을 잠시 늦춰 검사한다.
run('''h.ExhaustAllHand();Give("111");Give("001");t.enemyActionDelay=0.3f;
UnityEngine.Time.timeScale=0;for(int i=0;i<10;i++)t.ui.endTurnButton.onClick.Invoke();return true;''')
wait('h.CurrentTurn==BattleTurn.Monster')
run('Check(db.CurrentDeck.handCards.Count==1 && db.CurrentDeck.handCards[0].cardId=="111","retain exception");UnityEngine.Time.timeScale=1;return true;')
wait('t.TurnNumber==2 && h.CanUseCards()')
run('Check(b.Health==22 && b.Mana==8 && db.CurrentDeck.handCards.Count==6,"one enemy round and redraw");return true;')
passed('ten end clicks cause one enemy round, retention and next draw')

start()
run('''h.ExhaustAllHand();db.CurrentDeck.drawPile.Clear();db.CurrentDeck.discardPile.Clear();
for(int i=0;i<20;i++)db.CurrentDeck.drawPile.Add(db.FindCard("006").CreateCopy());
var view=Give("312");Check(h.UseCard(view),"forced turn card");
Check(db.CurrentDeck.discardPile.Contains(view.card),"card discarded before transition");return true;''')
wait('t.TurnNumber==2 && h.CanUseCards()')
run('Check(db.CurrentDeck.handCards.Count==8 && b.Health==22,"extra draws and one enemy round");return true;')
passed('card 312 requests end after cleanup; next turn draws eight')

start()
run('''var enemy=(BattleMonster)b.enemies[0];enemy.health=0;
var dead=enemy.TakeDamage(5);Check(!dead && enemy.Health==0,"already dead");return true;''')
time.sleep(.1)
run('Check(b.enemies[0].Health==0,"dead enemy resurrected");b.enemies[1].outsideTurns=2;b.enemies[2].outsideTurns=2;return true;')
run('Check(t.IsBattleRunning,"outside enemy counted as dead");return true;')
passed('dead enemies stay dead; outside is not death')

start()
run('''foreach(BattleMonster enemy in b.enemies){enemy.health=3;enemy.burnTurns=1;}
t.ui.EndTurn();return true;''')
wait('!t.IsBattleRunning')
run('Check(t.Result==BattleResult.Victory && b.Health==40,"status death/action order");return true;')
passed('status damage kills before action and ends battle without next player turn')

start()
run('''b.Health=31;var owned=db.CurrentDeck.GetOwnedCards();owned[0].damageBonus=7;owned[0].TryAttachSeal(CardSeal.Pierce);
foreach(BattleMonster enemy in b.enemies)enemy.health=0;
t.RequestEndBattle(BattleResult.Victory);return true;''')
wait('!t.IsBattleRunning')
run('''Check(b.GetComponentsInChildren<CardView>().Length==0,"hand objects left after battle");
t.ui.ConfirmResult();Check(s.mapView.activeSelf && !s.battleView.activeSelf && s.map.currentRoom.visited,"map return");
var deck=db.CurrentDeck;int ownedCount=deck.GetOwnedCards().Count;var card=deck.GetOwnedCards().Find(x=>x.damageBonus==7);Check(card!=null,"upgrade lost");
var next=s.map.currentRoom.nextRooms[0];next.type=RoomType.Battle;s.map.SelectRoom(next);
Check(object.ReferenceEquals(deck,db.CurrentDeck) && db.CurrentDeck.GetOwnedCards().Contains(card),"deck/card identity changed");
Check(card.Seal==CardSeal.Pierce && b.Health==31,"seal or health lost");
Check(db.CurrentDeck.GetOwnedCards().Count==ownedCount,"owned count changed");
return true;''')
wait('h.CanUseCards()')
passed('victory return; next battle preserves deck/card identity, upgrade, seal and health')

start()
run('''b.Health=1;t.ui.EndTurn();return true;''')
wait('!t.IsBattleRunning')
run('Check(t.Result==BattleResult.Defeat && !s.CurrentRoom.visited,"defeat completed room");return true;')
time.sleep(.15)
run('Check(t.TurnNumber==1 && b.Health==0,"defeat continued turns");t.ui.ConfirmResult();Check(b.Health==40 && s.CurrentRoom==null && s.map.currentRoom==null,"restart failed");return true;')
passed('defeat stops pending actions and restart resets run')

start()
run('''var view=Give("316");Check(h.UseCard(view),"escape use");
Check(db.CurrentDeck.discardPile.Contains(view.card),"escape cleanup before result");return true;''')
wait('!t.IsBattleRunning')
run('''Check(t.Result==BattleResult.Escape && b.Health==20,"escape result/cost");
t.ui.ConfirmResult();Check(s.mapView.activeSelf && s.map.currentRoom.visited,"escape map return");return true;''')
passed('escape card spends health and returns without enemy actions')

start()
run('''t.ui.EndTurn();t.RequestEndBattle(BattleResult.Escape);return true;''')
wait('!t.IsBattleRunning')
time.sleep(.15)
run('Check(b.Health==40 && t.TurnNumber==1,"pending enemy action after battle end");return true;')
passed('battle end cancels requested enemy turn')

# 카드가 뽑히는 중 비활성화해도 남은 코루틴이 진행되지 않아야 한다.
run('''s.StartNewRun(CharacterClass.Archer);s.map.SelectRoom(s.map.rooms[0]);
Check(h.IsDrawing,"draw not started");s.battleView.SetActive(false);
Check(!t.IsBattleRunning && !h.IsDrawing,"disable did not cancel");return true;''')
time.sleep(.2)
run('''Check(!t.IsBattleRunning && db.CurrentDeck.handCards.Count==0,"draw continued after disable");
s.StartNewRun(CharacterClass.Warrior);return true;''')
passed('disable during draw cancels work; clean map restored')
print('ALL TURN INTEGRATION CHECKS PASSED',flush=True)
