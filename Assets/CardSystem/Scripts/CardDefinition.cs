using System;

[Serializable]
public class CardDefinition
{
    public string cardId;
    public CharacterClass characterClass;
    public string cardName;
    public int cost;
    public string cardCategory;
    public int chainStep;
    public string imageFile;
    public string linkedImageFile;
    public string description;
    public string linkedDescription;

    // CSV 원본이 아닌 덱 속의 물리적 카드 한 장에 저장되는 강화 상태.
    [UnityEngine.SerializeField] private CardSeal seal;
    public CardSeal Seal { get { return seal; } }
    public int upgradeCount;
    public float damageBonus, healBonus, blockBonus, breakBonus;
    public int drawBonus;
    public int costReduction;
    public float criticalChanceBonus; // 퍼센트 단위: 5는 5%p
    public bool temporary;
    public bool freeUntilPlayed;

    public bool TryAttachSeal(CardSeal newSeal)
    {
        if (seal != CardSeal.None || newSeal == CardSeal.None || !Enum.IsDefined(typeof(CardSeal), newSeal)) return false;
        seal = newSeal;
        return true;
    }

    // 같은 종류여도 덱 속의 '한 장'은 서로 다른 객체여야 한다.
    public CardDefinition CreateCopy()
    {
        CardDefinition copy = new CardDefinition();
        copy.cardId = cardId;
        copy.characterClass = characterClass;
        copy.cardName = cardName;
        copy.cost = cost;
        copy.cardCategory = cardCategory;
        copy.chainStep = chainStep;
        copy.imageFile = imageFile;
        copy.linkedImageFile = linkedImageFile;
        copy.description = description;
        copy.linkedDescription = linkedDescription;
        copy.seal = seal;
        copy.upgradeCount = upgradeCount;
        copy.damageBonus = damageBonus;
        copy.healBonus = healBonus;
        copy.blockBonus = blockBonus;
        copy.breakBonus = breakBonus;
        copy.drawBonus = drawBonus;
        copy.costReduction = costReduction;
        copy.criticalChanceBonus = criticalChanceBonus;
        copy.temporary = temporary;
        // 0코스트는 그 한 장의 일시 상태이므로 새 복사본에는 넘기지 않는다.
        return copy;
    }
}

[Serializable]
public class StartingDeckEntry
{
    public CharacterClass characterClass;
    public string cardId;
    public int count;
}
