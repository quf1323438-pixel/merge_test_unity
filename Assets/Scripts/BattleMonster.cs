using UnityEngine;
using UnityEngine.EventSystems;

// 실제 몬스터 아트/행동이 연결되기 전 사용하는 간단한 전투용 몬스터다.
// 기존 DummyMonster와 달리 죽어도 자동 부활하지 않는다.
public class BattleMonster : CardTarget, IPointerClickHandler
{
    public BattleContext battle;
    public CardEffectResolver effects;
    public string monsterName = "연습 몬스터";
    public float maxHealth = 100f;
    public float health = 100f;
    public float block;
    public float damage = 6f;
    public bool spellAttack;
    public bool boss;
    public TMPro.TMP_Text label;
    public UnityEngine.UI.Image healthBar;
    public UnityEngine.UI.Image selection;

    public override float Health { get { return health; } }
    public override float MaxHealth { get { return maxHealth; } }
    public override float Block { get { return block; } }
    public override bool IsBoss { get { return boss; } }

    public override bool TakeDamage(float amount, bool ignoreBlock = false)
    {
        if (health <= 0 || amount <= 0) return false;
        if (!ignoreBlock)
        {
            float blocked = Mathf.Min(block, amount);
            block -= blocked;
            amount -= blocked;
        }
        health = Mathf.Max(0, health - amount);
        return health <= 0;
    }

    public void ResetMonster()
    {
        health = maxHealth;
        block = 0;
        ClearCardState();
    }

    public void Act()
    {
        // 지속 피해, 행동 불가, 함정, 반사 등은 기존 효과 계산을 그대로 사용한다.
        effects.ResolveEnemyAction(this, damage, spellAttack);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && IsAvailable())
            battle.SelectedTarget = this;
    }

    void Update()
    {
        if (label != null)
        {
            string action = spellAttack ? "주문" : "공격";
            label.text = monsterName + "\n체력 " + health.ToString("0.#") + "/" + maxHealth +
                "   방어 " + block + "\n" + action + " " + damage +
                "\n브레이크 " + breakGauge + "  화상 " + burnTurns + "  중독 " + poisonTurns;
            if (health <= 0) label.text = monsterName + "\n쓰러짐";
        }
        if (healthBar != null) healthBar.fillAmount = health / maxHealth;
        if (selection != null)
            selection.color = battle.SelectedTarget == this && IsAvailable()
                ? new Color(0.65f, 0.47f, 0.22f) : new Color(0.25f, 0.2f, 0.17f);
    }
}
