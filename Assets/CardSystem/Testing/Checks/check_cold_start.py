"""최초 Play를 검사한다. StartNewRun 등의 초기화 메서드를 테스트에서 호출하지 않는다."""
from pathlib import Path
import subprocess,json,time
project=Path(__file__).resolve().parents[4]
def command(*args):
 for attempt in range(8):
  r=subprocess.run(['unity','command',*args,'--project-path',str(project),'--format','json','--timeout','60'],capture_output=True,text=True)
  if not r.returncode:return r.stdout.strip()
  if 'EDITOR_NOT_RUNNING' in r.stdout or 'closed the connection' in r.stdout:
   time.sleep(1)
   continue
  raise RuntimeError(r.stdout+r.stderr)
 raise RuntimeError(r.stdout+r.stderr)
def evaluate(code):return json.loads(command('script','eval',code))
def wait(expr):
 for _ in range(30):
  if evaluate('return '+expr+';'):return
  time.sleep(.1)
 raise AssertionError(expr)
header='''var s=UnityEngine.Object.FindAnyObjectByType<StageManager>();
void Check(bool ok,string why){if(!ok)throw new System.Exception(why);}
'''
def map_visible():
 Path('/tmp/cold-start-render.png').unlink(missing_ok=True)
 evaluate(header+'''Check(s.CurrentRoom==null && s.mapView.activeInHierarchy,"initial map state");
Check(!s.battleView.activeSelf&&!s.services.view.activeSelf,"unexpected open panel");
Check(s.mapView.transform.Find("Background").GetSiblingIndex()==0,"background above map");
Check(s.run.Gold==120 && s.map.rooms.Count>0,"startup data");
var paper=(UnityEngine.RectTransform)s.mapView.transform.Find("Parchment");
var point=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,paper.TransformPoint(new UnityEngine.Vector3(-530,200,0)));
UnityEngine.ScreenCapture.CaptureScreenshot("/tmp/cold-start-render.png");return true;''')

 # CaptureScreenshot은 프레임 렌더가 끝난 뒤 PNG를 저장한다.
 # Update 도중 CaptureScreenshotAsTexture를 읽으면 이전 프레임을 받을 수 있다.
 for _ in range(30):
  if Path('/tmp/cold-start-render.png').exists():break
  time.sleep(.1)
 evaluate(header+'''var paper=(UnityEngine.RectTransform)s.mapView.transform.Find("Parchment");
var point=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,paper.TransformPoint(new UnityEngine.Vector3(-530,200,0)));
var shot=new UnityEngine.Texture2D(2,2);
Check(UnityEngine.ImageConversion.LoadImage(shot,System.IO.File.ReadAllBytes("/tmp/cold-start-render.png")),"capture PNG not ready");
var color=shot.GetPixel((int)point.x,(int)point.y);UnityEngine.Object.Destroy(shot);
Check(color.r>0.7f && color.g>0.6f,"parchment hidden by another graphic: "+color);return true;''')

command('editor.playmode','stop')
command('editor.playmode','start')
wait('UnityEngine.Object.FindAnyObjectByType<MapNode>()!=null && UnityEngine.Object.FindAnyObjectByType<MapNode>().rooms.Count>0')
map_visible()
print('PASS: cold Play shows rendered parchment, map and starting gold without manual initialization',flush=True)
evaluate(header+'''var first=s.map.rooms[0];var data=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
data.button=UnityEngine.EventSystems.PointerEventData.InputButton.Left;
data.position=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,first.icon.rectTransform.position);
var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
UnityEngine.EventSystems.EventSystem.current.RaycastAll(data,hits);
Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<RoomNode>()==first,"first node raycast");
UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
Check(s.turns.IsBattleRunning&&s.battleView.activeSelf&&!s.mapView.activeSelf,"first click did not start battle");return true;''')
wait('UnityEngine.Object.FindAnyObjectByType<StageManager>().turns.hand.CanUseCards()')
evaluate(header+'''var db=s.turns.battle.GetComponent<CardDatabase>();Check(db.CurrentDeck.handCards.Count==5,"initial draw");
foreach(BattleMonster enemy in s.turns.battle.enemies)enemy.health=0;return true;''')
wait('!UnityEngine.Object.FindAnyObjectByType<StageManager>().turns.IsBattleRunning')
evaluate(header+'''s.turns.ui.ConfirmResult();Check(s.map.currentRoom.visited&&s.mapView.activeSelf,"first battle map return");return true;''')
map_visible()
print('PASS: first visible node click, five cards, result and rendered map return',flush=True)
command('editor.playmode','stop')
command('editor.playmode','start')
wait('UnityEngine.Object.FindAnyObjectByType<MapNode>()!=null && UnityEngine.Object.FindAnyObjectByType<MapNode>().rooms.Count>0')
map_visible()
print('PASS: second cold Play restores visible fresh map',flush=True)
print('ALL COLD START CHECKS PASSED',flush=True)
