using System.Collections.Generic;

public enum StageProp
{
    WhiteGlove, CrackedBell, ApplauseSign, HalfTicket, WoodenSword, CueSheet, SmokeBomb
}

[System.Serializable]
public class StagePropEffects
{
    public List<StageProp> owned = new List<StageProp>();
    private bool gloveUsed, swordUsed, applauseUsed, smokeUsed;
    private bool pendingStealth, stealth;
    private int turnNumber, usedCards, previousCards, chainProgress;

    public static string GetName(StageProp prop)
    {
        switch (prop)
        {
            case StageProp.WhiteGlove: return "짝손이의 흰 장갑";
            case StageProp.CrackedBell: return "광대의 금간 방울";
            case StageProp.ApplauseSign: return "팻말잡이의 박수 팻말";
            case StageProp.HalfTicket: return "검표원의 반쪽 표";
            case StageProp.WoodenSword: return "대역 배우의 나무칼";
            case StageProp.CueSheet: return "무대 감독의 큐시트";
            case StageProp.SmokeBomb: return "퇴장용 연막탄";
            default: return "없음";
        }
    }

    public bool Has(StageProp prop) { return owned.Contains(prop); }

    public bool TryAcquire(StageProp prop)
    {
        if (!System.Enum.IsDefined(typeof(StageProp), prop) || Has(prop)) return false;
        owned.Add(prop);
        return true;
    }

    public void ResetRun()
    {
        owned.Clear();
        ResetStage();
    }

    public void ResetStage()
    {
        gloveUsed = swordUsed = applauseUsed = smokeUsed = false;
        pendingStealth = stealth = false;
        turnNumber = usedCards = previousCards = chainProgress = 0;
    }

    // 반환값은 첫 턴 추가 드로우 수. 마나 충전은 턴 담당자가 이 호출 전에 한다.
    public int BeginPlayerTurn(CardBattleContext context)
    {
        turnNumber++;
        usedCards = chainProgress = 0;
        gloveUsed = swordUsed = false;
        stealth = false;
        if (Has(StageProp.CueSheet) && previousCards == 3) context.Mana++;
        if (Has(StageProp.HalfTicket) && turnNumber == 1) return 1;
        return 0;
    }

    public void EndPlayerTurn()
    {
        previousCards = usedCards;
        stealth = pendingStealth;
        pendingStealth = false;
    }

    public bool IsStealthed { get { return stealth; } }

    // 직접 사용 한 번만 센다. 앵콜/자동 시전은 카드 사용 횟수를 올리지 않는다.
    public void CardPlayed(CardBattleContext context, int step, bool linked)
    {
        usedCards++;
        if (Has(StageProp.WhiteGlove) && step == 2 && linked && !gloveUsed)
        {
            gloveUsed = true;
            context.Block += 2;
        }
        if (step == 1) chainProgress = 1;
        else if (step == 2 && linked && chainProgress == 1) chainProgress = 2;
        else if (step == 3 && linked && chainProgress == 2)
        {
            if (Has(StageProp.ApplauseSign) && !applauseUsed)
            {
                applauseUsed = true;
                context.Mana++;
            }
            chainProgress = 0;
        }
        else chainProgress = 0;
    }

    public void EnemyBroken(CardEffectResolver effects, CardTarget brokenEnemy)
    {
        if (!Has(StageProp.CrackedBell)) return;
        for (int i = 0; i < effects.context.Targets.Count; i++)
        {
            CardTarget other = effects.context.Targets[i];
            if (other != brokenEnemy) effects.DamageEnemy(other, 2);
        }
    }

    public void AttackBlocked(CardEffectResolver effects, CardDefinition card, CardTarget target)
    {
        if (card == null || card.cardCategory != "Attack" || swordUsed || !Has(StageProp.WoodenSword)) return;
        swordUsed = true;
        effects.AddBreak(target, 2);
    }

    public void EnemyKilled()
    {
        if (!Has(StageProp.SmokeBomb) || smokeUsed) return;
        smokeUsed = true;
        pendingStealth = true;
    }
}
