using UnityEngine;

public enum CardUpgradeStat { Damage, Heal, Block, Break, Draw, Cost, Critical }

// 여기의 N을 수정하면 이후 강화에 적용된다. 이미 강화한 카드의 수치는 유지한다.
public class CardUpgradeRules : MonoBehaviour
{
    [Header("임시 강화량: 기획 확정 시 여기서 변경")]
    [Min(0)] public float damageIncrease = 2; // N1: 직접 피해 한 타격당
    [Min(0)] public float healIncrease = 2;   // N2: 회복
    [Min(0)] public float blockIncrease = 2;  // N3: 방어도 획득
    [Min(0)] public float breakIncrease = 5;  // N4: 카드 고유 브레이크 증가
    [Min(0)] public int drawIncrease = 1;     // N5: 드로우

    [Min(0)] public int costDecrease = 1;
    [Min(0)] public float criticalIncrease = 5; // 퍼센트 포인트

    public bool CanUpgrade(CardDefinition card, CardUpgradeStat stat)
    {
        if (card == null) return false;
        string id = card.cardId;
        switch (stat)
        {
            case CardUpgradeStat.Cost: return card.cost - card.costReduction > 0;
            case CardUpgradeStat.Critical:
                return card.criticalChanceBonus < 100 && CanUpgrade(card, CardUpgradeStat.Damage);
            case CardUpgradeStat.Damage:
                switch (id)
                {
                    case "001": case "002": case "003": case "004": case "005": case "010": case "011":
                    case "101": case "102": case "105": case "106": case "109": case "110":
                    case "201": case "202": case "203": case "204": case "205": case "211":
                    case "304": case "309": return true;
                }
                break;
            case CardUpgradeStat.Heal: return id == "301" || id == "302";
            case CardUpgradeStat.Block: return id == "006" || id == "007" || id == "008" || id == "009" || id == "103" || id == "313";
            case CardUpgradeStat.Break: return id == "002" || id == "314";
            case CardUpgradeStat.Draw: return id == "104" || id == "106" || id == "201" || id == "312";
        }
        return false;
    }

    public bool TryUpgrade(CardDefinition card, CardUpgradeStat stat)
    {
        if (!CanUpgrade(card, stat)) return false;
        switch (stat)
        {
            case CardUpgradeStat.Damage:
                if (damageIncrease <= 0) return false;
                card.damageBonus += damageIncrease; break;
            case CardUpgradeStat.Heal:
                if (healIncrease <= 0) return false;
                card.healBonus += healIncrease; break;
            case CardUpgradeStat.Block:
                if (blockIncrease <= 0) return false;
                card.blockBonus += blockIncrease; break;
            case CardUpgradeStat.Break:
                if (breakIncrease <= 0) return false;
                card.breakBonus += breakIncrease; break;
            case CardUpgradeStat.Draw:
                if (drawIncrease <= 0) return false;
                card.drawBonus += drawIncrease; break;
            case CardUpgradeStat.Cost:
                if (costDecrease <= 0) return false;
                card.costReduction = Mathf.Min(card.cost, card.costReduction + costDecrease); break;
            case CardUpgradeStat.Critical:
                if (criticalIncrease <= 0) return false;
                card.criticalChanceBonus = Mathf.Min(100, card.criticalChanceBonus + criticalIncrease); break;
            default: return false;
        }
        card.upgradeCount++;
        return true;
    }
}
