#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using static MapSceneBuilder;

// 게임 로직이 아니라 기존 씬에 상점/조우 화면을 구성하는 편집기 도구다.
public static class ServiceSceneSetup
{
    static Sprite Art(string name)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/RoomServices/Art/" + name + ".png");
    }

    static UnityEngine.UI.ScrollRect Scroll(string name, Transform parent, float x, float y, float w, float h, bool horizontal)
    {
        var root = Rect(name, parent, x, y, w, h);
        var scroll = root.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
        scroll.horizontal = horizontal;
        scroll.vertical = !horizontal;
        scroll.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 45;
        var viewport = Image("Viewport", root, 0, 0, w, h, Color.white);
        viewport.raycastTarget = true;
        viewport.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic = false;
        var content = Rect("Content", viewport.transform, 0, 0, w, h);
        content.anchorMin = content.anchorMax = horizontal ? new Vector2(0, 0.5f) : new Vector2(0.5f, 1);
        content.pivot = horizontal ? new Vector2(0, 0.5f) : new Vector2(0.5f, 1);
        scroll.viewport = viewport.rectTransform;
        scroll.content = content;
        return scroll;
    }

    [MenuItem("Tools/Map/Add Shop And Encounters")]
    public static void Build()
    {
        if (Application.isPlaying) throw new System.Exception("Stop Play first.");
        var stage = Object.FindAnyObjectByType<StageManager>();
        if (stage == null || stage.turns == null) throw new System.Exception("Open the connected map/battle scene.");
        if (stage.services != null) throw new System.Exception("Service screens already exist.");
        foreach (string path in System.IO.Directory.GetFiles("Assets/RoomServices/Art", "*.png"))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 2048;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        var canvas = GameObject.Find("MapCanvas");
        var run = stage.gameObject.AddComponent<RunData>();
        var shop = stage.gameObject.AddComponent<Shop>();
        var encounter = stage.gameObject.AddComponent<EncounterController>();
        var upgrades = stage.gameObject.AddComponent<CardUpgradeRules>();
        var ui = stage.gameObject.AddComponent<CardServiceUI>();
        stage.run = run;
        stage.services = ui;
        ui.stage = stage;
        ui.run = run;
        ui.shop = shop;
        ui.encounter = encounter;
        shop.stage = stage;
        shop.run = run;
        shop.hand = stage.turns.hand;
        shop.database = stage.turns.battle.GetComponent<CardDatabase>();
        shop.shopCsv = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/CardSystem/CSV/ShopCards.csv");
        encounter.stage = stage;
        encounter.database = shop.database;
        encounter.upgrades = upgrades;
        var view = Rect("ServiceView", canvas.transform, 0, 0, 1920, 1080);
        ui.view = view.gameObject;
        ui.background = Image("Stage", view, 0, 0, 1920, 1080, Color.white, Art("EncounterStage"));
        ui.background.raycastTarget = true;
        ui.shopBackground = Art("ShopStage");
        ui.encounterBackground = Art("EncounterStage");
        var characters = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/RoomServices/Art/Characters.png");
        var player = Rect("Player", view, -670, -120, 310, 520).gameObject.AddComponent<UnityEngine.UI.RawImage>();
        player.texture = characters;
        player.uvRect = new Rect(0, 0, 0.21f, 1);
        player.raycastTarget = false;
        ui.player = player.gameObject;
        ui.npc = Rect("Npc", view, 610, -80, 550, 620).gameObject.AddComponent<UnityEngine.UI.RawImage>();
        ui.npc.texture = characters;
        ui.npc.raycastTarget = false;
        ui.title = Text("Title", view, "미지와의 조우", -320, 410, 680, 55, 34);
        ui.title.color = new Color(1, 0.88f, 0.62f);
        ui.title.alignment = TMPro.TextAlignmentOptions.Center;
        var boardBorder = Image("ShopBoardBorder", view, -10, 80, 750, 550, new Color(0.64f, 0.43f, 0.18f));
        var board = Image("ShopBoard", boardBorder.transform, 0, 0, 742, 542, new Color(0.19f, 0.1f, 0.07f, 0.97f));
        ui.shopBoard = boardBorder.gameObject;
        var buy = Button("BuyTab", board.transform, "구매", -235, 220, 190, 55);
        var sell = Button("SellTab", board.transform, "판매", -30, 220, 190, 55);
        UnityEventTools.AddPersistentListener(buy.onClick, ui.ShowBuy);
        UnityEventTools.AddPersistentListener(sell.onClick, ui.ShowSell);
        ui.shopScroll = Scroll("ShopCards", board.transform, 0, -15, 710, 350, false);
        var encounterBoard = Rect("EncounterBoard", view, 0, 0, 1150, 900);
        ui.encounterBoard = encounterBoard.gameObject;
        ui.beforeImage = Image("BeforeCard", encounterBoard, -160, 165, 215, 330, Color.white);
        ui.afterImage = Image("AfterCard", encounterBoard, 130, 165, 215, 330, Color.white);
        ui.beforeImage.preserveAspect = ui.afterImage.preserveAspect = true;
        ui.beforeLabel = Text("BeforeLabel", encounterBoard, "", -160, -67.5f, 260, 135, 18);
        ui.afterLabel = Text("AfterLabel", encounterBoard, "", 130, -67.5f, 260, 135, 18);
        ui.beforeLabel.color = ui.afterLabel.color = new Color(1, 0.9f, 0.7f);
        ui.beforeLabel.alignment = ui.afterLabel.alignment = TMPro.TextAlignmentOptions.Top;
        ui.sealPreview = Image("AppliedSeal", ui.afterImage.transform, 60, -65, 70, 70, Color.white);
        ui.sealImages = new Sprite[] { Art("Collapse"), Art("Encore"), Art("Pierce"), Art("Spread"), Art("AdLib"), Art("Foreshadow"), Art("CurtainCall") };
        var seals = Rect("SealOptions", encounterBoard, 0, -170, 1000, 85);
        ui.sealOptions = seals.gameObject;
        string[] sealNames = { "붕괴", "앙코르", "관통", "확산", "애드리브", "복선", "커튼콜" };
        for (int i = 0; i < 7; i++)
        {
            var button = Button("Seal_" + i, seals, sealNames[i], (i - 3) * 130, 0, 120, 75);
            var choice = button.gameObject.AddComponent<ServiceChoiceButton>();
            choice.ui = ui;
            choice.choice = ServiceChoice.Seal;
            choice.index = i + 1;
            Image("SealIcon", button.transform, -37, 0, 40, 40, Color.white, ui.sealImages[i]);
            var label = button.GetComponentInChildren<TMPro.TMP_Text>();
            label.rectTransform.anchoredPosition = new Vector2(20, 0);
            label.rectTransform.sizeDelta = new Vector2(78, 55);
            label.fontSize = 17;
            UnityEventTools.AddPersistentListener(button.onClick, choice.Choose);
        }
        var stats = Rect("UpgradeOptions", encounterBoard, 0, -170, 1060, 70);
        ui.upgradeOptions = stats.gameObject;
        ui.upgradeButtons = new ServiceChoiceButton[7];
        string[] statNames = { "피해 +2", "회복 +2", "방어 +2", "브레이크 +5", "드로우 +1", "비용 -1", "치명타 +5%p" };
        for (int i = 0; i < 7; i++)
        {
            var button = Button("Upgrade_" + i, stats, statNames[i], (i - 3) * 145, 0, 137, 60);
            button.GetComponentInChildren<TMPro.TMP_Text>().fontSize = 19;
            var choice = button.gameObject.AddComponent<ServiceChoiceButton>();
            choice.ui = ui;
            choice.choice = ServiceChoice.Upgrade;
            choice.index = i;
            choice.label = button.GetComponentInChildren<TMPro.TMP_Text>();
            choice.border = button.GetComponent<UnityEngine.UI.Image>();
            ui.upgradeButtons[i] = choice;
            UnityEventTools.AddPersistentListener(button.onClick, choice.Choose);
        }
        ui.encounterScroll = Scroll("OwnedCards", encounterBoard, 0, -340, 1060, 205, true);
        var cardBorder = Image("ServiceCard", null, 0, 0, 207, 320, new Color(0.35f, 0.22f, 0.12f));
        var tile = cardBorder.gameObject.AddComponent<ServiceChoiceButton>();
        tile.choice = ServiceChoice.Card;
        tile.border = cardBorder;
        tile.picture = Image("Picture", cardBorder.transform, 0, 17, 200, 278, Color.white);
        tile.picture.preserveAspect = true;
        tile.label = Text("Info", cardBorder.transform, "", 0, -140, 200, 35, 23);
        tile.label.color = new Color(1, 0.87f, 0.61f);
        tile.label.alignment = TMPro.TextAlignmentOptions.Center;
        var cardButton = cardBorder.gameObject.AddComponent<UnityEngine.UI.Button>();
        cardBorder.raycastTarget = true;
        cardButton.targetGraphic = cardBorder;
        UnityEventTools.AddPersistentListener(cardButton.onClick, tile.Choose);
        var prefab = PrefabUtility.SaveAsPrefabAsset(cardBorder.gameObject, "Assets/RoomServices/ServiceCard.prefab");
        ui.cardButtonPrefab = prefab.GetComponent<ServiceChoiceButton>();
        Object.DestroyImmediate(cardBorder.gameObject);
        ui.message = Text("Message", view, "", 0, -235, 1200, 45, 22);
        ui.message.color = new Color(1, 0.9f, 0.7f);
        ui.message.alignment = TMPro.TextAlignmentOptions.Center;
        ui.actionButton = Button("Apply", view, "선택 효과 적용 (무료)", 180, -475, 440, 65);
        ui.actionLabel = ui.actionButton.GetComponentInChildren<TMPro.TMP_Text>();
        ui.actionLabel.fontSize = 25;
        UnityEventTools.AddPersistentListener(ui.actionButton.onClick, ui.Apply);
        var leave = Button("Leave", view, "지도로 돌아가기", -650, -475, 350, 65);
        UnityEventTools.AddPersistentListener(leave.onClick, ui.Leave);
        ui.serviceGoldLabel = Text("ServiceGold", view, "골드 120", 710, 435, 260, 55, 30);
        ui.serviceGoldLabel.color = new Color(1, 0.85f, 0.45f);
        var goldPanel = Image("RunGold", canvas.transform, 745, 470, 280, 60, new Color(0.22f, 0.14f, 0.09f));
        ui.goldLabel = Text("Gold", goldPanel.transform, "골드 120", 0, 0, 240, 45, 28);
        ui.goldLabel.color = new Color(1, 0.85f, 0.45f);
        view.gameObject.SetActive(false);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Shop, encounters and shared gold connected.");
    }
}
#endif
