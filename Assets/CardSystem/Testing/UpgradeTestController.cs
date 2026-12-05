using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 지도/이벤트 화면이 만들어지면 제거할 테스트 UI. 실제 규칙은 Upgrades 폴더에 있다.
public class UpgradeTestController : MonoBehaviour
{
    public HandManager hand;
    public CardDatabase database;
    public CardEffectResolver effects;
    public CardUpgradeRules rules;
    public DummyBattleContext battle;
    public Dropdown cardDropdown, sealDropdown, statDropdown, propDropdown;
    public Text message, ownedProps;
    public GameObject panel;
    private List<CardDefinition> cards = new List<CardDefinition>();

    private void Awake()
    {
        Text[] labels = GetComponentsInChildren<Text>(true);
        for (int i = 0; i < labels.Length; i++) labels[i].font = CardUpgradeText.GetFont();
    }

    private void Start() { RefreshCards(); }

    public void TogglePanel()
    {
        panel.SetActive(!panel.activeSelf);
        if (panel.activeSelf) RefreshCards();
    }

    public CardDefinition SelectedCard()
    {
        if (cardDropdown.value < 0 || cardDropdown.value >= cards.Count) return null;
        CardDefinition card = cards[cardDropdown.value];
        // 창을 연 채 새 게임을 시작했다면 이전 덱의 카드를 수정하지 않는다.
        if (database.CurrentDeck == null || !database.CurrentDeck.GetOwnedCards().Contains(card)) return null;
        return card;
    }

    public void RefreshCards()
    {
        CardDefinition selected = SelectedCard();
        cards.Clear();
        if (database.CurrentDeck != null) cards = database.CurrentDeck.GetOwnedCards();
        List<string> labels = new List<string>();
        int selection = 0;
        for (int i = 0; i < cards.Count; i++)
        {
            CardDefinition card = cards[i];
            labels.Add((i + 1) + ". " + card.cardId + " " + card.cardName + " [" +
                CardSealEffects.GetName(card.Seal) + "] 강화 " + card.upgradeCount);
            if (card == selected) selection = i;
        }
        cardDropdown.ClearOptions();
        cardDropdown.AddOptions(labels);
        cardDropdown.value = selection;
        cardDropdown.RefreshShownValue();
    }

    public void AttachSeal()
    {
        if (!hand.CanUseCards()) { message.text = "플레이어 턴 드로우 완료 후 적용하세요."; return; }
        CardDefinition card = SelectedCard();
        CardSeal seal = (CardSeal)(sealDropdown.value + 1);
        if (card == null || !card.TryAttachSeal(seal)) message.text = "인장은 한 장당 하나이며 교체할 수 없습니다.";
        else message.text = card.cardName + "에 " + CardSealEffects.GetName(seal) + " 부여 완료";
        RefreshCards();
    }

    public void UpgradeCard()
    {
        if (!hand.CanUseCards()) { message.text = "플레이어 턴 드로우 완료 후 적용하세요."; return; }
        CardDefinition card = SelectedCard();
        if (!rules.TryUpgrade(card, (CardUpgradeStat)statDropdown.value)) message.text = "이 카드에 없는 효과이거나 증가량이 0입니다.";
        else message.text = card.cardName + ": 선택한 항목만 강화했습니다. 코스트는 유지됩니다.";
        RefreshCards();
    }

    public void AcquireProp()
    {
        StageProp prop = (StageProp)propDropdown.value;
        message.text = effects.stageProps.TryAcquire(prop) ? StagePropEffects.GetName(prop) + " 획득" : "이미 가지고 있는 소품입니다.";
    }

    // 소유 카드/인장/강화/소품을 유지하고 전투 상태만 초기화하는 시연 버튼.
    public void NextStage()
    {
        TurnTestController turn = FindFirstObjectByType<TurnTestController>();
        if (turn != null) turn.CancelPendingTurn();
        hand.BeginStage();
        for (int i = 0; i < battle.enemies.Count; i++) ((DummyMonster)battle.enemies[i]).ResetDummy();
        battle.Block = 0;
        battle.RefillMana();
        hand.ChangeTurn(BattleTurn.Player);
        RefreshCards();
        message.text = "다음 전투: 인장/강화/소품 유지, 생성 카드 정리, 전투당 횟수 초기화";
    }

    private void Update()
    {
        string text = "보유 소품: ";
        for (int i = 0; i < effects.stageProps.owned.Count; i++)
            text += StagePropEffects.GetName(effects.stageProps.owned[i]) + " / ";
        ownedProps.text = text;
    }
}
