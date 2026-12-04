using UnityEngine;

[System.Serializable]
public class ArcherCardEffects
{
    [Header("사냥개 테스트 수치")]
    public float houndDamage = 2;
    public int maxHounds = 2;
    public int companionCount;
    public float nextHoundBonus;

    public void ResetStage()
    {
        companionCount = 0;
        nextHoundBonus = 0;
    }

    // 궁수 직업 카드뿐 아니라 일반 공격 카드 사용 후에도 호출한다.
    public void AfterCardPlayed(CardEffectResolver e, CardDefinition card, CardTarget target, bool dealtDamage)
    {
        if (!dealtDamage || card.cardCategory != "Attack") return;
        if (target == null || !target.IsAvailable()) target = e.RandomTarget();
        HoundAttack(e, target);
    }

    private void HoundAttack(CardEffectResolver e, CardTarget target)
    {
        if (target == null || !target.IsAvailable()) return;
        for (int i = 0; i < companionCount; i++)
        {
            if (!target.IsAvailable()) break;
            e.DamageEnemy(target, houndDamage + nextHoundBonus);
            nextHoundBonus = 0;
        }
    }

    public void Apply(CardEffectResolver e, CardDefinition card, CardTarget target, bool linked)
    {
        switch (card.cardId)
        {
            case "201":
                bool isPrey = target != null && target == e.prey;
                e.Hit(target, 4);
                if (isPrey)
                    e.Draw(1);
                break;
            case "202":
                e.HitAll(2);
                break;
            case "203":
                e.Hit(target, linked ? 5 : 4);
                break;
            case "204":
                e.Hit(target, linked ? 6 : 5);
                e.retreatPending = true;
                break;
            case "205":
                e.Hit(target, linked ? 9 : 6);
                break;
            case "206":
                e.prey = target;
                break;
            case "207":
                if (target != null)
                    target.trap = true;
                break;
            case "208":
                if (target != null)
                {
                    target.trap = true;
                    target.explosiveTrap = true;
                }
                break;
            case "209":
            case "212":
                companionCount = Mathf.Min(maxHounds, companionCount + 1);
                break;
            case "210":
                nextHoundBonus += 4;
                break;
            case "211":
                if (companionCount > 0)
                {
                    e.Hit(target, 5);
                    HoundAttack(e, target);
                }
                else
                    e.Hit(target, 3);
                break;
        }
    }
}
