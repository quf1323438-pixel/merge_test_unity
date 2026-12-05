using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class RoomNode : MonoBehaviour, IPointerClickHandler
{
    public RoomType type;
    public int floor;
    public int column;
    public bool visited;
    public List<RoomNode> nextRooms = new List<RoomNode>();
    public UnityEngine.UI.Image icon;
    public GameObject currentMarker;
    public TMPro.TMP_Text floorLabel;
    public MapNode map;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            map.SelectRoom(this);
    }

    public void RefreshVisual()
    {
        bool current = map.currentRoom == this || (map.currentRoom == null && floor == 0);
        bool available = map.CanSelectRoom(this);
        currentMarker.SetActive(current);
        // 아직 갈 수 없는 방은 연하게, 다음에 갈 수 있는 방은 진하게 표시한다.
        float alpha = 0.5f;
        if (visited) alpha = 0.65f;
        if (current || available) alpha = 1f;
        icon.color = new Color(1f, 1f, 1f, alpha);
        floorLabel.text = type == RoomType.Boss ? "보스" : (floor + 1) + "층";
        floorLabel.color = new Color(0.4f, 0.22f, 0.1f, alpha);
    }
}
