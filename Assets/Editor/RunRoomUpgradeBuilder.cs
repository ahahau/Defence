using Code.UI;
using Code.UI.Run;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 던전 FTL 시연 런의 방 강화 창(uGUI, 장부형, 2026-12-02 사용자 목업 "다") 프리팹을 만들고 DungeonRun 씬에 놓아
/// <see cref="RunSessionController"/>와 ESC 라우터에 잇는다. 구역 지도(50) 위, 팝업(100) 아래 캔버스(60).
/// Unity CLI: <c>RunRoomUpgradeBuilder.BuildAll()</c>.
///
/// 카드 760×620: 제목·금화, 방 줄 여덟(이름·레벨 버튼 + 효과·값 글), 아래에 안내 줄과 닫기·올리기.
/// 줄 수는 2구역(올릴 방 여섯)보다 넉넉하게 둔다.
/// </summary>
public static class RunRoomUpgradeBuilder
{
    public const string PrefabPath = "Assets/03.Prefabs/UI/Run/RunRoomUpgrade.prefab";
    private const string ScenePath = "Assets/00.Scenes/DungeonRun.unity";
    private const int SortingOrder = 60;
    private const float CardWidth = 760f;
    private const float CardHeight = 620f;
    private const float Pad = 28f;
    private const float RowsTop = 84f;
    private const int Rows = 8;
    private const float RowHeight = 46f;
    private const float RowGap = 8f;
    private const float NameWidth = 300f;
    private const float FooterGap = 18f;
    private const float ButtonHeight = 48f;

    [MenuItem("Tools/Dungeon Keeper/Build Run Room Upgrade")]
    public static void BuildAll()
    {
        BuildPrefab();
        Place();
    }

    public static void BuildPrefab()
    {
        var rootObject = UiKit.Canvas("RunRoomUpgrade", SortingOrder);
        var view = rootObject.AddComponent<RunRoomUpgradeView>();

        var panel = UiKit.Fill(UiKit.Rect("Root", rootObject.transform));
        UiKit.Image(panel, null, HudPalette.Scrim, true);

        var card = UiKit.Place(UiKit.Rect("Card", panel), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardWidth, CardHeight));
        UiKit.Panel(card, HudPalette.Surface, HudPalette.Border, true);

        float inner = CardWidth - Pad * 2f;
        Label(card, "Title", "방 강화", 24f, HudPalette.Accent, Pad, 20f, 300f, 36f, true);
        var gold = Label(card, "Gold", string.Empty, 17f, HudPalette.AccentSoft, 0f, 24f, 300f, 30f, false, true, TextAlignmentOptions.MidlineRight);
        UiKit.TopRight(gold.rectTransform, Pad, 24f, 300f, 30f);
        Divider(card, Pad, 68f, inner);

        var rows = new Object[Rows];
        var details = new Object[Rows];
        for (int i = 0; i < Rows; i++)
        {
            float y = RowsTop + i * (RowHeight + RowGap);
            var rt = UiKit.TopLeft(UiKit.Rect($"Row{i}", card), Pad, y, inner, RowHeight);
            var row = UiKit.Button(rt, string.Empty, UiKit.ButtonKind.Secondary, 17f);
            // 이름·레벨은 왼쪽, 효과·값은 오른쪽 글이다.
            UiKit.Place(row.Label.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(NameWidth, 0f));
            row.Label.alignment = TextAlignmentOptions.MidlineLeft;
            var detail = UiKit.Text("Detail", rt, string.Empty, 15f, HudPalette.TextBody, TextAlignmentOptions.MidlineRight, false, true);
            UiKit.Place(detail.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(inner - NameWidth - 48f, 0f));
            rows[i] = row;
            details[i] = detail;
        }

        float footerTop = RowsTop + Rows * (RowHeight + RowGap) - RowGap + FooterGap;
        var footer = Label(card, "Footer", string.Empty, 16f, HudPalette.TextBody, Pad, footerTop, inner - 440f, ButtonHeight);
        var upgradeRect = UiKit.TopRight(UiKit.Rect("Upgrade", card), Pad, footerTop, 280f, ButtonHeight);
        var upgrade = UiKit.Button(upgradeRect, "올리기", UiKit.ButtonKind.Primary, 17f);
        var closeRect = UiKit.TopRight(UiKit.Rect("Close", card), Pad + 296f, footerTop, 130f, ButtonHeight);
        var close = UiKit.Button(closeRect, "닫기", UiKit.ButtonKind.Secondary, 16f);

        UiKit.Wire(view, "root", panel.gameObject);
        UiKit.Wire(view, "gold", gold);
        UiKit.WireArray(view, "rows", rows);
        UiKit.WireArray(view, "details", details);
        UiKit.Wire(view, "footer", footer);
        UiKit.Wire(view, "closeButton", close);
        UiKit.Wire(view, "upgradeButton", upgrade);
        panel.gameObject.SetActive(false);

        UiKit.EnsureFolder("Assets/03.Prefabs/UI/Run");
        UiKit.ApplyButtonFaces(rootObject);
        PrefabUtility.SaveAsPrefabAsset(rootObject, PrefabPath, out var saved);
        Object.DestroyImmediate(rootObject);
        if (!saved)
            Debug.LogError($"{nameof(RunRoomUpgradeBuilder)}: {PrefabPath} 저장 실패");
    }

    /// <summary>DungeonRun에 놓고 세션 컨트롤러·ESC 라우터에 잇는다. 이 프리팹으로 만든 옛 인스턴스만 지운다.</summary>
    public static void Place()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        foreach (var existing in Object.FindObjectsByType<RunRoomUpgradeView>(FindObjectsInactive.Include))
        {
            var instanceRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(existing.gameObject);
            if (instanceRoot != null && PrefabUtility.GetCorrespondingObjectFromSource(instanceRoot) == prefab)
                Object.DestroyImmediate(instanceRoot);
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        var session = Object.FindAnyObjectByType<RunSessionController>(FindObjectsInactive.Include);
        if (session == null)
            Debug.LogError($"{nameof(RunRoomUpgradeBuilder)}: DungeonRun에 RunSessionController가 없습니다.");
        else
            UiKit.Wire(session, "roomUpgradeWindow", instance.GetComponent<RunRoomUpgradeView>());

        var settings = Object.FindAnyObjectByType<SettingsScreenView>(FindObjectsInactive.Include);
        if (settings != null) SettingsBuilder.WireRunEscape(settings);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    private static void Divider(RectTransform parent, float x, float y, float width)
    {
        var line = UiKit.TopLeft(UiKit.Rect("Divider", parent), x, y, width, 2f);
        UiKit.Image(line, null, HudPalette.BorderQuiet, false);
    }

    private static TextMeshProUGUI Label(RectTransform parent, string name, string value, float size, Color color,
        float x, float y, float width, float height, bool bold = false, bool singleLine = true,
        TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
    {
        var text = UiKit.Text(name, parent, value, size, color, alignment, bold, singleLine);
        UiKit.TopLeft(text.rectTransform, x, y, width, height);
        return text;
    }
}
