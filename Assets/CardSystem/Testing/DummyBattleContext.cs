using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 임시 플레이어 수치와 테스트 버튼만 담당한다. 카드 효과 규칙은 여기에 넣지 않는다.
public class DummyBattleContext : CardBattleContext
{
    public HandManager hand;
    public CardDatabase database;
    public CardEffectResolver effects;
    public Text status;
    public InputField cardIdInput;
    public Dropdown jobDropdown;
    public List<CardTarget> enemies = new List<CardTarget>();
    public float playerHealth = 40;
    public float playerBlock;
    public int playerMana = 8;
    public int manaPerTurn = 8;
    public float enemyDamage = 6;
    private CardTarget selected;
    private string stageMessage = "";

    public override float Health { get { return playerHealth; } set { playerHealth = value; } }
    public override float MaxHealth { get { return 40; } }
    public override float Block { get { return playerBlock; } set { playerBlock = value; } }
    public override int Mana { get { return playerMana; } set { playerMana = value; } }
    public override List<CardTarget> Targets { get { return enemies; } }
    public override CardTarget SelectedTarget { get { return selected; } set { selected = value; } }

    private void Awake()
    {
        if (enemies.Count > 0) selected = enemies[0];
    }

    public void RefillMana() { playerMana = manaPerTurn; }

    public void ResolveEnemyTurn()
    {
        for (int i = 0; i < enemies.Count && playerHealth > 0; i++)
        {
            DummyMonster enemy = (DummyMonster)enemies[i];
            effects.ResolveEnemyAction(enemy, enemyDamage, enemy.spellAttack);
        }
    }

    public override void EndStage(bool receiveReward)
    {
        stageMessage = "Stage ended / Reward: " + receiveReward;
        Debug.Log(stageMessage);
    }

    public void GiveTestCard()
    {
        if (!hand.CanUseCards()) return;
        string id = cardIdInput.text.Trim();
        CardDefinition card = database.FindCard(id);
        if (card == null) { Debug.Log("존재하지 않는 카드 ID: " + id); return; }
        hand.GiveCard(card);
    }

    public void RestartBattle()
    {
        TurnTestController controller = FindFirstObjectByType<TurnTestController>();
        if (controller != null) controller.CancelPendingTurn();
        for (int i = 0; i < enemies.Count; i++) ((DummyMonster)enemies[i]).ResetDummy();
        playerHealth = MaxHealth;
        playerBlock = 0;
        RefillMana();
        stageMessage = "";
        CharacterClass job = CharacterClass.Archer;
        if (jobDropdown.value == 0) job = CharacterClass.Warrior;
        else if (jobDropdown.value == 1) job = CharacterClass.Mage;
        
        hand.PrepareDeck(job);
        hand.ChangeTurn(BattleTurn.Player);
    }

    private void Update()
    {
        if (status == null || database.CurrentDeck == null) return;
        Deck deck = database.CurrentDeck;
        status.text = "TEST PLAYER   HP " + playerHealth.ToString("0.#") + "/40   Block " + playerBlock +
            "   Mana " + playerMana + "/" + manaPerTurn + "\nMomentum " + effects.momentum +
            "   Hounds " + effects.archerEffects.companionCount + "   Counter " + effects.counterChance + "%" +
            "   Next chain " + effects.NextChainStep + "\nDraw " + deck.drawPile.Count + "   Hand " + deck.handCards.Count +
            "   Discard " + deck.discardPile.Count + "   Exhaust " + deck.exhaustPile.Count + "   " + stageMessage;
    }
}
