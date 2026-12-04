using UnityEngine;

public static class MageCardEffects
{
    public static void Apply(CardEffectResolver e, CardDefinition card, CardTarget target, bool linked)
    {
        switch (card.cardId)
        {
            case "101":
                e.Hit(target, 5);
                break;
            case "102":
                if (!e.Hit(target, 2) && target != null && Random.value < 0.5f)
                    target.burnTurns = e.statusDuration;
                break;
            case "103":
                e.GainBlock(linked ? 6 : 4);
                break;
            case "104":
                e.Draw(1);
                if (linked)
                    e.nextSpellDiscount = 3;
                break;
            case "105":
                if (linked)
                    e.HitAll(10);
                else
                    e.Hit(target, 7);
                break;
            case "106":
                e.Hit(target, 1);
                e.Draw(1);
                e.QueueReturn(card);
                break;
            case "107":
                int count = e.ExhaustHand("106");
                for (int i = 0; i < count; i++)
                    e.AddCard("111", false);
                break;
            case "108":
                e.ReplayLastSpells(3);
                break;
            case "109":
                e.Hit(target, 3);
                break;
            case "110":
                if (!e.Hit(target, 3) && target != null && !target.IsBoss && Random.value < 0.3f)
                    target.stunTurns = 1;
                break;
            case "111":
                e.ReplayTurn();
                break;
        }
    }
}
