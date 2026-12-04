using System.Collections.Generic;
using UnityEngine;

// 체력과 마나의 실제 저장 방식은 플레이어·몬스터 담당 코드가 결정한다.
public abstract class CardBattleContext : MonoBehaviour
{
    public abstract float Health { get; set; }
    public abstract float MaxHealth { get; }
    public abstract float Block { get; set; }
    public abstract int Mana { get; set; }
    public abstract List<CardTarget> Targets { get; }
    public abstract CardTarget SelectedTarget { get; set; }
    public abstract void EndStage(bool receiveReward);
}
