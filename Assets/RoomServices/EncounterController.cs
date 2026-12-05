using UnityEngine;

public enum EncounterType { TicketInspector, Printer }

// 조우 한 번에 NPC 한 명, 카드 한 장, 효과 한 번만 적용한다.
public class EncounterController : MonoBehaviour
{
    public StageManager stage;
    public CardDatabase database;
    public CardUpgradeRules upgrades;
    public EncounterType Npc { get; private set; }
    public bool Completed { get; private set; }
    private RoomNode room;

    public void Enter(RoomNode newRoom)
    {
        if (room == newRoom) return;
        room = newRoom;
        Npc = (EncounterType)Random.Range(0, 2);
        Completed = false;
    }

    bool CanApply(CardDefinition card, out string reason)
    {
        reason = "";
        if (room == null || stage.CurrentRoom != room || room.type != RoomType.Encounter) reason = "조우 방에 입장해주세요.";
        else if (Completed) reason = "이번 조우는 이미 적용했습니다.";
        else if (card == null || !database.CurrentDeck.GetOwnedCards().Contains(card)) reason = "소유 카드 한 장을 선택해주세요.";
        return reason.Length == 0;
    }

    public bool TrySeal(CardDefinition card, CardSeal seal, out string reason)
    {
        if (!CanApply(card, out reason)) return false;
        if (Npc != EncounterType.TicketInspector) { reason = "검표원에게만 인장을 받을 수 있습니다."; return false; }
        if (!card.TryAttachSeal(seal)) { reason = "카드 한 장에는 인장 하나만 가능합니다."; return false; }
        Completed = true;
        return true;
    }

    public bool TryUpgrade(CardDefinition card, CardUpgradeStat stat, out string reason)
    {
        if (!CanApply(card, out reason)) return false;
        if (Npc != EncounterType.Printer) { reason = "인쇄공에게만 강화를 받을 수 있습니다."; return false; }
        if (!upgrades.TryUpgrade(card, stat)) { reason = "이 카드에서 강화할 수 없는 항목입니다."; return false; }
        Completed = true;
        return true;
    }
}
