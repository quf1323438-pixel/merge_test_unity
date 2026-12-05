#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

// 편집기에서 지도 씬을 구성하는 도구. 게임 실행 중에는 사용하지 않는다.
public static class MapSceneBuilder
{
    static TMP_FontAsset font;
    static Color ink = new Color(0.4f, 0.22f, 0.1f);

    public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
    {
        RectTransform rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    public static UnityEngine.UI.Image Image(string name, Transform parent, float x, float y, float w, float h, Color color, Sprite sprite = null)
    {
        var image = Rect(name, parent, x, y, w, h).gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string text, float x, float y, float w, float h, float size)
    {
        var label = Rect(name, parent, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        if (font == null) font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Figma/Fonts/KoreanFallbackFull.asset");
        label.font = font;
        label.text = text;
        label.fontSize = size;
        label.color = ink;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        return label;
    }

    public static UnityEngine.UI.Button Button(string name, Transform parent, string label, float x, float y, float w, float h)
    {
        var border = Image(name, parent, x, y, w, h, new Color(0.65f, 0.47f, 0.22f));
        var inner = Image("Fill", border.transform, 0, 0, w - 4, h - 4, new Color(0.43f, 0.14f, 0.14f));
        inner.raycastTarget = true;
        var button = border.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.targetGraphic = inner;
        var title = Text("Label", border.transform, label, 0, 0, w - 24, h - 12, 28);
        title.alignment = TextAlignmentOptions.Center;
        title.color = new Color(1f, 0.87f, 0.61f);
        return button;
    }

    [MenuItem("Tools/Map/Rebuild Map Scene")]
    public static void Build()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Stop Play mode first.");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Figma/Fonts/KoreanFallbackFull.asset");
        Sprite paper = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Figma/ServerRenderedImages/15_596.png");
        Sprite battle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Figma/ImageFills/7317b3e895be33da2871b855ac039b1e3fe6ec97.png");
        Sprite shop = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Figma/ImageFills/c047006125869f519a2ca66c5fc804340b710824.png");
        Sprite encounter = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Figma/ImageFills/1e0344e4ec5d119f7ab5dc5702badb8bb544dff2.png");
        if (font == null || paper == null || battle == null || shop == null || encounter == null)
            throw new System.InvalidOperationException("Required map art or font is missing.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
        camera.tag = "MainCamera";
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.18f, 0.15f, 0.13f);
        camera.orthographic = true;
        var canvas = new GameObject("MapCanvas", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.Expand;
        var background = Image("Background", canvas.transform, 0, 0, 1920, 1080, new Color(0.18f, 0.15f, 0.13f));
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.anchorMax = Vector2.one;
        background.rectTransform.sizeDelta = Vector2.zero;
        var parchment = Image("Parchment", canvas.transform, -270, 0, 1250, 1040, Color.white, paper);
        Text("ActTitle", parchment.transform, "제1막", -435, 420, 180, 60, 44).fontStyle = FontStyles.Bold;
        Text("ScrollHint", parchment.transform, "휠 또는 드래그로 지도 이동", 255, 420, 370, 40, 21);
        var scrollRoot = Rect("MapScroll", parchment.transform, 0, -25, 1090, 790);
        var scroll = scrollRoot.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 55f;
        var viewport = Image("Viewport", scrollRoot, 0, 0, 1090, 790, Color.white);
        viewport.raycastTarget = true;
        viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
        var content = Rect("Content", viewport.transform, 0, 0, 1050, 3160);
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0f);
        content.pivot = new Vector2(0.5f, 0f);
        scroll.viewport = viewport.rectTransform;
        scroll.content = content;
        Text("MapHint", parchment.transform, "진하게 표시된 방을 선택하세요", -230, -450, 600, 40, 23);

        var legendBorder = Image("LegendBorder", canvas.transform, 625, 70, 445, 625, new Color(0.65f, 0.53f, 0.35f));
        var legend = Image("Legend", legendBorder.transform, 0, 0, 441, 621, new Color(0.86f, 0.85f, 0.78f));
        Text("Title", legend.transform, "무대감독의 메모", 0, 250, 380, 60, 32).fontStyle = FontStyles.Bold;
        Image("Divider", legend.transform, 0, 207, 380, 2, new Color(0.65f, 0.53f, 0.35f));
        string[] names = { "전투", "상점", "미지와의 조우" };
        string[] descriptions = { "무대 위의 적과 전투", "상인과 카드 거래", "낯선 인물과의 만남" };
        Sprite[] icons = { battle, shop, encounter };
        for (int i = 0; i < 3; i++)
        {
            float y = 125 - i * 155;
            var icon = Image("LegendIcon", legend.transform, -125, y, 105, 110, Color.white, icons[i]);
            icon.preserveAspect = true;
            Text("Name", legend.transform, names[i], 72, y + 18, 225, 45, 28).fontStyle = FontStyles.Bold;
            Text("Description", legend.transform, descriptions[i], 72, y - 25, 225, 45, 20);
        }
        var deck = Button("DeckButton", canvas.transform, "덱 관리\n<size=23>카드 · 무대 소품</size>\n<size=18>카드 제외 최대 5장</size>", 625, -375, 445, 170);

        var system = new GameObject("MapSystem");
        var map = system.AddComponent<MapNode>();
        var stage = system.AddComponent<StageManager>();
        map.stageManager = stage;
        stage.map = map;
        map.mapParent = content;
        map.scrollRect = scroll;
        map.battleIcon = battle;
        map.shopIcon = shop;
        map.encounterIcon = encounter;
        // 공통 방 프리팹. 아이콘만 방 종류에 맞게 바뀐다.
        var roomRoot = Rect("MapRoom", null, 0, 0, 100, 110);
        roomRoot.anchorMin = roomRoot.anchorMax = new Vector2(0.5f, 0);
        var room = roomRoot.gameObject.AddComponent<RoomNode>();
        room.icon = Image("Icon", roomRoot, 0, 0, 100, 100, Color.white, battle);
        room.icon.preserveAspect = true;
        room.icon.raycastTarget = true;
        room.floorLabel = Text("Floor", roomRoot, "1층", 0, -66, 100, 30, 18);
        room.floorLabel.alignment = TextAlignmentOptions.Center;
        var marker = Rect("CurrentMarker", roomRoot, 0, 0, 150, 150);
        for (int i = 0; i < 40; i++)
        {
            float angle = i * Mathf.PI * 2f / 40;
            Image("RingDot", marker, Mathf.Cos(angle) * 68, Mathf.Sin(angle) * 68, 3, 3, new Color(0.71f, 0.44f, 0.13f));
        }
        Text("CurrentLabel", marker, "현재 위치", 120, 0, 110, 35, 19);
        room.currentMarker = marker.gameObject;
        marker.gameObject.SetActive(false);
        System.IO.Directory.CreateDirectory("Assets/Prefabs/Map");
        var prefab = PrefabUtility.SaveAsPrefabAsset(roomRoot.gameObject, "Assets/Prefabs/Map/MapRoom.prefab");
        Object.DestroyImmediate(roomRoot.gameObject);
        map.roomPrefab = prefab.GetComponent<RoomNode>();

        var test = system.AddComponent<MapTestController>();
        test.stage = stage;
        var overlay = Image("RoomTestOverlay", canvas.transform, 0, 0, 1920, 1080, new Color(0, 0, 0, 0.65f));
        overlay.raycastTarget = true;
        overlay.rectTransform.anchorMin = Vector2.zero;
        overlay.rectTransform.anchorMax = Vector2.one;
        overlay.rectTransform.sizeDelta = Vector2.zero;
        var modal = Image("Panel", overlay.transform, 0, 0, 850, 440, new Color(0.92f, 0.85f, 0.68f));
        test.title = Text("Title", modal.transform, "방 테스트", 0, 135, 730, 65, 36);
        test.description = Text("Description", modal.transform, "", 0, 20, 730, 150, 25);
        var confirm = Button("Confirm", modal.transform, "방 완료 (테스트)", 0, -135, 370, 65);
        test.buttonLabel = confirm.GetComponentInChildren<TMP_Text>();
        UnityEventTools.AddPersistentListener(confirm.onClick, test.Confirm);
        UnityEventTools.AddPersistentListener(deck.onClick, test.ShowDeckNotice);
        test.panel = overlay.gameObject;
        overlay.gameObject.SetActive(false);
        var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        map.GenerateMap();
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), "Assets/Scenes/Test.unity");
        AssetDatabase.SaveAssets();
        Debug.Log("Map scene rebuilt and saved.");
    }
}
#endif
