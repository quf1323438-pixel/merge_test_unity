using UnityEngine;

// 한 모험 동안 유지되는 재화. 상점 안에 별도의 골드를 만들지 않는다.
public class RunData : MonoBehaviour
{
    [Min(0)] public int startingGold = 120;
    public int Gold { get; private set; }

    void Awake()
    {
        ResetRun();
    }

    public void ResetRun()
    {
        Gold = Mathf.Max(0, startingGold);
    }

    public bool TrySpendGold(int amount)
    {
        if (amount < 0 || Gold < amount) return false;
        Gold -= amount;
        return true;
    }

    public void AddGold(int amount)
    {
        if (amount <= 0) return;
        Gold += Mathf.Min(amount, int.MaxValue - Gold);
    }
}
