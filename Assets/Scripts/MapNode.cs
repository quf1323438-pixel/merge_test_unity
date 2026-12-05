using System.Collections.Generic;
using UnityEngine;

public class MapNode : MonoBehaviour
{
    public RoomNode roomPrefab;
    public RectTransform mapParent;
    public UnityEngine.UI.ScrollRect scrollRect;
    public StageManager stageManager;
    public Sprite battleIcon;
    public Sprite shopIcon;
    public Sprite encounterIcon;
    public bool generateOnStart = true;
    public float spacingX = 135f;
    public float spacingY = 190f;
    public Color lineColor = new Color(0.48f, 0.29f, 0.15f, 0.65f);
    public List<RoomNode> rooms = new List<RoomNode>();
    public RoomNode currentRoom;

    void Start()
    {
        if (generateOnStart) GenerateMap();
    }

    // 이전 버튼에서 사용하던 메서드 이름도 남겨둔다.
    public void OnClicked()
    {
        if (stageManager.CurrentRoom == null) GenerateMap();
    }

    public void GenerateMap()
    {
        if (stageManager.CurrentRoom != null) return;
        for (int i = mapParent.childCount - 1; i >= 0; i--)
        {
            GameObject child = mapParent.GetChild(i).gameObject;
            child.SetActive(false);
            if (Application.isPlaying) Destroy(child);
            else DestroyImmediate(child);
        }
        rooms.Clear();
        currentRoom = null;
        stageManager.ResetStage();
        mapParent.sizeDelta = new Vector2(1050f, 16 * spacingY + 120f);

        RoomNode[,] grid = new RoomNode[15, 7];
        // 네 개의 길이 같은 시작 방에서 출발한다. 겹치는 방은 재사용한다.
        for (int path = 0; path < 4; path++)
        {
            int column = 3;
            RoomNode previous = null;
            for (int floor = 0; floor < 15; floor++)
            {
                if (grid[floor, column] == null)
                {
                    RoomType type = (RoomType)Random.Range(0, 3);
                    if (floor == 0) type = RoomType.Battle;
                    grid[floor, column] = CreateRoom(floor, column, type);
                }
                RoomNode room = grid[floor, column];
                if (previous != null && !previous.nextRooms.Contains(room))
                    previous.nextRooms.Add(room);
                previous = room;
                // 이웃 방의 기존 길과 X자로 교차하지 않게 다음 칸을 고른다.
                int min = column == 0 ? 0 : -1;
                int max = column == 6 ? 1 : 2;
                if (column > 0 && grid[floor, column - 1] != null)
                {
                    foreach (RoomNode next in grid[floor, column - 1].nextRooms)
                        if (next.column == column) min = 0;
                }
                if (column < 6 && grid[floor, column + 1] != null)
                {
                    foreach (RoomNode next in grid[floor, column + 1].nextRooms)
                        if (next.column == column) max = 1;
                }
                column += Random.Range(min, max);
            }
        }
        RoomNode boss = CreateRoom(15, 3, RoomType.Boss);
        for (int column = 0; column < 7; column++)
        {
            if (grid[14, column] != null) grid[14, column].nextRooms.Add(boss);
        }
        for (int i = 0; i < rooms.Count; i++)
        {
            for (int j = 0; j < rooms[i].nextRooms.Count; j++)
                DrawLine(rooms[i], rooms[i].nextRooms[j]);
        }
        RefreshNodes();
        Canvas.ForceUpdateCanvases();
        scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = 0f;
    }

    RoomNode CreateRoom(int floor, int column, RoomType type)
    {
        RoomNode room = Instantiate(roomPrefab, mapParent);
        room.name = "Room_" + floor + "_" + column + "_" + type;
        room.map = this;
        room.floor = floor;
        room.column = column;
        room.type = type;
        room.nextRooms.Clear();
        room.visited = false;
        room.icon.sprite = battleIcon;
        if (type == RoomType.Shop) room.icon.sprite = shopIcon;
        if (type == RoomType.Encounter) room.icon.sprite = encounterIcon;
        RectTransform rect = (RectTransform)room.transform;
        rect.anchoredPosition = new Vector2((column - 3) * spacingX, 120f + floor * spacingY);
        if (type == RoomType.Boss) rect.localScale = Vector3.one * 1.2f;
        rooms.Add(room);
        return room;
    }

    public bool CanSelectRoom(RoomNode room)
    {
        if (room == null || room.map != this || room.visited) return false;
        if (stageManager.CurrentRoom != null || stageManager.RunCompleted) return false;
        if (currentRoom == null) return room.floor == 0;
        return currentRoom.nextRooms.Contains(room);
    }

    public void SelectRoom(RoomNode room)
    {
        if (CanSelectRoom(room)) stageManager.EnterRoom(room);
    }

    public void RefreshNodes()
    {
        for (int i = 0; i < rooms.Count; i++) rooms[i].RefreshVisual();
    }

    void DrawLine(RoomNode from, RoomNode to)
    {
        Vector2 a = ((RectTransform)from.transform).anchoredPosition;
        Vector2 b = ((RectTransform)to.transform).anchoredPosition;
        Vector2 direction = (b - a).normalized;
        float length = Vector2.Distance(a, b);
        // 아이콘과 겹치지 않는 구간에만 점선을 그린다.
        for (float distance = 65f; distance < length - 65f; distance += 18f)
        {
            GameObject dot = new GameObject("PathDot", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            dot.transform.SetParent(mapParent, false);
            RectTransform rect = (RectTransform)dot.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
            rect.anchoredPosition = a + direction * distance;
            rect.sizeDelta = new Vector2(7f, 3f);
            rect.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            UnityEngine.UI.Image image = dot.GetComponent<UnityEngine.UI.Image>();
            image.color = lineColor;
            image.raycastTarget = false;
            rect.SetAsFirstSibling();
        }
    }
}
