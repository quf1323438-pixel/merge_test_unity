using UnityEngine;

public class StageManager : MonoBehaviour
{
    public MapNode map;
    public TurnManager turns;
    public GameObject mapView;
    public GameObject battleView;
    public RunData run;
    public CardServiceUI services;
    public RoomNode CurrentRoom { get; private set; }
    public bool RunCompleted { get; private set; }

    public void ResetStage()
    {
        CurrentRoom = null;
        RunCompleted = false;
    }

    public void EnterRoom(RoomNode room)
    {
        if (CurrentRoom != null || RunCompleted || !map.CanSelectRoom(room)) return;
        CurrentRoom = room;
        map.currentRoom = room;
        map.RefreshNodes();
        if (turns != null && (room.type == RoomType.Battle || room.type == RoomType.Boss))
        {
            mapView.SetActive(false);
            battleView.SetActive(true);
            // 보스 판정이 필요한 카드가 있으므로 전투 준비 전에 설정한다.
            for (int i = 0; i < turns.battle.enemies.Count; i++)
            {
                BattleMonster enemy = turns.battle.enemies[i] as BattleMonster;
                if (enemy != null) enemy.boss = room.type == RoomType.Boss;
            }
            turns.StartBattle();
        }
        else if (services != null && (room.type == RoomType.Shop || room.type == RoomType.Encounter))
        {
            mapView.SetActive(false);
            services.Open(room);
        }
        Debug.Log("방 입장: " + room.type + " / " + (room.floor + 1) + "층");
    }

    public void ReturnFromService()
    {
        if (services == null || CurrentRoom == null) return;
        if (CurrentRoom.type != RoomType.Shop && CurrentRoom.type != RoomType.Encounter) return;
        services.Close();
        mapView.SetActive(true);
        CompleteRoom();
    }

    public void ReturnFromBattle()
    {
        battleView.SetActive(false);
        mapView.SetActive(true);
        CompleteRoom();
    }

    public void StartNewRun(CharacterClass job)
    {
        turns.CancelBattle();
        if (run != null) run.ResetRun();
        if (services != null) services.Close();
        turns.battle.ResetPlayer();
        turns.hand.PrepareDeck(job);
        ResetStage();
        battleView.SetActive(false);
        mapView.SetActive(true);
        map.GenerateMap();
    }

    public void CompleteRoom()
    {
        if (CurrentRoom == null) return;
        CurrentRoom.visited = true;
        if (CurrentRoom.type == RoomType.Boss) RunCompleted = true;
        CurrentRoom = null;
        map.RefreshNodes();
    }
}

// 기존 세 종류의 번호는 유지하고 보스만 뒤에 추가한다.
public enum RoomType { Battle, Shop, Encounter, Boss }
