using Code.UI;
using Code.UI.Run;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 던전 FTL 시연 런의 글 사건 창(uGUI, 장부형, 2026-12-02 사용자 결정 "가 전용 창") 프리팹을 만들고 DungeonRun 씬에 놓아
/// <see cref="RunSessionController"/>에 잇는다. 구역 지도(50) 위, 팝업(100) 아래 캔버스(60). 닫기가 없어 ESC 라우터에는 넣지 않는다.
/// Unity CLI: <c>RunStoryEventBuilder.BuildAll()</c>.
///
/// 카드 760×580: 제목·심장·금화, 본문 두 줄, 선택지 줄 다섯(이름 버튼 + 결과 글, 특별 선택지는 왼쪽 하늘색 띠), 아래 안내 줄.
/// </summary>
public static class RunStoryEventBuilder
{
    public const string PrefabPath = "Assets/03.Prefabs/UI/Run/RunStoryEvent.prefab";
    private const string ScenePath = "Assets/00.Scenes/DungeonRun.unity";
    private const int SortingOrder = 60;
    private const float CardWidth = 760f;
    private const float CardHeight = 580f;
    private const float Pad = 28f;
    private const float BodyTop = 82f;
    private const float BodyHeight = 64f;
    private const float RowsTop = 164f;
    private const int Rows = 5;
    private const float RowHeight = 52f;
    private const float RowGap = 10f;
    private const float NameWidth = 330f;
    private const float MarkerWidth = 6f;

    [MenuItem("Tools/Dungeon Keeper/Build Run Story Event")]
    public static void BuildAll()
    {
        BuildPrefab();
        Place();
    }

    public static void BuildPrefab()
    {
        var rootObject = UiKit.Canvas("RunStoryEvent", SortingOrder);
        var view = rootObject.AddComponent<RunStoryEventView>();

        var panel = UiKit.Fill(UiKit.Rect("Root", rootObject.transform));
        UiKit.Image(panel, null, HudPalette.Scrim, true);

        var card = UiKit.Place(UiKit.Rect("Card", panel), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(CardWidth, CardHeight));
        UiKit.Panel(card, HudPalette.Surface, HudPalette.Border, true);

        float inner = CardWidth - Pad * 2f;
        var title = Label(card, "Title", "글 사건", 24f, HudPalette.Accent, Pad, 20f, 360f, 36f, true);
        var resources = Label(card, "Resources", string.Empty, 17f, HudPalette.AccentSoft, 0f, 24f, 300f, 30f, false, true, TextAlignmentOptions.MidlineRight);
        UiKit.TopRight(resources.rectTransform, Pad, 24f, 300f, 30f);
        Divider(card, Pad, 68f, inner);
        var body = Label(card, "Body", string.Empty, 17f, HudPalette.TextBody, Pad, BodyTop, inner, BodyHeight, false, false, TextAlignmentOptions.TopLeft);

        var rows = new Object[Rows];
        var details = new Object[Rows];
        var markers = new Object[Rows];
        for (int i = 0; i < Rows; i++)
        {
            float y = RowsTop + i * (RowHeight + RowGap);
            var rt = UiKit.TopLeft(UiKit.Rect($"Row{i}", card), Pad, y, inner, RowHeight);
            var row = UiKit.Button(rt, string.Empty, UiKit.ButtonKind.Secondary, 17f);
            UiKit.Place(row.Label.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(NameWidth, 0f));
            row.Label.alignment = TextAlignmentOptions.MidlineLeft;
            var detail = UiKit.Text("Detail", rt, string.Empty, 15f, HudPalette.TextBody, TextAlignmentOptions.MidlineRight, false, true);
            UiKit.Place(detail.rectTransform, new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(inner - NameWidth - 52f, 0f));
            // 특별 선택지 표시: 줄 바깥 왼쪽의 하늘색 띠. 클릭은 받지 않는다.
            var markerRect = UiKit.Place(UiKit.Rect("Special", rt), new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0.5f), new Vector2(-4f, 0f), new Vector2(MarkerWidth, -8f));
            Image marker = UiKit.Image(markerRect, null, HudPalette.Info, false);
            markerRect.gameObject.SetActive(false);
            rows[i] = row;
            details[i] = detail;
            markers[i] = marker;
        }

        float footerTop = RowsTop + Rows * (RowHeight + RowGap) + 4f;
        var footer = Label(card, "Footer", string.Empty, 15f, HudPalette.TextDim, Pad, footerTop, inner, 30f);

        UiKit.Wire(view, "root", panel.gameObject);
        UiKit.Wire(view, "title", title);
        UiKit.Wire(view, "resources", resources);
        UiKit.Wire(view, "body", body);
        UiKit.WireArray(view, "rows", rows);
        UiKit.WireArray(view, "details", details);
        UiKit.WireArray(view, "markers", markers);
        UiKit.Wire(view, "footer", footer);
        panel.gameObject.SetActive(false);

        UiKit.EnsureFolder("Assets/03.Prefabs/UI/Run");
        UiKit.ApplyButtonFaces(rootObject);
        PrefabUtility.SaveAsPrefabAsset(rootObject, PrefabPath, out var saved);
        Object.DestroyImmediate(rootObject);
        if (!saved)
            Debug.LogError($"{nameof(RunStoryEventBuilder)}: {PrefabPath} 저장 실패");
    }

    /// <summary>DungeonRun에 놓고 세션 컨트롤러에 잇는다. 이 프리팹으로 만든 옛 인스턴스만 지운다.</summary>
    public static void Place()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != ScenePath)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        foreach (var existing in Object.FindObjectsByType<RunStoryEventView>(FindObjectsInactive.Include))
        {
            var instanceRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(existing.gameObject);
            if (instanceRoot != null && PrefabUtility.GetCorrespondingObjectFromSource(instanceRoot) == prefab)
                Object.DestroyImmediate(instanceRoot);
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        var session = Object.FindAnyObjectByType<RunSessionController>(FindObjectsInactive.Include);
        if (session == null)
            Debug.LogError($"{nameof(RunStoryEventBuilder)}: DungeonRun에 RunSessionController가 없습니다.");
        else
            UiKit.Wire(session, "storyEventWindow", instance.GetComponent<RunStoryEventView>());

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
