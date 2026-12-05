"""기존 카드/인장/강화 검사를 새 지도 씬에서도 실행하는 임시 더미 연결 도구."""
from pathlib import Path
import subprocess
import json

folder = Path(__file__).resolve().parent
project = folder.parents[3]

def evaluate(code):
    result = subprocess.run(['unity','command','script','eval',code,'--project-path',str(project),'--format','json','--timeout','60'],capture_output=True,text=True)
    if result.returncode:
        raise RuntimeError(result.stdout+result.stderr)
    return json.loads(result.stdout)

try:
    evaluate('''var s=UnityEngine.Object.FindAnyObjectByType<StageManager>();
var turns=s.turns;turns.CancelBattle();s.mapView.SetActive(false);s.battleView.SetActive(true);turns.ui.enabled=false;
var h=turns.hand;var db=turns.battle.GetComponent<CardDatabase>();var e=turns.battle.GetComponent<CardEffectResolver>();
h.turnManager=null;
var root=new UnityEngine.GameObject("CardRegressionHarness");root.transform.SetParent(s.battleView.transform,false);
var c=root.AddComponent<DummyBattleContext>();c.hand=h;c.database=db;c.effects=e;e.context=c;
var driver=root.AddComponent<TurnTestController>();driver.enabled=false;
for(int i=0;i<3;i++){var go=new UnityEngine.GameObject("RegressionDummy"+i);go.transform.SetParent(root.transform);var enemy=go.AddComponent<DummyMonster>();enemy.battle=c;c.enemies.Add(enemy);}
c.SelectedTarget=c.enemies[0];return true;''')
    subprocess.run(['python3',str(folder/'run_enhancement_checks.py')],check=True)
finally:
    evaluate('''var s=UnityEngine.Object.FindAnyObjectByType<StageManager>();var turns=s.turns;
turns.hand.FinishBattle();turns.hand.turnManager=turns;turns.battle.GetComponent<CardEffectResolver>().context=turns.battle;
var root=UnityEngine.GameObject.Find("CardRegressionHarness");if(root!=null){root.SetActive(false);UnityEngine.Object.Destroy(root);}
turns.ui.enabled=true;s.StartNewRun(CharacterClass.Warrior);return true;''')
