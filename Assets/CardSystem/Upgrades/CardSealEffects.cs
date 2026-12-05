using System.Collections.Generic;

public enum CardSeal
{
    None, Collapse, Encore, Pierce, Spread, AdLib, Foreshadow, CurtainCall
}

// 카드 한 장과 적 한 마리의 복선 누적 횟수. ID가 같아도 카드 객체가 다르면 별개다.
public class ForeshadowMark
{
    public CardDefinition card;
    public CardTarget target;
    public int count;
}

[System.Serializable]
public class CardSealEffects
{
    // 2026-12-01 임시 확정: 붕괴는 브레이크를 즉시 100 채운다.
    public float collapseBreak = 100;
    private List<ForeshadowMark> marks = new List<ForeshadowMark>();

    public static string GetName(CardSeal seal)
    {
        switch (seal)
        {
            case CardSeal.Collapse: return "붕괴";
            case CardSeal.Encore: return "앙코르";
            case CardSeal.Pierce: return "관통";
            case CardSeal.Spread: return "확산";
            case CardSeal.AdLib: return "애드리브";
            case CardSeal.Foreshadow: return "복선";
            case CardSeal.CurtainCall: return "커튼콜";
            default: return "없음";
        }
    }

    public void ResetStage() { marks.Clear(); }

    public int GetChainStep(CardDefinition card, int previousStep)
    {
        int needed = previousStep > 0 && previousStep < 3 ? previousStep + 1 : 1;
        if (card.Seal == CardSeal.AdLib) return needed;
        return card.chainStep;
    }

    public void BeforeEffect(CardEffectResolver effects, CardDefinition card, CardTarget target, bool needsTarget)
    {
        if (target == null || !target.IsAvailable()) return;
        if (card.Seal == CardSeal.Collapse && needsTarget) effects.AddBreak(target, collapseBreak);
        if (card.Seal != CardSeal.Foreshadow || !needsTarget || target.IsBoss) return;

        ForeshadowMark mark = null;
        for (int i = 0; i < marks.Count; i++)
            if (marks[i].card == card && marks[i].target == target) mark = marks[i];
        if (mark == null)
        {
            mark = new ForeshadowMark();
            mark.card = card;
            mark.target = target;
            marks.Add(mark);
        }
        mark.count++;
        if (mark.count >= 5)
        {
            mark.count = 0;
            effects.DamageEnemy(target, target.Health, true, card);
        }
    }

    public void AfterKill(CardEffectResolver effects, CardDefinition card)
    {
        if (card == null || card.Seal != CardSeal.CurtainCall) return;
        CardDefinition drawn = effects.hand.DrawEffectCard();
        if (drawn != null) drawn.freeUntilPlayed = true;
    }
}
