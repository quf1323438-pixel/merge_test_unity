using System.Collections;
using UnityEngine;

// 턴 진행만 담당한다. 카드 효과 계산은 기존 카드 시스템이 처리한다.
public class TurnManager : MonoBehaviour
{
    public HandManager hand;
    public BattleContext battle;
    public BattleUI ui;
    public StageManager stage;
    public float enemyActionDelay = 0.7f;

    public bool IsBattleRunning { get; private set; }
    public int TurnNumber { get; private set; }
    public BattleResult Result { get; private set; }
    private bool endTurnRequested;
    private bool resultRequested;
    private BattleResult requestedResult;
    private Coroutine monsterRoutine;

    public void StartBattle()
    {
        if (IsBattleRunning) return;
        endTurnRequested = resultRequested = false;
        TurnNumber = 0;
        battle.PrepareEnemies();
        hand.BeginStage();
        IsBattleRunning = true;
        ui.HideResult();
        StartPlayerTurn();
    }

    void Update()
    {
        if (!IsBattleRunning) return;
        // 카드 사용과 버린 더미 정리가 끝난 다음 프레임 처리 지점에서 요청을 받는다.
        if (CheckBattleEnd()) return;
        if (endTurnRequested)
        {
            endTurnRequested = false;
            EndPlayerTurn();
        }
    }

    void StartPlayerTurn()
    {
        if (!IsBattleRunning || CheckBattleEnd()) return;
        TurnNumber++;
        battle.RefillMana();
        hand.ChangeTurn(BattleTurn.Player);
    }

    public void RequestEndPlayerTurn()
    {
        if (!IsBattleRunning || !hand.CanUseCards() || monsterRoutine != null) return;
        endTurnRequested = true;
    }

    void EndPlayerTurn()
    {
        if (!IsBattleRunning || hand.CurrentTurn != BattleTurn.Player || monsterRoutine != null) return;
        if (!hand.ChangeTurn(BattleTurn.Monster)) return;
        if (!CheckBattleEnd()) monsterRoutine = StartCoroutine(MonsterTurn());
    }

    IEnumerator MonsterTurn()
    {
        for (int i = 0; i < battle.enemies.Count; i++)
        {
            // 대기 중 전투가 끝나면 EndBattle/CancelBattle에서 이 코루틴을 중단한다.
            yield return new WaitForSeconds(enemyActionDelay);
            if (!IsBattleRunning || CheckBattleEnd()) yield break;
            BattleMonster enemy = battle.enemies[i] as BattleMonster;
            if (enemy != null && enemy.Health > 0) enemy.Act();
            if (CheckBattleEnd()) yield break;
        }
        monsterRoutine = null;
        StartPlayerTurn();
    }

    public void RequestEndBattle(BattleResult result)
    {
        if (!IsBattleRunning || resultRequested) return;
        resultRequested = true;
        requestedResult = result;
    }

    bool CheckBattleEnd()
    {
        // 패배를 먼저 검사한다. 퇴출된 적은 살아 있으므로 승리로 계산하지 않는다.
        if (battle.Health <= 0) { EndBattle(BattleResult.Defeat); return true; }
        if (resultRequested) { EndBattle(requestedResult); return true; }
        bool allDead = true;
        for (int i = 0; i < battle.enemies.Count; i++)
            if (battle.enemies[i].Health > 0) allDead = false;
        if (allDead) { EndBattle(BattleResult.Victory); return true; }
        return false;
    }

    void EndBattle(BattleResult result)
    {
        if (!IsBattleRunning) return;
        Result = result;
        CancelBattle();
        // 마지막 방은 결과 화면에서 모험 완료를 확정한다.
        if (result != BattleResult.Defeat && stage.CurrentRoom != null && stage.CurrentRoom.type == RoomType.Boss)
            stage.CompleteRoom();
        ui.ShowResult(result);
    }

    public void CancelBattle()
    {
        IsBattleRunning = false;
        endTurnRequested = resultRequested = false;
        if (monsterRoutine != null)
        {
            StopCoroutine(monsterRoutine);
            monsterRoutine = null;
        }
        if (hand != null) hand.FinishBattle();
    }

    public void ConfirmResult()
    {
        if (IsBattleRunning) return;
        if (Result == BattleResult.Defeat || stage.RunCompleted) stage.StartNewRun(hand.SelectedJob);
        else stage.ReturnFromBattle();
    }

    void OnDisable()
    {
        CancelBattle();
    }
}

public enum BattleResult { Victory, Defeat, Escape }
