using System.Collections.Generic;
using UnityEngine;

// 카드 시스템이 사용하는 체력/마나/대상을 현재 전투와 연결한다.
public class BattleContext : CardBattleContext
{
    public TurnManager turns;
    public List<CardTarget> enemies = new List<CardTarget>();
    public float maxHealth = 40f;
    public float playerHealth = 40f;
    public float playerBlock;
    public int playerMana;
    public int manaPerTurn = 8;
    private CardTarget selectedTarget;

    public override float Health { get { return playerHealth; } set { playerHealth = Mathf.Clamp(value, 0, maxHealth); } }
    public override float MaxHealth { get { return maxHealth; } }
    public override float Block { get { return playerBlock; } set { playerBlock = Mathf.Max(0, value); } }
    public override int Mana { get { return playerMana; } set { playerMana = value; } }
    public override List<CardTarget> Targets { get { return enemies; } }
    public override CardTarget SelectedTarget { get { return selectedTarget; } set { selectedTarget = value; } }

    public void PrepareEnemies()
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            BattleMonster enemy = enemies[i] as BattleMonster;
            if (enemy != null) enemy.ResetMonster();
        }
        selectedTarget = enemies.Count > 0 ? enemies[0] : null;
        playerBlock = 0;
    }

    public void RefillMana()
    {
        playerMana = manaPerTurn;
    }

    public void ResetPlayer()
    {
        playerHealth = maxHealth;
        playerBlock = 0;
        playerMana = 0;
    }

    public override void EndStage(bool receiveReward)
    {
        // 탈출 카드도 카드 정리가 끝난 뒤 턴 관리자에서 종료한다.
        turns.RequestEndBattle(receiveReward ? BattleResult.Victory : BattleResult.Escape);
    }
}
