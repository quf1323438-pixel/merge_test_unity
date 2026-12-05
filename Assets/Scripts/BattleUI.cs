using UnityEngine;

// 표시와 버튼 입력만 담당한다. 턴 전환 규칙은 TurnManager에 있다.
public class BattleUI : MonoBehaviour
{
    public TurnManager turns;
    public BattleContext battle;
    public HandManager hand;
    public CardDatabase database;
    public TMPro.TMP_Text status;
    public TMPro.TMP_Text turnLabel;
    public UnityEngine.UI.Button endTurnButton;
    public GameObject resultPanel;
    public TMPro.TMP_Text resultTitle;
    public TMPro.TMP_Text resultDescription;
    public TMPro.TMP_Text resultButtonLabel;

    void Update()
    {
        endTurnButton.interactable = turns.IsBattleRunning && hand.CanUseCards();
        if (!turns.IsBattleRunning) return;
        string phase = "몬스터 턴";
        if (hand.CurrentTurn == BattleTurn.Player)
            phase = hand.IsDrawing ? "카드 뽑는 중" : "플레이어 턴";
        turnLabel.text = turns.TurnNumber + "턴 · " + phase;
        Deck deck = database.CurrentDeck;
        status.text = "체력 " + battle.Health.ToString("0.#") + "/" + battle.MaxHealth +
            "   방어 " + battle.Block + "   마나 " + battle.Mana + "/" + battle.manaPerTurn +
            "\n뽑기 " + deck.drawPile.Count + "   손패 " + deck.handCards.Count + "   버린 카드 " + deck.discardPile.Count;
    }

    public void EndTurn()
    {
        turns.RequestEndPlayerTurn();
    }

    public void HideResult()
    {
        resultPanel.SetActive(false);
    }

    public void ShowResult(BattleResult result)
    {
        resultTitle.text = "전투 승리";
        resultDescription.text = "방을 완료하고 지도로 돌아갑니다.\n전투 보상은 아직 연결되지 않았습니다.";
        resultButtonLabel.text = "지도로 돌아가기";
        if (result == BattleResult.Escape)
        {
            resultTitle.text = "전투 탈출";
            resultDescription.text = "보상 없이 전투를 종료하고 지도로 돌아갑니다.";
        }
        if (result == BattleResult.Defeat)
        {
            resultTitle.text = "패배";
            resultDescription.text = "새 모험을 시작하면 체력과 시작 덱이 초기화됩니다.";
            resultButtonLabel.text = "새 모험 시작";
        }
        if (turns.stage.RunCompleted)
        {
            resultTitle.text = result == BattleResult.Victory ? "제1막 완료" : "제1막 종료";
            resultDescription.text = result == BattleResult.Victory
                ? "마지막 전투를 완료했습니다. 새 모험을 시작할 수 있습니다."
                : "보상 없이 마지막 전투를 종료했습니다. 새 모험을 시작할 수 있습니다.";
            resultButtonLabel.text = "새 모험 시작";
        }
        resultPanel.SetActive(true);
    }

    public void ConfirmResult()
    {
        turns.ConfirmResult();
    }

    void OnDisable()
    {
        if (turns != null && turns.IsBattleRunning) turns.CancelBattle();
    }
}
