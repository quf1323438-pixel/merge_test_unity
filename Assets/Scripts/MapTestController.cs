using UnityEngine;

// 방 진행 확인용 임시 UI. 실제 전투 / 상점 / 조우가 연결되면 제거한다.
public class MapTestController : MonoBehaviour
{
    public StageManager stage;
    public GameObject panel;
    public TMPro.TMP_Text title;
    public TMPro.TMP_Text description;
    public TMPro.TMP_Text buttonLabel;
    RoomNode displayedRoom;

    void Update()
    {
        if (stage.services != null) return;
        if (stage.turns != null && stage.CurrentRoom != null &&
            (stage.CurrentRoom.type == RoomType.Battle || stage.CurrentRoom.type == RoomType.Boss)) return;
        if (stage.CurrentRoom != null && stage.CurrentRoom != displayedRoom)
        {
            displayedRoom = stage.CurrentRoom;
            string roomName = "전투";
            if (displayedRoom.type == RoomType.Shop) roomName = "상점";
            if (displayedRoom.type == RoomType.Encounter) roomName = "미지와의 조우";
            if (displayedRoom.type == RoomType.Boss) roomName = "보스 전투";
            title.text = roomName + " · " + (displayedRoom.floor + 1) + "층";
            description.text = "지도 진행 테스트 화면입니다.\n방을 완료하면 연결된 다음 경로가 열립니다.\n실제 방 기능은 다음 구현 단계에서 연결합니다.";
            buttonLabel.text = "방 완료 (테스트)";
            panel.SetActive(true);
        }
    }

    public void Confirm()
    {
        bool wasRoom = stage.CurrentRoom != null;
        if (wasRoom)
        {
            stage.CompleteRoom();
            displayedRoom = null;
            if (stage.RunCompleted)
            {
                title.text = "제1막 완료";
                description.text = "보스까지 지도 경로 진행을 완료했습니다.";
                buttonLabel.text = "확인";
                return;
            }
        }
        panel.SetActive(false);
    }

    public void ShowDeckNotice()
    {
        if (stage.CurrentRoom != null) return;
        title.text = "덱 관리";
        description.text = "덱 관리 화면은 다음 구현 단계에서 연결합니다.\n보유 카드와 무대 소품을 표시할 예정입니다.";
        buttonLabel.text = "확인";
        panel.SetActive(true);
    }
}
