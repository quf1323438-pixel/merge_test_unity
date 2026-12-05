"""Play 중 보스 승리/탈출/패배 뒤 새 모험 버튼을 검사한다."""
from pathlib import Path
import json,subprocess,time
project=Path(__file__).resolve().parents[4]
prefix='''var s=UnityEngine.Object.FindAnyObjectByType<StageManager>();var t=s.turns;var h=t.hand;var b=t.battle;
void Check(bool ok,string why){if(!ok)throw new System.Exception(why);}
'''
def evaluate(code):
 r=subprocess.run(['unity','command','script','eval',prefix+code,'--project-path',str(project),'--format','json','--timeout','60'],capture_output=True,text=True)
 if r.returncode:raise RuntimeError(r.stdout+r.stderr)
 return json.loads(r.stdout)
def wait(expr):
 for _ in range(30):
  if evaluate('return '+expr+';'):return
  time.sleep(.1)
 raise AssertionError(expr)
def start():
 evaluate('''s.StartNewRun(CharacterClass.Warrior);foreach(var room in s.map.rooms)if(room.floor==14){s.map.currentRoom=room;room.visited=true;break;}
var boss=s.map.rooms.Find(room=>room.type==RoomType.Boss);s.map.SelectRoom(boss);return true;''')
 wait('h.CanUseCards()')
def reset_button():
 evaluate('''Check(t.ui.resultButtonLabel.text=="새 모험 시작","new run action missing");
t.ui.resultPanel.GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke();
Check(!s.RunCompleted&&s.CurrentRoom==null&&s.mapView.activeSelf&&!s.battleView.activeSelf,"new run screen state");
Check(b.Health==40&&s.run.Gold==120&&s.map.CanSelectRoom(s.map.rooms[0]),"new run data");return true;''')

start()
evaluate('foreach(BattleMonster enemy in b.enemies)enemy.health=0;return true;')
wait('!t.IsBattleRunning')
evaluate('Check(s.RunCompleted&&s.CurrentRoom==null&&t.ui.resultTitle.text=="제1막 완료","boss victory end flow");return true;')
reset_button()
print('PASS: boss victory shows act completion and starts a fresh run',flush=True)
start()
evaluate('''var db=b.GetComponent<CardDatabase>();h.GiveCard(db.FindCard("316"));var views=UnityEngine.GameObject.Find("HandArea").GetComponentsInChildren<CardView>();
Check(h.UseCard(views[views.Length-1]),"boss escape card");return true;''')
wait('!t.IsBattleRunning')
evaluate('Check(s.RunCompleted&&t.Result==BattleResult.Escape&&b.Health==20&&t.ui.resultTitle.text=="제1막 종료","boss escape end flow");return true;')
reset_button()
print('PASS: boss escape preserves existing no-reward rule and offers a new run',flush=True)
start()
evaluate('b.Health=0;return true;')
wait('!t.IsBattleRunning')
evaluate('Check(!s.RunCompleted&&t.Result==BattleResult.Defeat,"boss defeat marked clear");return true;')
reset_button()
print('PASS: boss defeat remains failure and restarts correctly',flush=True)
print('ALL RUN COMPLETION CHECKS PASSED',flush=True)
