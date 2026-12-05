using System.Collections.Generic;
using UnityEngine;

// 조우/상점의 표시와 선택만 담당한다. 적용 가능 여부는 각 담당 스크립트에서 검사한다.
public class CardServiceUI : MonoBehaviour
{
    public StageManager stage;
    public RunData run;
    public Shop shop;
    public EncounterController encounter;
    public GameObject view;
    public UnityEngine.UI.Image background;
    public Sprite shopBackground;
    public Sprite encounterBackground;
    public GameObject player;
    public UnityEngine.UI.RawImage npc;
    public GameObject shopBoard;
    public GameObject encounterBoard;
    public GameObject sealOptions;
    public GameObject upgradeOptions;
    public UnityEngine.UI.ScrollRect shopScroll;
    public UnityEngine.UI.ScrollRect encounterScroll;
    public ServiceChoiceButton cardButtonPrefab;
    public ServiceChoiceButton[] upgradeButtons;
    public UnityEngine.UI.Image beforeImage;
    public UnityEngine.UI.Image afterImage;
    public UnityEngine.UI.Image sealPreview;
    public Sprite[] sealImages;
    public TMPro.TMP_Text beforeLabel;
    public TMPro.TMP_Text afterLabel;
    public TMPro.TMP_Text title;
    public TMPro.TMP_Text message;
    public TMPro.TMP_Text goldLabel;
    public TMPro.TMP_Text serviceGoldLabel;
    public TMPro.TMP_Text actionLabel;
    public UnityEngine.UI.Button actionButton;
    public List<CardDefinition> displayedCards = new List<CardDefinition>();
    public bool IsShop { get; private set; }
    public bool Selling { get; private set; }
    private int selected = -1;
    private CardSeal selectedSeal = CardSeal.Pierce;
    private CardUpgradeStat selectedStat = CardUpgradeStat.Damage;
    private CardDefinition beforeCard;
    private int shownGold = -1;

    void Update()
    {
        if (shownGold != run.Gold)
        {
            shownGold = run.Gold;
            goldLabel.text = "골드 " + shownGold;
            serviceGoldLabel.text = "골드 " + shownGold;
        }
        goldLabel.transform.parent.gameObject.SetActive(!view.activeSelf);
    }

    public void Open(RoomNode room)
    {
        IsShop = room.type == RoomType.Shop;
        Selling = false;
        selected = -1;
        beforeCard = null;
        if (shop.database.CurrentDeck == null) shop.hand.PrepareDeck(shop.hand.SelectedJob);
        if (IsShop) shop.Enter(room);
        else encounter.Enter(room);
        view.SetActive(true);
        background.sprite = IsShop ? shopBackground : encounterBackground;
        player.SetActive(!IsShop);
        npc.gameObject.SetActive(!IsShop);
        shopBoard.SetActive(IsShop);
        encounterBoard.SetActive(!IsShop);
        bool inspector = encounter.Npc == EncounterType.TicketInspector;
        sealOptions.SetActive(!IsShop && inspector);
        upgradeOptions.SetActive(!IsShop && !inspector);
        // 투명 원본 3인 그림의 NPC 영역만 표시한다. 원본 이미지는 수정하지 않는다.
        npc.uvRect = inspector ? new Rect(0.30f, 0, 0.30f, 1) : new Rect(0.65f, 0, 0.34f, 1);
        npc.rectTransform.sizeDelta = new Vector2(inspector ? 554 : 628, 620);
        title.text = IsShop ? "그림자 상인" : (inspector ? "검표원 · 카드 인장" : "인쇄공 · 수치 강화");
        message.text = IsShop ? "카드를 선택한 뒤 구매하세요." : "소유 카드 한 장을 선택하세요. 이번 방문은 1회 무료입니다.";
        message.rectTransform.anchoredPosition = new Vector2(0, IsShop ? -300 : -235);
        actionButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(180, IsShop ? -390 : -475);
        serviceGoldLabel.rectTransform.anchoredPosition = IsShop ? new Vector2(260, 300) : new Vector2(710, 435);
        for (int i = 0; i < upgradeButtons.Length; i++) upgradeButtons[i].label.text = UpgradeLabel((CardUpgradeStat)i);
        RefreshCards();
        Canvas.ForceUpdateCanvases();
        shopScroll.StopMovement();
        encounterScroll.StopMovement();
        shopScroll.verticalNormalizedPosition = 1;
        encounterScroll.horizontalNormalizedPosition = 0;
    }

    string UpgradeLabel(CardUpgradeStat stat)
    {
        CardUpgradeRules rules = encounter.upgrades;
        switch (stat)
        {
            case CardUpgradeStat.Damage: return "피해 +" + rules.damageIncrease;
            case CardUpgradeStat.Heal: return "회복 +" + rules.healIncrease;
            case CardUpgradeStat.Block: return "방어 +" + rules.blockIncrease;
            case CardUpgradeStat.Break: return "브레이크 +" + rules.breakIncrease;
            case CardUpgradeStat.Draw: return "드로우 +" + rules.drawIncrease;
            case CardUpgradeStat.Cost: return "비용 -" + rules.costDecrease;
            default: return "치명타 +" + rules.criticalIncrease + "%p";
        }
    }

    public void Close()
    {
        view.SetActive(false);
        selected = -1;
    }

    public void ShowBuy()
    {
        if (!IsShop) return;
        Selling = false;
        selected = -1;
        message.text = "카드를 선택한 뒤 구매하세요.";
        RefreshCards();
    }

    public void ShowSell()
    {
        if (!IsShop) return;
        Selling = true;
        selected = -1;
        message.text = "판매할 실제 카드 한 장을 선택하세요.";
        RefreshCards();
    }

    void RefreshCards()
    {
        displayedCards.Clear();
        if (IsShop && !Selling) displayedCards.AddRange(shop.offers);
        else displayedCards.AddRange(shop.database.CurrentDeck.GetOwnedCards());
        RectTransform content = IsShop ? shopScroll.content : encounterScroll.content;
        for (int i = content.childCount - 1; i >= 0; i--)
        {
            content.GetChild(i).gameObject.SetActive(false);
            Destroy(content.GetChild(i).gameObject);
        }
        if (IsShop)
            content.sizeDelta = new Vector2(700, Mathf.Max(shopScroll.viewport.rect.height, Mathf.CeilToInt(displayedCards.Count / 3f) * 330));
        else content.sizeDelta = new Vector2(Mathf.Max(1060, displayedCards.Count * 140), 205);
        for (int i = 0; i < displayedCards.Count; i++)
        {
            CardDefinition card = displayedCards[i];
            ServiceChoiceButton tile = Instantiate(cardButtonPrefab, content);
            tile.ui = this;
            tile.index = i;
            tile.picture.sprite = Resources.Load<Sprite>("CardImages/" + card.cardId);
            RectTransform rect = (RectTransform)tile.transform;
            rect.anchorMin = rect.anchorMax = IsShop ? new Vector2(0.5f, 1) : new Vector2(0, 0.5f);
            rect.anchoredPosition = IsShop ? new Vector2((i % 3 - 1) * 225, -165 - i / 3 * 330) : new Vector2(70 + i * 140, 0);
            rect.localScale = Vector3.one * (IsShop ? 1 : 0.58f);
            bool sold = IsShop && !Selling && shop.sold[i];
            tile.GetComponent<UnityEngine.UI.Button>().interactable = !sold;
            tile.picture.color = new Color(1, 1, 1, sold ? 0.3f : 1);
            tile.border.color = i == selected ? new Color(0.95f, 0.73f, 0.28f) : new Color(0.35f, 0.22f, 0.12f);
            tile.label.text = IsShop ? (sold ? "품절" : (Selling ? "판매 " + shop.GetSellPrice(card) : "구매 " + shop.GetPrice(card)) + " 골드") : "#" + (i + 1) + " · 강화 " + card.upgradeCount;
        }
        RefreshPreview();
    }

    public void SelectCard(int index)
    {
        if (index < 0 || index >= displayedCards.Count || (!IsShop && encounter.Completed)) return;
        selected = index;
        beforeCard = displayedCards[index].CreateCopy();
        if (!IsShop && encounter.Npc == EncounterType.Printer && !encounter.upgrades.CanUpgrade(beforeCard, selectedStat))
        {
            for (int i = 0; i < 7; i++)
                if (encounter.upgrades.CanUpgrade(beforeCard, (CardUpgradeStat)i)) { selectedStat = (CardUpgradeStat)i; break; }
        }
        RefreshCards();
    }

    public void SelectSeal(int index)
    {
        if (IsShop || encounter.Completed || index < 1 || index > 7) return;
        selectedSeal = (CardSeal)index;
        RefreshPreview();
    }

    public void SelectUpgrade(int index)
    {
        if (IsShop || encounter.Completed || index < 0 || index > 6) return;
        selectedStat = (CardUpgradeStat)index;
        RefreshPreview();
    }

    public void Apply()
    {
        string reason = "카드를 선택해주세요.";
        bool success = false;
        CardDefinition card = selected >= 0 && selected < displayedCards.Count ? displayedCards[selected] : null;
        if (IsShop)
        {
            success = Selling ? shop.TrySell(card, out reason) : shop.TryBuy(selected, out reason);
            if (success) selected = -1;
        }
        else if (encounter.Npc == EncounterType.TicketInspector) success = encounter.TrySeal(card, selectedSeal, out reason);
        else success = encounter.TryUpgrade(card, selectedStat, out reason);
        message.text = success ? (IsShop ? "거래를 완료했습니다." : "적용 완료! 카드에 영구 반영됐습니다. 지도로 돌아가세요.") : reason;
        RefreshCards();
    }

    void RefreshPreview()
    {
        bool hasCard = selected >= 0 && selected < displayedCards.Count;
        actionButton.interactable = hasCard && (IsShop || !encounter.Completed);
        actionLabel.text = IsShop ? (Selling ? "선택 카드 판매" : "선택 카드 구매") : "선택 효과 적용 (무료)";
        if (IsShop) return;
        beforeImage.gameObject.SetActive(hasCard);
        afterImage.gameObject.SetActive(hasCard);
        beforeLabel.text = afterLabel.text = "";
        sealPreview.gameObject.SetActive(false);
        if (!hasCard) return;
        CardDefinition card = displayedCards[selected];
        CardDefinition after = card.CreateCopy();
        if (!encounter.Completed)
        {
            if (encounter.Npc == EncounterType.TicketInspector) after.TryAttachSeal(selectedSeal);
            else encounter.upgrades.TryUpgrade(after, selectedStat);
        }
        Sprite sprite = Resources.Load<Sprite>("CardImages/" + card.cardId);
        beforeImage.sprite = afterImage.sprite = sprite;
        beforeLabel.text = "적용 전\n" + Describe(beforeCard);
        afterLabel.text = (encounter.Completed ? "적용 완료" : "적용 후 미리보기") + "\n" + Describe(after);
        if (after.Seal != CardSeal.None)
        {
            sealPreview.gameObject.SetActive(true);
            sealPreview.sprite = sealImages[(int)after.Seal - 1];
        }
        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            upgradeButtons[i].GetComponent<UnityEngine.UI.Button>().interactable = !encounter.Completed && encounter.upgrades.CanUpgrade(card, (CardUpgradeStat)i);
            upgradeButtons[i].border.color = i == (int)selectedStat ? new Color(1, 0.78f, 0.25f) : new Color(0.65f, 0.47f, 0.22f);
        }
    }

    public static string Describe(CardDefinition card)
    {
        if (card == null) return "";
        string text = "비용 " + Mathf.Max(0, card.cost - card.costReduction);
        if (card.Seal != CardSeal.None) text += " · " + CardSealEffects.GetName(card.Seal);
        if (card.damageBonus > 0) text += "\n피해 +" + card.damageBonus;
        if (card.healBonus > 0) text += "\n회복 +" + card.healBonus;
        if (card.blockBonus > 0) text += "\n방어 +" + card.blockBonus;
        if (card.breakBonus > 0) text += "\n브레이크 +" + card.breakBonus;
        if (card.drawBonus > 0) text += "\n드로우 +" + card.drawBonus;
        if (card.criticalChanceBonus > 0) text += "\n치명타 +" + card.criticalChanceBonus + "%p";
        return text;
    }

    public void Leave()
    {
        stage.ReturnFromService();
    }
}
