using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 팀원의 턴 시스템이 연결되면 이 컴포넌트가 붙은 테스트 패널을 제거한다.
public class TurnTestController : MonoBehaviour
{
    [SerializeField]
    private HandManager handManager;

    [SerializeField]
    private Button endTurnButton;

    [SerializeField]
    private Text turnLabel;

    [SerializeField]
    private float monsterTurnDuration = 1.5f;

    public DummyBattleContext battle;
    private Coroutine monsterRoutine;

    private void Start()
    {
        if (battle != null) battle.RefillMana();
        handManager.ChangeTurn(BattleTurn.Player);
    }

    private void Update()
    {
        endTurnButton.interactable = handManager.CanUseCards();

        // 카드 효과로 턴이 끝난 경우에도 동일한 테스트 몬스터 턴을 진행한다.
        if (handManager.CurrentTurn == BattleTurn.Monster && monsterRoutine == null &&
            battle != null && !battle.effects.StageEnded && battle.Health > 0)
            monsterRoutine = StartCoroutine(SimulateMonsterTurn());

        if (handManager.CurrentTurn == BattleTurn.Monster)
        {
            turnLabel.text = "Monster Turn (test)";
        }
        else if (handManager.IsDrawing)
        {
            turnLabel.text = "Player Turn - Drawing cards...";
        }
        else
        {
            turnLabel.text = "Player Turn - Play your cards";
        }

        // 기존 R키 드로우도 테스트 코드에서만 처리한다.
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            handManager.DrawCard();
        }
    }

    public void EndPlayerTurn()
    {
        if (!handManager.CanUseCards())
        {
            return;
        }

        if (!handManager.ChangeTurn(BattleTurn.Monster))
        {
            return;
        }

        endTurnButton.interactable = false;
        monsterRoutine = StartCoroutine(SimulateMonsterTurn());
    }

    private IEnumerator SimulateMonsterTurn()
    {
        yield return new WaitForSeconds(monsterTurnDuration);

        if (handManager.CurrentTurn == BattleTurn.Monster && (battle == null || !battle.effects.StageEnded))
        {
            if (battle != null) battle.ResolveEnemyTurn();
            if (battle == null || battle.Health > 0)
            {
                if (battle != null) battle.RefillMana();
                handManager.ChangeTurn(BattleTurn.Player);
            }
        }

        monsterRoutine = null;
    }

    private void OnDisable()
    {
        CancelPendingTurn();
    }

    public void CancelPendingTurn()
    {
        if (monsterRoutine != null)
        {
            StopCoroutine(monsterRoutine);
            monsterRoutine = null;
        }
    }
}
