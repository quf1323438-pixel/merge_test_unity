"""Test 씬 Play 중 실행. 검사 뒤 새 모험의 지도 상태로 복원한다."""
from pathlib import Path
import subprocess, json, time
project=Path(__file__).resolve().parents[4]
prefix='''var s=UnityEngine.Object.FindAnyObjectByType<StageManager>();var ui=s.services;
var shop=ui.shop;var enc=ui.encounter;var db=shop.database;var h=shop.hand;var run=s.run;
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
def start(kind,npc=None):
 code='s.StartNewRun(CharacterClass.Warrior);var room=s.map.rooms[0];room.type=RoomType.'+kind+';'
 if npc is not None:
  code+='for(int seed=0;seed<100;seed++){UnityEngine.Random.InitState(seed);if(UnityEngine.Random.Range(0,2)=='+str(npc)+'){UnityEngine.Random.InitState(seed);break;}}'
 evaluate(code+'s.map.SelectRoom(room);return true;')
def passed(text):print('PASS: '+text,flush=True)

start('Shop')
evaluate('''Check(run.Gold==120 && shop.offers.Count==3,"starting currency/stock");
Check(shop.offers[0]!=shop.offers[1]&&shop.offers[1]!=shop.offers[2]&&shop.offers[0]!=shop.offers[2],"duplicate stock");
int owned=db.CurrentDeck.GetOwnedCards().Count;ui.SelectCard(0);ui.actionButton.onClick.Invoke();
Check(run.Gold==75 && shop.sold[0] && db.CurrentDeck.GetOwnedCards().Count==owned+1,"buy not connected");
var bought=db.CurrentDeck.GetOwnedCards().Find(c=>c.cardId==shop.offers[0].cardId);
Check(bought!=null&&!bought.temporary&&!object.ReferenceEquals(bought,shop.offers[0]),"bought original/template");
string reason;Check(!shop.TryBuy(0,out reason)&&run.Gold==75,"duplicate purchase");
var item=shop.offers[0];ui.ShowSell();ui.ShowBuy();Check(object.ReferenceEquals(item,shop.offers[0])&&shop.sold[0],"tab restock");
Check(shop.TryBuy(1,out reason)&&run.Gold==30,"second buy");
owned=db.CurrentDeck.GetOwnedCards().Count;Check(!shop.TryBuy(2,out reason)&&run.Gold==30&&!shop.sold[2]&&db.CurrentDeck.GetOwnedCards().Count==owned,"insufficient transaction changed state");
Check(!shop.TryBuy(-1,out reason)&&!shop.TryBuy(100,out reason),"invalid index");return true;''')
passed('shared gold, actual purchase, unique stock, sold out, tab persistence, insufficient funds')

evaluate('''var template=db.FindCard("001");h.AcquireCard(template);h.AcquireCard(template);
var owned=db.CurrentDeck.GetOwnedCards();var one=owned[owned.Count-1];var other=owned[owned.Count-2];one.damageBonus=9;
int gold=run.Gold;string reason;Check(shop.TrySell(one,out reason),"sell failed");
Check(run.Gold==gold+22 && !db.CurrentDeck.GetOwnedCards().Contains(one)&&db.CurrentDeck.GetOwnedCards().Contains(other),"sold wrong physical card");
Check(!shop.TrySell(one,out reason)&&!shop.TrySell(template,out reason),"sold absent/template");
var stock=shop.offers[2];int count=db.CurrentDeck.GetOwnedCards().Count;
ui.ShowBuy();ui.SelectCard(2);ui.Apply();Check(run.Gold==gold+22-45 && shop.sold[2]&&db.CurrentDeck.GetOwnedCards().Count==count+1,"sell proceeds not usable");
ui.Leave();Check(s.mapView.activeSelf && !ui.view.activeSelf && s.map.currentRoom.visited,"shop return");
gold=run.Gold;Check(!shop.TryBuy(1,out reason)&&run.Gold==gold,"buy outside room");
Check(!run.TrySpendGold(-1)&&run.Gold==gold,"negative spending");run.AddGold(-20);Check(run.Gold==gold,"negative reward");return true;''')
passed('sale removes exactly one instance, proceeds shared, room return and invalid spending')

start('Encounter',0)
evaluate('''Check(enc.Npc==EncounterType.TicketInspector,"inspector random seed");
var card=db.CurrentDeck.GetOwnedCards()[0];h.AcquireCard(card);var sibling=db.CurrentDeck.GetOwnedCards()[db.CurrentDeck.GetOwnedCards().Count-1];
ui.SelectCard(0);ui.SelectSeal((int)CardSeal.Pierce);
Check(card.Seal==CardSeal.None && !enc.Completed,"preview mutated card");
ui.actionButton.onClick.Invoke();Check(card.Seal==CardSeal.Pierce&&enc.Completed&&run.Gold==120,"seal apply");
Check(sibling.Seal==CardSeal.None && db.FindCard(card.cardId).Seal==CardSeal.None,"seal leaked to other card/template");
string reason;Check(!enc.TrySeal(sibling,CardSeal.Encore,out reason),"second seal in same visit");
ui.Leave();Check(s.map.currentRoom.visited && s.mapView.activeSelf,"encounter return");return true;''')
passed('inspector preview is read-only, one seal/one visit, identical-ID isolation')

start('Encounter',0)
evaluate('''var card=db.CurrentDeck.GetOwnedCards()[0];card.TryAttachSeal(CardSeal.Encore);
string reason;Check(!enc.TrySeal(card,CardSeal.Pierce,out reason)&&!enc.Completed,"failed seal consumed visit");
Check(!enc.TrySeal(db.FindCard(card.cardId),CardSeal.Pierce,out reason)&&!enc.Completed,"template seal allowed");
var other=db.CurrentDeck.GetOwnedCards()[1];Check(enc.TrySeal(other,CardSeal.Pierce,out reason),"retry after invalid seal");return true;''')
passed('existing seal and non-owned cards rejected without consuming visit')

start('Encounter',1)
evaluate('''Check(enc.Npc==EncounterType.Printer,"printer random seed");
var card=db.CurrentDeck.GetOwnedCards()[0];ui.SelectCard(0);ui.SelectUpgrade((int)CardUpgradeStat.Cost);
Check(card.costReduction==0,"preview reduced cost");ui.Apply();
Check(card.costReduction==1&&card.upgradeCount==1&&enc.Completed&&run.Gold==120,"cost upgrade apply");
string reason;Check(!enc.TryUpgrade(card,CardUpgradeStat.Damage,out reason)&&card.damageBonus==0,"double upgrade");
Check(!enc.upgrades.TryUpgrade(card,CardUpgradeStat.Cost),"cost below zero");
var copy=card.CreateCopy();Check(copy.costReduction==1,"copy lost cost upgrade");return true;''')
passed('printer applies one chosen stat, cost floor zero and copy preservation')

start('Encounter',1)
evaluate('''var card=db.CurrentDeck.GetOwnedCards()[0];string reason;
Check(!enc.TryUpgrade(card,CardUpgradeStat.Heal,out reason)&&!enc.Completed,"invalid upgrade consumed visit");
ui.SelectCard(0);ui.SelectUpgrade((int)CardUpgradeStat.Critical);ui.Apply();
Check(card.criticalChanceBonus==5&&card.damageBonus==0&&enc.Completed,"critical 5pp upgrade");
var copy=card.CreateCopy();Check(copy.criticalChanceBonus==5,"copy lost critical");
var rules=enc.upgrades;var temp=db.FindCard("001").CreateCopy();rules.criticalIncrease=80;
Check(rules.TryUpgrade(temp,CardUpgradeStat.Critical)&&rules.TryUpgrade(temp,CardUpgradeStat.Critical)&&temp.criticalChanceBonus==100,"critical cap");
Check(!rules.TryUpgrade(temp,CardUpgradeStat.Critical),"critical exceeds cap");rules.criticalIncrease=5;
ui.Leave();var next=s.map.currentRoom.nextRooms[0];next.type=RoomType.Battle;s.map.SelectRoom(next);
Check(db.CurrentDeck.GetOwnedCards().Contains(card)&&card.criticalChanceBonus==5&&run.Gold==120,"upgrade not preserved into battle");return true;''')
wait('h.CanUseCards()')
evaluate('''var e=s.turns.battle.GetComponent<CardEffectResolver>();
var definition=db.FindCard("001").CreateCopy();definition.criticalChanceBonus=100;definition.costReduction=1;h.GiveCard(definition);
var cards=UnityEngine.GameObject.Find("HandArea").GetComponentsInChildren<CardView>();var card=cards[cards.Length-1];
var b=s.turns.battle;int mana=b.Mana;Check(h.UseCard(card,b.enemies[0]),"upgraded card use");
Check(b.Mana==mana && b.enemies[0].Health==92.5f,"free cost or guaranteed critical damage not applied");return true;''')
passed('critical cap and 5pp, next-battle persistence, real zero-cost guaranteed critical damage')

evaluate('''s.turns.CancelBattle();s.StartNewRun(CharacterClass.Mage);
Check(run.Gold==120 && h.SelectedJob==CharacterClass.Mage,"run reset");
foreach(var card in db.CurrentDeck.GetOwnedCards())Check(card.Seal==CardSeal.None&&card.upgradeCount==0,"old card state in new run");
run.AddGold(int.MaxValue);Check(run.Gold==int.MaxValue,"currency overflow");
s.StartNewRun(CharacterClass.Warrior);return true;''')
passed('new run resets currency and deck, integer overflow guarded')
print('ALL SHOP/ENCOUNTER/UPGRADE CHECKS PASSED',flush=True)
