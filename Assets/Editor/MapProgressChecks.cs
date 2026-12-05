#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;

// Play 상태에서 Tools > Map > Check Progress로 다시 실행할 수 있다.
public static class MapProgressChecks
{
    static void Check(bool condition, string message)
    {
        if (!condition) throw new System.Exception("Map check failed: " + message);
    }

    [MenuItem("Tools/Map/Check Progress (Play Mode)")]
    public static void Run()
    {
        Check(Application.isPlaying, "Play 상태에서 실행하세요.");
        MapNode map = Object.FindAnyObjectByType<MapNode>();
        StageManager stage = map.stageManager;
        Check(stage.CurrentRoom == null, "입장한 방을 먼저 완료하세요.");
        TurnManager savedTurns = stage.turns;
        CardServiceUI savedServices = stage.services;
        Check(savedTurns == null || !savedTurns.IsBattleRunning, "전투가 끝난 뒤 실행하세요.");
        // 지도 검사에서는 실제 전투 화면을 열지 않는다.
        stage.turns = null;
        stage.services = null;
        try
        {
        for (int run = 0; run < 3; run++)
        {
            map.GenerateMap();
            RoomNode room = map.rooms[0];
            Check(room.floor == 0, "시작 방");
            int available = 0;
            foreach (RoomNode node in map.rooms)
            {
                if (map.CanSelectRoom(node)) available++;
                foreach (RoomNode next in node.nextRooms)
                    Check(next.floor == node.floor + 1, "다음 층만 연결");
            }
            Check(available == 1, "첫 방만 선택 가능");
            // 마지막 보스까지 실제 선택/완료 경로를 따라간다.
            for (int floor = 0; floor < 16; floor++)
            {
                Check(map.CanSelectRoom(room), "연결된 방 선택");
                map.SelectRoom(room);
                Check(stage.CurrentRoom == room, "입장 성공");
                foreach (RoomNode node in map.rooms)
                    Check(!map.CanSelectRoom(node), "방 진행 중 중복 입장 차단");
                stage.CompleteRoom();
                Check(room.visited, "완료 기록");
                Check(!map.CanSelectRoom(room), "완료 방 재입장 차단");
                stage.CompleteRoom(); // 중복 완료도 안전해야 한다.
                if (floor < 15)
                {
                    foreach (RoomNode node in map.rooms)
                        Check(map.CanSelectRoom(node) == room.nextRooms.Contains(node), "연결된 다음 방만 활성화");
                    Check(room.nextRooms.Count > 0, "막다른 길 없음");
                    room = room.nextRooms[0];
                }
            }
            Check(stage.RunCompleted, "보스 완료");
            foreach (RoomNode node in map.rooms)
                Check(!map.CanSelectRoom(node), "클리어 뒤 이동 차단");
        }
        map.GenerateMap();
        Debug.Log("PASS: 지도 3회 생성, 48개 방 진행, 입장 제한, 중복 완료, 보스 완료.");
        }
        finally
        {
            stage.turns = savedTurns;
            stage.services = savedServices;
        }
    }
}
#endif
