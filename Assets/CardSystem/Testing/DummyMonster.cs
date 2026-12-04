using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 테스트 전용. 실제 몬스터를 연결할 때 이 컴포넌트와 오브젝트를 제거한다.
public class DummyMonster : CardTarget, IPointerClickHandler
{
    public DummyBattleContext battle;
    public Text label;
    public Image healthBar;
    public Image selection;
    public bool spellAttack;
    public float health = 100;
    public float block;

    public override float Health { get { return health; } }
    public override float MaxHealth { get { return 100; } }
    public override float Block { get { return block; } }

    public override bool TakeDamage(float damage, bool ignoreBlock = false)
    {
        if (health <= 0 || damage <= 0) return false;
        if (!ignoreBlock)
        {
            float blocked = Mathf.Min(block, damage);
            block -= blocked;
            damage -= blocked;
        }
        health = Mathf.Max(0, health - damage);
        Debug.Log(name + " 피해 " + damage + " / 남은 체력 " + health);
        if (health > 0) return false;
        StartCoroutine(ResetAfterDeath());
        return true;
    }

    private IEnumerator ResetAfterDeath()
    {
        // 같은 카드의 연속 타격이 죽은 적을 다시 때리지 않도록 다음 프레임에 복구한다.
        yield return null;
        ResetDummy();
    }

    public void ResetDummy()
    {
        StopAllCoroutines();
        health = 100;
        block = 0;
        ClearCardState();
        if (battle != null && battle.effects != null && battle.effects.prey == this)
            battle.effects.prey = null;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) battle.SelectedTarget = this;
    }

    private void Update()
    {
        if (label != null)
            label.text = name + "\nHP " + health.ToString("0.#") + "/100   Block " + block +
                "\nBreak " + breakGauge + "  Burn " + burnTurns + "  Poison " + poisonTurns +
                "\nStun " + stunTurns + "  Silence " + silenceTurns + "  Outside " + outsideTurns +
                "\n" + (spellAttack ? "Spell" : "Attack") + " 6   Trap: " + trap;
        if (healthBar != null) healthBar.fillAmount = health / 100f;
        if (selection != null)
            selection.color = battle.SelectedTarget == this ? new Color(0.3f, 0.62f, 0.45f) : new Color(0.2f, 0.25f, 0.32f);
    }
}
