using System.Collections.Generic;
using UnityEngine;

public class CardEffectResolver : MonoBehaviour
{
    public CardBattleContext context;
    public HandManager hand;
    public CardDatabase database;
    public ArcherCardEffects archerEffects = new ArcherCardEffects();

    public CardSealEffects sealEffects = new CardSealEffects();
    public StagePropEffects stageProps = new StagePropEffects();
    private CardDefinition activeCard;

    [Header("기획에서 수치가 없는 효과의 테스트값")]
    public float swingDamage = 5;
    public float confusionBreak = 20;
    public float statusDamage = 3;
    public float counterDamage = 4;
    public float criticalMultiplier = 1.5f;
    public float breakPerMana = 20;
    public int statusDuration = 3;

    public int NextChainStep { get { return lastStep > 0 && lastStep < 3 ? lastStep + 1 : 1; } }

    public int momentum;
    public int nextSpellDiscount;
    public bool retreatPending;
    public bool guaranteedCounter;
    public float counterChance;
    public CardTarget prey;
    public bool StageEnded { get; private set; }

    private int lastStep;
    private float pendingHeal;
    private int pendingDraw;
    private float endBlock;
    private bool focus;
    private bool poisonNext;
    private bool blockSpell;
    private bool pendingReflect;
    private bool reflect;
    private bool critical;
    private bool dealtDamage;
    private bool replaying;
    private bool burningHand;
    private bool endTurnRequested;
    private List<CardDefinition> history = new List<CardDefinition>();
    private List<CardDefinition> returnNextTurn = new List<CardDefinition>();

    public void ResetStage()
    {
        momentum = lastStep = nextSpellDiscount = 0;
        archerEffects.ResetStage();
        sealEffects.ResetStage();
        stageProps.ResetStage();
        activeCard = null;
        pendingHeal = endBlock = 0;
        pendingDraw = 0;
        counterChance = 0;
        retreatPending = guaranteedCounter = focus = poisonNext = false;
        blockSpell = pendingReflect = reflect = false;
        replaying = burningHand = false;
        endTurnRequested = false;
        prey = null;
        StageEnded = false;
        history.Clear();
        returnNextTurn.Clear();
        for (int i = 0; i < context.Targets.Count; i++) context.Targets[i].ClearCardState();
    }

    public void BeginPlayerTurn()
    {
        history.Clear();
        lastStep = nextSpellDiscount = 0; //연계 & 카드할인비용
        focus = retreatPending = false;
        reflect = false;
        pendingDraw += stageProps.BeginPlayerTurn(context);
        for (int i = 0; i < context.Targets.Count; i++)
            if (context.Targets[i].outsideTurns > 0) context.Targets[i].outsideTurns--;
        context.Block = 0;
        context.Health = Mathf.Min(context.MaxHealth, context.Health + pendingHeal);
        pendingHeal = 0;
        for (int i = 0; i < returnNextTurn.Count; i++)
        {
            CardDefinition card = returnNextTurn[i];
            Deck deck = database.CurrentDeck;
            if (deck.discardPile.Remove(card) || deck.drawPile.Remove(card)) hand.ReturnCard(card);
        }
        returnNextTurn.Clear();
    }

    public int ConsumeExtraDraw()
    {
        int count = pendingDraw;
        pendingDraw = 0;
        return count;
    }

    public void EndPlayerTurn()
    {
        stageProps.EndPlayerTurn();
        context.Block += endBlock;
        endBlock = 0;
        reflect = pendingReflect;
        pendingReflect = false;
    }

    public int GetCost(CardDefinition card)
    {
        if (card.freeUntilPlayed) return 0;
        int cost = card.cost - card.costReduction;
        if (focus && card.chainStep > 0) cost--;
        if (card.cardCategory == "Spell") cost -= nextSpellDiscount;
        return Mathf.Max(0, cost);
    }

    public bool CanUse(CardDefinition card, CardTarget target, out string reason)
    {
        reason = "";
        if (target == null) target = context.SelectedTarget;
        bool linked = lastStep > 0 && sealEffects.GetChainStep(card, lastStep) == lastStep + 1;
        if (StageEnded) reason = "스테이지가 끝났습니다.";
        else if (context.Health <= 0) reason = "플레이어가 쓰러졌습니다.";
        else if (context.Mana < GetCost(card)) reason = "마나가 부족합니다.";
        else if (NeedsTarget(card, linked) && (target == null || !target.IsAvailable())) reason = "사용 가능한 대상을 선택해주세요.";
        else if (card.cardId == "309" && hand.AvailableCardCount() - 1 < 4) reason = "태울 카드 4장이 필요합니다.";
        return reason.Length == 0;
    }

    private bool NeedsTarget(CardDefinition card, bool linked)
    {
        switch (card.cardId)
        {
            case "001": case "002": case "003": case "004": case "005":
            case "101": case "102": case "106": case "109": case "110":
            case "201": case "203": case "204": case "205": case "206":
            case "207": case "208": case "211": case "303": case "304":
            case "306": case "311": case "314": return true;
            case "105": return !linked;
        }
        return false;
    }

    public void Use(CardDefinition card, CardTarget target)
    {
        endTurnRequested = false;
        if (target == null) target = context.SelectedTarget;
        int cost = GetCost(card);
        context.Mana -= cost;
        card.freeUntilPlayed = false;
        if (card.cardCategory == "Spell") nextSpellDiscount = 0;
        bool endAfterThis = retreatPending;
        retreatPending = false;
        int step = sealEffects.GetChainStep(card, lastStep);
        bool linked = lastStep > 0 && step == lastStep + 1;
        Apply(card, target, linked, cost);
        stageProps.CardPlayed(context, step, linked);
        if (card.cardId != "111") history.Add(card);
        lastStep = step;
        if (endAfterThis) RequestEndTurn();
        // 자동 시전 묶음까지 끝내고 방어·반사 예약을 적용한 뒤 턴을 넘긴다.
        // HandManager가 사용한 카드를 버린 뒤 종료 요청을 가져간다.
    }

    // 효과만 재실행한다. 사용 횟수·이력·연계 진행은 Use에서 한 번만 처리한다.
    private void Apply(CardDefinition card, CardTarget target, bool linked, int repeatCost = -1)
    {
        if (StageEnded || (NeedsTarget(card, linked) && (target == null || !target.IsAvailable()))) return;
        if (repeatCost < 0) repeatCost = GetCost(card);
        card.freeUntilPlayed = false;
        ApplyOnce(card, target, linked);
        // 앵콜 자체를 다시 호출하지 않는다. 추가 비용이 부족하면 첫 효과만 실행한다.
        if (card.Seal == CardSeal.Encore && !StageEnded && context.Mana >= repeatCost)
        {
            context.Mana -= repeatCost;
            if (target == null || !target.IsAvailable()) target = RandomTarget();
            if (!NeedsTarget(card, linked) || target != null) ApplyOnce(card, target, linked);
        }
    }

    private void ApplyOnce(CardDefinition card, CardTarget target, bool linked)
    {
        // 데우스 등의 중첩 효과가 끝나면 바깥 카드의 상태로 돌아간다.
        CardDefinition previousCard = activeCard;
        bool previousCritical = critical;
        bool previousDamage = dealtDamage;
        activeCard = card;
        critical = dealtDamage = false;
        sealEffects.BeforeEffect(this, card, target, NeedsTarget(card, linked));
        float chance = card.criticalChanceBonus;
        if (linked && (card.cardId == "203" || (card.cardId == "205" && target == prey))) chance += 15;
        if (chance > 0) critical = Random.value < Mathf.Clamp(chance, 0, 100) / 100f;

        if (card.characterClass == CharacterClass.Warrior) WarriorCardEffects.Apply(this, card, target, linked);
        else if (card.characterClass == CharacterClass.Mage) MageCardEffects.Apply(this, card, target, linked);
        else if (card.characterClass == CharacterClass.Archer) archerEffects.Apply(this, card, target, linked);
        else ApplyCommon(card, target);

        // 궁수의 일반 공격 카드도 추가 공격 대상이다. 카드 직업 대신 선택 직업으로 확인한다.
        if (hand.SelectedJob == CharacterClass.Archer)
            archerEffects.AfterCardPlayed(this, card, target, dealtDamage);
        activeCard = previousCard;
        critical = previousCritical;
        dealtDamage = previousDamage;
    }

    // 카드의 직접 피해만 강화/관통/확산을 적용한다. 사냥개 등은 DamageEnemy를 사용한다.
    public bool Hit(CardTarget target, float damage)
    {
        if (target == null || !target.IsAvailable()) return false;
        dealtDamage = true;
        CardDefinition card = activeCard;
        if (card != null) damage += card.damageBonus;
        if (critical) damage *= criticalMultiplier;
        if (card != null && card.Seal == CardSeal.Collapse) AddBreak(target, sealEffects.collapseBreak);
        bool pierce = card != null && card.Seal == CardSeal.Pierce;
        float healthBefore = target.Health;
        float blockBefore = target.Block;
        bool killed = DamageEnemy(target, damage, pierce, card);
        if (!pierce && damage > 0 && blockBefore >= damage && target.Health == healthBefore)
            stageProps.AttackBlocked(this, card, target);
        if (poisonNext && damage > 0)
        {
            if (!killed) target.poisonTurns = statusDuration;
            poisonNext = false;
        }
        if (card != null && card.Seal == CardSeal.Spread)
            for (int i = 0; i < context.Targets.Count; i++) DamageEnemy(context.Targets[i], damage * 0.5f, false, card);
        return killed;
    }

    // 모든 적 피해의 공통 입구. 살아 있던 적이 죽는 순간에만 처치를 알린다.
    public bool DamageEnemy(CardTarget target, float damage, bool ignoreBlock = false, CardDefinition sourceCard = null, bool allowOutside = false)
    {
        if (target == null || target.Health <= 0) return false;
        if (!allowOutside && !target.IsAvailable()) return false;
        bool killed = target.TakeDamage(damage, ignoreBlock);
        if (killed)
        {
            stageProps.EnemyKilled();
            sealEffects.AfterKill(this, sourceCard);
        }
        return killed;
    }

    public void AddBreak(CardTarget target, float amount)
    {
        if (target == null || !target.IsAvailable()) return;
        float previous = target.breakGauge;
        target.AddBreak(amount);
        if (previous < 100 && target.breakGauge >= 100) stageProps.EnemyBroken(this, target);
    }

    public void GainBlock(float amount)
    {
        if (activeCard != null) amount += activeCard.blockBonus;
        context.Block += amount;
    }

    public void HitAll(float damage)
    {
        for (int i = 0; i < context.Targets.Count; i++) Hit(context.Targets[i], damage);
    }

    public CardTarget RandomTarget()
    {
        List<CardTarget> available = new List<CardTarget>();
        for (int i = 0; i < context.Targets.Count; i++)
            if (context.Targets[i].IsAvailable()) available.Add(context.Targets[i]);
        if (available.Count == 0) return null;
        return available[Random.Range(0, available.Count)];
    }

    public void Draw(int count)
    {
        if (activeCard != null) count += activeCard.drawBonus;
        for (int i = 0; i < count; i++) hand.DrawEffectCard();
    }

    public void AddCard(string id, bool toDrawPile)
    {
        CardDefinition card = database.FindCard(id);
        if (card == null) return;
        if (toDrawPile) { CardDefinition copy = card.CreateCopy(); copy.temporary = true; database.CurrentDeck.drawPile.Add(copy); }
        else hand.GiveCard(card);
    }

    public void QueueReturn(CardDefinition card) { returnNextTurn.Add(card); }
    public int ExhaustHand(string id) { return hand.ExhaustHand(id); }

    public void ReplayLastSpells(int count)
    {
        for (int i = history.Count - 1; i >= 0 && count > 0; i--)
        {
            if (history[i].cardCategory != "Spell") continue;
            hand.GiveCard(history[i]);
            count--;
        }
    }

    public void ReplayTurn()
    {
        // 자동 시전된 데우스가 다시 전체 재시전을 시작하지 않게 한다.
        if (replaying) return;
        replaying = true;
        CardDefinition[] previous = history.ToArray();
        for (int i = 0; i < previous.Length && !StageEnded; i++)
            Apply(previous[i], RandomTarget(), false);
        replaying = false;
    }

    public void RequestEndTurn() { endTurnRequested = true; }

    public bool ConsumeEndTurnRequest()
    {
        bool requested = endTurnRequested;
        endTurnRequested = false;
        return requested;
    }

    private void ApplyCommon(CardDefinition card, CardTarget target)
    {
        switch (card.cardId)
        {
            case "301": pendingHeal += 12 + card.healBonus; break;
            case "302": context.Health = Mathf.Min(context.MaxHealth, context.Health + 6 + card.healBonus); break;
            case "303": target.weaponBrokenTurns = 2; break;
            case "304": Hit(target, swingDamage); break;
            case "305": blockSpell = true; break;
            case "306": target.silenceTurns = 1; break;
            case "307": poisonNext = true; break;
            case "308": pendingReflect = true; break;
            case "309":
                if (hand.AvailableCardCount() < 4) break;
                hand.ExhaustDeckCards(4);
                HitAll(8);
                break;
            case "310": focus = true; break;
            case "311": target.outsideTurns = 1; break;
            case "312": pendingDraw += 3 + card.drawBonus; RequestEndTurn(); break;
            case "313": endBlock += 4 + card.blockBonus; break;
            case "314": AddBreak(target, confusionBreak + card.breakBonus); break;
            case "315":
                // 재연이 손에 복사한 불타는 손까지 중첩해 태우지 않는다.
                if (burningHand) break;
                burningHand = true;
                CardDefinition[] burned = hand.ExhaustAllHand();
                for (int i = 0; i < burned.Length && !StageEnded; i++) Apply(burned[i], RandomTarget(), false);
                burningHand = false;
                break;
            case "316":
                context.Health *= 0.5f;
                StageEnded = true;
                RequestEndTurn();
                context.EndStage(false);
                break;
        }
    }

    // 몬스터 담당자는 실제 행동 직전에 이 메서드로 카드 상태를 적용한다.
    public void ResolveEnemyAction(CardTarget enemy, float damage, bool isSpell, bool isCritical = false)
    {
        if (enemy.Health <= 0) return;
        // 이미 걸린 지속 피해는 퇴출 상태에서도 남은 횟수에 맞춰 적용한다.
        if (enemy.burnTurns > 0) { DamageEnemy(enemy, statusDamage, true, null, true); enemy.burnTurns--; }
        if (enemy.poisonTurns > 0) { DamageEnemy(enemy, statusDamage, true, null, true); enemy.poisonTurns--; }
        bool skip = enemy.Health <= 0;
        if (enemy.outsideTurns > 0) skip = true;
        if (enemy.stunTurns > 0) { enemy.stunTurns--; skip = true; }
        if (enemy.breakGauge >= 100) { enemy.breakGauge = 0; skip = true; }
        if (isSpell && enemy.silenceTurns > 0) skip = true;
        if (enemy.silenceTurns > 0) enemy.silenceTurns--;
        if (enemy.weaponBrokenTurns > 0) { damage = Mathf.Max(0, damage - 3); enemy.weaponBrokenTurns--; }
        else if (isCritical) damage *= criticalMultiplier;
        if (skip) return;
        if (isSpell && blockSpell) { blockSpell = false; return; }
        if (!isSpell && enemy.trap)
        {
            enemy.trap = false;
            if (enemy.explosiveTrap)
            {
                enemy.explosiveTrap = false;
                for (int i = 0; i < context.Targets.Count; i++) DamageEnemy(context.Targets[i], 3);
            }
            return;
        }
        if (!isSpell && reflect) { reflect = false; DamageEnemy(enemy, damage); return; }
        if (stageProps.IsStealthed) return;
        float blocked = Mathf.Min(context.Block, damage);
        context.Block -= blocked;
        float lostHealth = damage - blocked;
        context.Health = Mathf.Max(0, context.Health - lostHealth);
        if (lostHealth > 0 && context.Health > 0)
        {
            bool counter = guaranteedCounter || Random.value < counterChance / 100f;
            guaranteedCounter = false;
            if (counter) DamageEnemy(enemy, counterDamage);
        }
    }
}
