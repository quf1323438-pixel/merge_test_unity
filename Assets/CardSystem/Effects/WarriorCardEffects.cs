using UnityEngine;

public static class WarriorCardEffects
{
    public static void Apply(CardEffectResolver e, CardDefinition card, CardTarget target, bool linked)
    {
        switch (card.cardId)
        {
            case "001": // 내려 베기
                e.Hit(target, 5f);
                break;

            case "002": // 칼등 치기
                e.Hit(target, 3f);
                if (target != null)
                {
                    e.AddBreak(target, card.cost * e.breakPerMana + card.breakBonus);
                }
                break;

            case "003": // 밀어 붙이기
                e.Hit(target, linked ? 5f : 4f);
                if (linked)
                {
                    e.momentum += 1;
                }
                break;

            case "004": // 방패 타격
            {
                float spentBlock = Mathf.Clamp(e.context.Block, 0f, linked ? 5f : 3f);
                e.context.Block -= spentBlock;
                e.Hit(target, spentBlock * (linked ? 2f : 1f));
                break;
            }

            case "005": // 기세 분출
            {
                float damage = linked ? 8f + e.momentum * 2f : 4f + e.momentum;
                e.Hit(target, damage);
                e.momentum = 0;
                break;
            }

            case "006": // 방패 무장
                e.GainBlock(4f);
                break;

            case "007": // 갑옷 장착
                e.GainBlock(8f);
                break;

            case "008": // 무거운 갑옷
            case "009": // 방패 장착
                e.GainBlock(8f);
                e.AddCard("009", true);
                break;

            case "010": // 광란: 공격할 때마다 살아 있는 적을 다시 선택한다.
                for (int hit = 0; hit < 3; hit++)
                {
                    CardTarget randomTarget = e.RandomTarget();
                    if (randomTarget == null)
                    {
                        break;
                    }

                    float damage = randomTarget.Health <= randomTarget.MaxHealth * 0.5f ? 3f : 2f;
                    e.Hit(randomTarget, damage);
                }
                break;

            case "011": // 칼날 폭풍
                for (int i = e.context.Targets.Count - 1; i >= 0; i--)
                {
                    CardTarget enemy = e.context.Targets[i];
                    if (enemy == null || enemy.Health <= 0f)
                    {
                        continue;
                    }

                    float damage = enemy.Health <= enemy.MaxHealth * 0.5f ? 3f : 1f;
                    e.Hit(enemy, damage);
                }
                break;

            case "012": // 격돌
                e.guaranteedCounter = true;
                e.counterChance = Mathf.Clamp(e.counterChance + 10f, 0f, 100f);
                break;
        }
    }
}
