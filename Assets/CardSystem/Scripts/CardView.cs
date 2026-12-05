using UnityEngine;
using UnityEngine.UI;

public class CardView : MonoBehaviour
{
    [SerializeField]
    private Image cardImage;

    public CardDefinition card;
    public Text upgradeLabel;
    private CardSeal shownSeal;
    private int shownUpgrade = -1;
    private bool shownFree;

    private void LateUpdate()
    {
        if (card == null || upgradeLabel == null) return;
        if (shownSeal == card.Seal && shownUpgrade == card.upgradeCount && shownFree == card.freeUntilPlayed) return;
        shownSeal = card.Seal;
        shownUpgrade = card.upgradeCount;
        shownFree = card.freeUntilPlayed;
        string text = "";
        if (card.Seal != CardSeal.None) text += "인장: " + CardSealEffects.GetName(card.Seal) + "\n";
        if (card.damageBonus > 0) text += "피해 +" + card.damageBonus + " ";
        if (card.healBonus > 0) text += "회복 +" + card.healBonus + " ";
        if (card.blockBonus > 0) text += "방어 +" + card.blockBonus + " ";
        if (card.breakBonus > 0) text += "브레이크 +" + card.breakBonus + " ";
        if (card.drawBonus > 0) text += "드로우 +" + card.drawBonus + " ";
        if (card.costReduction > 0) text += "비용 -" + card.costReduction + " ";
        if (card.criticalChanceBonus > 0) text += "치명타 +" + card.criticalChanceBonus + "%p ";
        if (card.freeUntilPlayed) text += "\n다음 사용 0코스트";
        upgradeLabel.text = text;
        upgradeLabel.transform.parent.gameObject.SetActive(text.Length > 0);
    }

    public void SetCard(CardDefinition definition)
    {
        // 뽑은 카드의 ID에 해당하는 정보와 이미지를 사용한다.
        string imagePath = "CardImages/" + definition.cardId;
        Sprite image = Resources.Load<Sprite>(imagePath);

        if (image == null)
        {
            throw new System.InvalidOperationException("카드 이미지를 찾을 수 없습니다: " + imagePath);
        }

        if (upgradeLabel != null) upgradeLabel.font = CardUpgradeText.GetFont();
        card = definition;
        cardImage.sprite = image;
        gameObject.name = definition.cardId + "_" + definition.cardName;
    }
}
