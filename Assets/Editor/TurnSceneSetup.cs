#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Splines;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using static MapSceneBuilder;

// 현재 지도 씬에 카드 전투 화면을 추가하는 편집기 전용 도구다.
public static class TurnSceneSetup
{
    static void Reference(Object target, string name, Object value)
    {
        var data = new SerializedObject(target);
        var field = data.FindProperty(name);
        if (field == null) throw new System.Exception("Missing field: " + name);
        field.objectReferenceValue = value;
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Tools/Map/Add Card Battle")]
    public static void Build()
    {
        if (Application.isPlaying) throw new System.Exception("Stop Play first.");
        var stage = Object.FindAnyObjectByType<StageManager>();
        var canvas = GameObject.Find("MapCanvas");
        if (stage == null || canvas == null) throw new System.Exception("Open the map scene first.");
        if (stage.turns != null) throw new System.Exception("Battle is already connected.");
        var mapView = Rect("MapView", canvas.transform, 0, 0, 1920, 1080);
        // 기존 지도 오브젝트를 묶는다. 지도 데이터는 MapSystem에 그대로 남는다.
        var children = new System.Collections.Generic.List<Transform>();
        for (int i = 0; i < canvas.transform.childCount; i++)
        {
            Transform child = canvas.transform.GetChild(i);
            if (child != mapView) children.Add(child);
        }
        // 기존 형제 순서를 유지한다. 배경이 마지막이면 지도 전체를 가린다.
        for (int i = 0; i < children.Count; i++) children[i].SetParent(mapView, false);
        var battleView = Rect("BattleView", canvas.transform, 0, 0, 1920, 1080);
        var background = Image("Background", battleView, 0, 0, 1920, 1080, new Color(0.14f, 0.12f, 0.11f));
        background.raycastTarget = true;
        var battle = battleView.gameObject.AddComponent<BattleContext>();
        var database = battleView.gameObject.AddComponent<CardDatabase>();
        var effects = battleView.gameObject.AddComponent<CardEffectResolver>();
        var hand = battleView.gameObject.AddComponent<HandManager>();
        var ui = battleView.gameObject.AddComponent<BattleUI>();
        var turns = stage.gameObject.AddComponent<TurnManager>();
        stage.turns = turns;
        stage.mapView = mapView.gameObject;
        stage.battleView = battleView.gameObject;
        turns.stage = stage;
        turns.hand = hand;
        turns.battle = battle;
        turns.ui = ui;
        hand.turnManager = turns;
        battle.turns = turns;
        effects.context = battle;
        effects.hand = hand;
        effects.database = database;
        ui.turns = turns;
        ui.battle = battle;
        ui.hand = hand;
        ui.database = database;
        Reference(database, "cardDatabaseCsv", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/CardSystem/CSV/CardDatabase.csv"));
        Reference(database, "startingDeckCsv", AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/CardSystem/CSV/StartingDeck.csv"));
        Reference(hand, "cardDatabase", database);
        Reference(hand, "effects", effects);
        Reference(hand, "cardPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CardSystem/Prefabs/Card.prefab"));
        var handArea = Rect("HandArea", battleView, 0, -300, 1400, 350);
        var drawPoint = Rect("DrawPoint", battleView, -850, -400, 10, 10);
        var path = Rect("HandPath", handArea, 0, 0, 1, 1).gameObject.AddComponent<SplineContainer>();
        path.Spline = new Spline(new BezierKnot[] {
            new BezierKnot(new float3(-620, -60, 0)),
            new BezierKnot(new float3(0, 30, 0)),
            new BezierKnot(new float3(620, -60, 0))
        });
        path.Spline.SetTangentMode(TangentMode.AutoSmooth);
        Reference(hand, "handArea", handArea);
        Reference(hand, "drawPoint", drawPoint);
        Reference(hand, "splineContainer", path);
        // 대상 위에 놓거나 빈 전투 공간에 놓아도 기존 CardDrop을 거친다.
        var drop = battleView.gameObject.AddComponent<CardDrop>();
        Reference(drop, "handManager", hand);

        ui.turnLabel = Text("TurnLabel", battleView, "전투 준비", -550, 450, 650, 65, 36);
        ui.turnLabel.color = new Color(1, 0.87f, 0.61f);
        ui.status = Text("PlayerStatus", battleView, "", -470, 365, 800, 90, 27);
        ui.status.color = new Color(0.95f, 0.9f, 0.78f);
        var hint = Text("DragHint", battleView, "카드를 몬스터 또는 전투 공간에 드래그해서 사용하세요", 0, -30, 1200, 50, 25);
        hint.color = new Color(0.8f, 0.7f, 0.55f);
        hint.alignment = TMPro.TextAlignmentOptions.Center;
        ui.endTurnButton = Button("EndTurnButton", battleView, "턴 종료", 720, -365, 270, 90);
        UnityEventTools.AddPersistentListener(ui.endTurnButton.onClick, ui.EndTurn);
        for (int i = 0; i < 3; i++)
        {
            var panel = Image("Monster_" + (i + 1), battleView, -420 + 420 * i, 165, 340, 260, new Color(0.25f, 0.2f, 0.17f));
            panel.raycastTarget = true;
            var enemy = panel.gameObject.AddComponent<BattleMonster>();
            enemy.monsterName = "연습 몬스터 " + (i + 1);
            enemy.battle = battle;
            enemy.effects = effects;
            enemy.spellAttack = i == 2;
            enemy.selection = panel;
            enemy.label = Text("Label", panel.transform, "", 0, 15, 300, 180, 25);
            enemy.label.color = new Color(0.96f, 0.9f, 0.75f);
            var bar = Image("HealthTrack", panel.transform, 0, -100, 300, 14, new Color(0.13f, 0.1f, 0.08f));
            enemy.healthBar = Image("Health", bar.transform, 0, 0, 300, 14, new Color(0.65f, 0.25f, 0.19f));
            enemy.healthBar.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            enemy.healthBar.type = UnityEngine.UI.Image.Type.Filled;
            enemy.healthBar.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
            battle.enemies.Add(enemy);
        }
        // 결과 창은 항상 카드/몬스터보다 위에 놓인다.
        var result = Image("BattleResult", battleView, 0, 0, 1920, 1080, new Color(0, 0, 0, 0.75f));
        result.raycastTarget = true;
        var box = Image("Box", result.transform, 0, 0, 900, 430, new Color(0.92f, 0.85f, 0.68f));
        ui.resultTitle = Text("Title", box.transform, "", 0, 130, 760, 65, 38);
        ui.resultDescription = Text("Description", box.transform, "", 0, 15, 760, 130, 27);
        var confirm = Button("Confirm", box.transform, "지도로 돌아가기", 0, -130, 430, 70);
        ui.resultButtonLabel = confirm.GetComponentInChildren<TMPro.TMP_Text>();
        UnityEventTools.AddPersistentListener(confirm.onClick, ui.ConfirmResult);
        ui.resultPanel = result.gameObject;
        result.gameObject.SetActive(false);
        battleView.gameObject.SetActive(false);
        EditorUtility.SetDirty(stage);
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        AssetDatabase.SaveAssets();
        Debug.Log("Card battle connected to map.");
    }
}
#endif
