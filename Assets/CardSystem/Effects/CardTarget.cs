using UnityEngine;

// 실제 몬스터 담당자는 이 클래스를 상속해 자신의 체력 처리에 연결한다.
public abstract class CardTarget : MonoBehaviour
{
    public abstract float Health { get; }
    public abstract float MaxHealth { get; }
    public abstract float Block { get; }
    public virtual bool IsBoss { get { return false; } }
    public abstract bool TakeDamage(float damage, bool ignoreBlock = false);

    public float breakGauge;
    public int burnTurns;
    public int poisonTurns;
    public int stunTurns;
    public int silenceTurns;
    public int weaponBrokenTurns;
    public int outsideTurns; // 임시 퇴출 용도 (극장 밖으로 나가)
    public bool trap;
    public bool explosiveTrap;

    public bool IsAvailable() //몬스터 선택이 가능한가 검사 메서드
    {
        return Health > 0 && outsideTurns == 0;
    }

    public void AddBreak(float amount) //브레이크 게이즈 부여
    {
        breakGauge = Mathf.Min(100f, breakGauge + amount);
    }

    public void ClearCardState() //몬스터의 모든 상태 초기화 
    {
        breakGauge = 0;
        burnTurns = poisonTurns = stunTurns = silenceTurns = 0;
        weaponBrokenTurns = outsideTurns = 0;
        trap = explosiveTrap = false;
    }
}
