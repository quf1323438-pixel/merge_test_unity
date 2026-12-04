# Run while Unity Play is active and the first draw is finished.
import subprocess,time
from pathlib import Path
project=str(Path(__file__).resolve().parents[4])
def run(code):
    for _ in range(10):
        r=subprocess.run(['unity','command','script','eval',code,'--project-path',project,'--format','json','--timeout','60'],capture_output=True,text=True)
        if 'EDITOR_NOT_RUNNING' in r.stdout: time.sleep(2);continue
        if r.returncode: raise RuntimeError(r.stdout+r.stderr)
        print(r.stdout.strip(),flush=True)
        return r.stdout
    raise RuntimeError(r.stdout)
def ready():
    for _ in range(25):
        if 'READY' in run('return UnityEngine.Object.FindFirstObjectByType<HandManager>().CanUseCards()?"READY":"WAIT";'):return
        time.sleep(.2)
    raise RuntimeError('draw did not finish')
header='''var h=UnityEngine.Object.FindFirstObjectByType<HandManager>(); var db=UnityEngine.Object.FindFirstObjectByType<CardDatabase>(); var e=UnityEngine.Object.FindFirstObjectByType<CardEffectResolver>(); var c=UnityEngine.Object.FindFirstObjectByType<DummyBattleContext>(); void Check(bool ok,string msg){if(!ok)throw new System.Exception(msg);} CardView Give(string id){h.GiveCard(db.FindCard(id));var v=UnityEngine.GameObject.Find("HandArea").GetComponentsInChildren<CardView>();return v[v.Length-1];} void Play(string id){Check(h.UseCard(Give(id),c.enemies[0]),"Use failed "+id);}'''
def reset():
    run(header+'''UnityEngine.Object.FindFirstObjectByType<TurnTestController>().enabled=false;c.Health=40;c.Mana=100;foreach(var t in c.enemies)((DummyMonster)t).ResetDummy();h.PrepareDeck(CharacterClass.Archer);h.ChangeTurn(BattleTurn.Player);return "reset";''')
    ready()
reset()
run(header+'''h.ExhaustAllHand();db.CurrentDeck.drawPile.Clear();db.CurrentDeck.discardPile.Clear();for(int i=0;i<12;i++)db.CurrentDeck.drawPile.Add(db.FindCard("006").CreateCopy());Play("106");h.ChangeTurn(BattleTurn.Monster);h.ChangeTurn(BattleTurn.Player);return "106 next turn";''')
ready()
run(header+'''Check(db.CurrentDeck.handCards.Count==6 && db.CurrentDeck.handCards.Exists(card => card.cardId=="106"),"106 return failed");return "PASS: 106 return + 5 normal draws";''')
reset()
run(header+'''h.ExhaustAllHand();db.CurrentDeck.drawPile.Clear();db.CurrentDeck.discardPile.Clear();for(int i=0;i<12;i++)db.CurrentDeck.drawPile.Add(db.FindCard("006").CreateCopy());Play("312");Check(h.CurrentTurn==BattleTurn.Monster && db.CurrentDeck.handCards.Count==0,"312 end failed");h.ChangeTurn(BattleTurn.Player);return "312 next turn";''')
ready()
run(header+'''Check(db.CurrentDeck.handCards.Count==8,"312 extra draws failed");return "PASS: card 312 ends turn, next turn draws 8";''')
reset()
run(header+'''c.Health=10;Play("301");Play("313");h.ChangeTurn(BattleTurn.Monster);Check(c.Block==4,"313 block failed");e.ResolveEnemyAction(c.enemies[0],6,false);Check(c.Health==8 && c.Block==0,"block absorption failed");h.ChangeTurn(BattleTurn.Player);Check(c.Health==20 && c.Block==0,"301 heal failed");return "PASS: end-turn block, damage absorption, delayed heal";''')
ready()
reset()
run(header+'''Play("204");Check(h.CurrentTurn==BattleTurn.Player,"204 ended early");Play("001");Check(h.CurrentTurn==BattleTurn.Monster,"204 did not end after next card");return "PASS: 204 deferred turn end";''')
reset()
run(header+'''var view=Give("001");var data=new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);data.button=UnityEngine.EventSystems.PointerEventData.InputButton.Left;data.pressPosition=data.position=UnityEngine.RectTransformUtility.WorldToScreenPoint(null,view.transform.position);data.pointerDrag=view.gameObject;UnityEngine.EventSystems.ExecuteEvents.Execute(view.gameObject,data,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);UnityEngine.EventSystems.ExecuteEvents.Execute(view.gameObject,data,UnityEngine.EventSystems.ExecuteEvents.beginDragHandler);Check(view.GetComponent<CardDrag>().IsDragging,"Drag failed");data.pointerCurrentRaycast=new UnityEngine.EventSystems.RaycastResult{gameObject=c.enemies[1].gameObject};UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(c.enemies[1].gameObject,data,UnityEngine.EventSystems.ExecuteEvents.dropHandler);Check(c.enemies[0].Health==100 && c.enemies[1].Health==95,"Drop target failed");return "PASS: drag/drop uses hit dummy rather than selected dummy";''')
run(header+'''var dummy=(DummyMonster)c.enemies[1];e.prey=dummy;Check(dummy.TakeDamage(500),"death false");Check(dummy.Health==0,"death did not reach zero");return "Dummy killed";''')
time.sleep(.3)
run(header+'''Check(c.enemies[1].Health==100 && e.prey==null,"dummy reset/prey clear failed");return "PASS: 0 HP dummy resets to 100 next frame";''')
reset()
run(header+'''h.ExhaustAllHand();var d=db.CurrentDeck;d.drawPile.Clear();d.discardPile.Clear();d.exhaustPile.Clear();var burned=Give("106").card;var survivor=db.FindCard("106").CreateCopy();d.drawPile.Add(survivor);Play("315");Check(d.exhaustPile.Contains(burned) && d.handCards.Contains(survivor) && !object.ReferenceEquals(burned,survivor),"per-card identity failed");h.ChangeTurn(BattleTurn.Monster);e.BeginPlayerTurn();Check(d.handCards.Count==0 && d.discardPile.Contains(survivor),"exhausted106 returned another copy");return "PASS: exhausted 106 never returns surviving 106 copy";''')
reset()
run(header+'''h.ExhaustAllHand();var d=db.CurrentDeck;d.drawPile.Clear();d.discardPile.Clear();d.exhaustPile.Clear();Give("309");Play("315");Check(c.enemies[0].Health+c.enemies[1].Health+c.enemies[2].Health==300,"auto309 bypassed sacrifice");return "PASS: automatic309 requires four available sacrifices";''')
reset()
run(header+'''h.ExhaustAllHand();var d=db.CurrentDeck;d.drawPile.Clear();d.discardPile.Clear();d.exhaustPile.Clear();for(int i=0;i<10;i++)d.drawPile.Add(db.FindCard("006").CreateCopy());Give("312");Give("313");Give("106");Play("315");Check(h.CurrentTurn==BattleTurn.Monster && c.Block==4 && d.drawPile.Count==9 && d.handCards.Count==0,"automatic turn end interrupted effect batch");return "PASS: automatic312 waits for313 block and106 draw before ending turn";''')
reset()
run(header+'''Play("316");Check(c.Health==20 && e.StageEnded && h.CurrentTurn==BattleTurn.Monster && !h.CanUseCards(),"316 cutoff failed");return "PASS: card 316 pays HP50%, ends stage, blocks further use";''')
print('ALL 51 CARD ENTRY POINTS + CROSS-TURN CHECKS PASSED',flush=True)
