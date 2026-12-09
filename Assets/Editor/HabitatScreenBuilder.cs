using System;
using Code.Habitat;
using Code.UI;
using Code.UI.Habitat;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// 채집 던전 A 단계 씬(<c>Habitat</c>)과 화면 프리팹을 만든다. 씬은 통째로 새로 만들어 저장한다(생성물이라 손으로 고치지 않는다).
/// 위 막대: 마력 · 등급 이름표 · 다음 등급까지 · 손님 수 / 상한 · 배속 1 · 2 · 3배 · 설정.
/// 아래 막대: 광맥 · 식물 놓기(35) · 영입 · 일꾼 · 취소와 안내 한 줄. 오른쪽: 고른 시설 창(붙은 일꾼 셋). 왼쪽: 영입 창(단일 영입) · 일꾼 창(목록).
/// 가운데: 설정 창(열린 동안만 시간이 멈춤).
/// 필드 오른쪽 아래: 확대 −/맞춤/+. 타이틀 연결과 빌드 설정 등록은 D 단계에서 한다.
/// Unity CLI: <c>HabitatScreenBuilder.BuildAll()</c>.
/// </summary>
public static class HabitatScreenBuilder
{
    public const string ScenePath = "Assets/00.Scenes/Habitat.unity";
    public const string PrefabPath = "Assets/03.Prefabs/UI/Habitat/HabitatScreen.prefab";
    public const string SettingsPath = "Assets/07.SO/Habitat/HabitatSettings.asset";
    public const string ArtPath = "Assets/07.SO/Habitat/HabitatArt.asset";
    private const string ArtSheets = "Assets/04.Sprites/Demonic-Dungeon-16x16/";
    private const string UnlitMaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
    private const int SortingOrder = 10;
    private const float BarHeight = 64f;
    private const float Pad = 20f;
    private const float PanelWidth = 360f;
    private const float PanelHeight = 452f;
    private const float ToolbarWidth = 1024f;
    private const float SideWidth = 420f;
    private const float SideHeight = 640f;
    private const float WorkerRowHeight = 118f;
    private const float ToolbarHeight = 72f;

    [MenuItem("Tools/Dungeon Keeper/Build Habitat Scene")]
    public static string BuildAll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("컴파일 완료 후 편집 모드에서 실행하세요");

        HabitatSettingsSO settings = EnsureSettings();
        HabitatArtSO art = EnsureArt();
        BuildPrefab();
        BuildScene(settings, art);
        return $"{ScenePath} · {PrefabPath} · {SettingsPath} 생성";
    }

    private static HabitatSettingsSO EnsureSettings()
    {
        HabitatSettingsSO settings = AssetDatabase.LoadAssetAtPath<HabitatSettingsSO>(SettingsPath);
        if (settings != null)
            return settings;

        UiKit.EnsureFolder("Assets/07.SO/Habitat");
        settings = ScriptableObject.CreateInstance<HabitatSettingsSO>();
        AssetDatabase.CreateAsset(settings, SettingsPath);
        AssetDatabase.SaveAssets();
        return settings;
    }

    // 그림 칸은 기획 DungeonHabitatDemonicDungeonArt(2026-12-09 사용자 "구현해 줘")의 목업 habitat-demonic-dungeon-field와 같다. 매번 다시 채운다.
    private static HabitatArtSO EnsureArt()
    {
        HabitatArtSO art = AssetDatabase.LoadAssetAtPath<HabitatArtSO>(ArtPath);
        if (art == null)
        {
            UiKit.EnsureFolder("Assets/07.SO/Habitat");
            art = ScriptableObject.CreateInstance<HabitatArtSO>();
            AssetDatabase.CreateAsset(art, ArtPath);
        }

        Texture2D floor = Sheet("Background.png");
        Texture2D water = Sheet("Water.png");
        Texture2D cave = Sheet("No-Background/Cave.png");
        Texture2D monsters = Sheet("No-Background/Monsters.png");
        Texture2D heroes = Sheet("No-Background/Heroes.png");
        art.Fill(
            new[] { Piece(floor, 32, 304) },
            new[] { Piece(floor, 16, 80) },
            new[] { Piece(floor, 0, 144) },
            new[] { Piece(water, 8, 8) },
            Piece(water, 200, 100),
            new[] { Piece(cave, 0, 224), Piece(cave, 16, 224), Piece(cave, 32, 224), Piece(cave, 80, 66, 32, 14), Piece(cave, 80, 20, 32, 14) },
            new[] { Piece(cave, 16, 176), Piece(cave, 0, 176), Piece(cave, 32, 176) },
            new[] { Piece(cave, 0, 192), Piece(cave, 16, 192), Piece(cave, 32, 192) },
            new[] { Piece(monsters, 64, 48), Piece(monsters, 80, 48), Piece(monsters, 96, 48) },
            new[] { Piece(monsters, 0, 48), Piece(monsters, 16, 48), Piece(monsters, 32, 48) },
            new[] { Piece(heroes, 0, 480), Piece(heroes, 16, 480), Piece(heroes, 32, 480) },
            new[] { Piece(heroes, 0, 0), Piece(heroes, 16, 0), Piece(heroes, 32, 0) },
            new[] { Piece(heroes, 0, 720), Piece(heroes, 16, 720), Piece(heroes, 32, 720) });
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssetIfDirty(art);
        return art;
    }

    private static Texture2D Sheet(string name)
    {
        Texture2D sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtSheets + name);
        if (sheet == null) throw new InvalidOperationException("그림 시트가 없습니다: " + ArtSheets + name);
        return sheet;
    }

    private static HabitatArtPiece Piece(Texture2D sheet, int x, int y, int width = 16, int height = 16) => new HabitatArtPiece(sheet, new RectInt(x, y, width, height));

    public static void BuildPrefab()
    {
        GameObject rootObject = UiKit.Canvas("HabitatScreen", SortingOrder);
        RectTransform root = UiKit.Fill(UiKit.Rect("Root", rootObject.transform));

        BuildHud(rootObject, root);
        BuildToolbar(rootObject, root);
        BuildZoom(rootObject, root);
        BuildFacilityPanel(rootObject, root);
        BuildHireWindow(rootObject, root);
        BuildWorkerWindow(rootObject, root);
        BuildTutorialCard(rootObject, root);
        BuildNotice(rootObject, root);
        BuildGoal(rootObject, root);
        HabitatSettingsPanelView settingsPanel = BuildSettingsPanel(rootObject, root);

        UiEscapeRouter router = rootObject.AddComponent<UiEscapeRouter>();
        // 위에 그려지는 창부터: 설정 → 시설 창(놓기 · 옮기기 · 붙이기 취소 포함) → 영입 · 일꾼 창.
        UiKit.WireArray(router, "windows", new Object[]
        {
            settingsPanel,
            rootObject.GetComponent<HabitatFacilityPanelView>(),
            rootObject.GetComponent<HabitatHireView>(),
            rootObject.GetComponent<HabitatWorkerListView>()
        });

        UiKit.EnsureFolder("Assets/03.Prefabs/UI/Habitat");
        UiKit.ApplyButtonFaces(rootObject);
        PrefabUtility.SaveAsPrefabAsset(rootObject, PrefabPath, out bool saved);
        Object.DestroyImmediate(rootObject);
        if (!saved)
            Debug.LogError($"{nameof(HabitatScreenBuilder)}: {PrefabPath} 저장 실패");
    }

    private static void BuildHud(GameObject rootObject, RectTransform root)
    {
        RectTransform bar = UiKit.Place(UiKit.Rect("TopBar", root), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, BarHeight));
        UiKit.Panel(bar, HudPalette.Surface, HudPalette.Border, true);

        TextMeshProUGUI mana = Label(bar, "Mana", "마력 0", 22f, HudPalette.Magic, 24f, 0f, 200f, BarHeight, true);
        TextMeshProUGUI grade = Label(bar, "Grade", "빈 굴 · 등급 0", 20f, HudPalette.Grade, 240f, 0f, 300f, BarHeight, true);
        TextMeshProUGUI gradeNext = Label(bar, "GradeNext", "다음 등급까지 10점", 16f, HudPalette.TextDim, 550f, 0f, 260f, BarHeight);
        TextMeshProUGUI guests = Label(bar, "Guests", "손님 0 / 3", 20f, HudPalette.Text, 830f, 0f, 220f, BarHeight, true);

        UiFrameButton settingsButton = UiKit.Button(UiKit.TopRight(UiKit.Rect("SettingsButton", bar), 16f, 12f, 96f, 40f), "설정", UiKit.ButtonKind.Secondary, 16f);
        UiFrameButton[] speeds = new UiFrameButton[HabitatDirector.MaxSpeed];
        for (int i = 0; i < speeds.Length; i++)
        {
            float right = 16f + 96f + 16f + (speeds.Length - 1 - i) * 68f;
            speeds[i] = UiKit.Button(UiKit.TopRight(UiKit.Rect($"Speed{i + 1}", bar), right, 12f, 60f, 40f), $"{i + 1}배", UiKit.ButtonKind.Secondary, 16f);
        }

        HabitatHudView view = rootObject.AddComponent<HabitatHudView>();
        UiKit.Wire(view, "mana", mana);
        UiKit.Wire(view, "grade", grade);
        UiKit.Wire(view, "gradeNext", gradeNext);
        UiKit.Wire(view, "guests", guests);
        UiKit.WireArray(view, "speedButtons", speeds);
        UiKit.Wire(view, "settingsButton", settingsButton);
    }

    private static void BuildToolbar(GameObject rootObject, RectTransform root)
    {
        RectTransform bar = UiKit.Place(UiKit.Rect("Toolbar", root), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, Pad), new Vector2(ToolbarWidth, ToolbarHeight));
        UiKit.Panel(bar, HudPalette.Surface, HudPalette.Border, true);

        // 너비 1024: 왼쪽 아래 안내 카드(16 + 420)와 겹치지 않는 최대 폭이다. 부르기 칸은 가장 긴 문구("부르기 12단계 · 122.9만") 기준.
        UiFrameButton ore = UiKit.Button(UiKit.TopLeft(UiKit.Rect("OreButton", bar), 16f, 14f, 170f, 44f), "수정 놓기 · 35", UiKit.ButtonKind.Secondary, 17f);
        UiFrameButton plant = UiKit.Button(UiKit.TopLeft(UiKit.Rect("PlantButton", bar), 198f, 14f, 170f, 44f), "버섯 놓기 · 35", UiKit.ButtonKind.Secondary, 17f);
        UiFrameButton hire = UiKit.Button(UiKit.TopLeft(UiKit.Rect("HireButton", bar), 388f, 14f, 120f, 44f), "영입", UiKit.ButtonKind.Secondary, 17f);
        UiFrameButton workers = UiKit.Button(UiKit.TopLeft(UiKit.Rect("WorkersButton", bar), 520f, 14f, 120f, 44f), "일꾼", UiKit.ButtonKind.Secondary, 17f);
        UiFrameButton call = UiKit.Button(UiKit.TopLeft(UiKit.Rect("CallButton", bar), 652f, 14f, 236f, 44f), "부르기 0단계 · 300", UiKit.ButtonKind.Secondary, 16f);
        UiFrameButton cancel = UiKit.Button(UiKit.TopLeft(UiKit.Rect("CancelButton", bar), 908f, 14f, 100f, 44f), "취소", UiKit.ButtonKind.Quiet, 16f);

        // 안내 줄은 막대 위에 따로 둔다. 문구가 바뀌어도 막대 크기는 그대로다.
        TextMeshProUGUI hint = UiKit.Text("Hint", root, string.Empty, 16f, HudPalette.AccentSoft, TextAlignmentOptions.Center, false, true);
        UiKit.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, Pad + ToolbarHeight + 8f), new Vector2(ToolbarWidth, 28f));

        HabitatToolbarView view = rootObject.AddComponent<HabitatToolbarView>();
        UiKit.Wire(view, "oreButton", ore);
        UiKit.Wire(view, "plantButton", plant);
        UiKit.Wire(view, "hireButton", hire);
        UiKit.Wire(view, "workersButton", workers);
        UiKit.Wire(view, "callButton", call);
        UiKit.Wire(view, "cancelButton", cancel);
        UiKit.Wire(view, "hint", hint);
    }

    private static void BuildZoom(GameObject rootObject, RectTransform root)
    {
        RectTransform group = UiKit.BottomRight(UiKit.Rect("Zoom", root), Pad, Pad, 196f, 56f);
        UiKit.Panel(group, HudPalette.Surface, HudPalette.BorderQuiet, true);
        UiFrameButton zoomOut = UiKit.Button(UiKit.TopLeft(UiKit.Rect("ZoomOut", group), 8f, 8f, 48f, 40f), "-", UiKit.ButtonKind.Secondary, 20f);
        UiFrameButton fit = UiKit.Button(UiKit.TopLeft(UiKit.Rect("Fit", group), 62f, 8f, 72f, 40f), "맞춤", UiKit.ButtonKind.Secondary, 16f);
        UiFrameButton zoomIn = UiKit.Button(UiKit.TopLeft(UiKit.Rect("ZoomIn", group), 140f, 8f, 48f, 40f), "+", UiKit.ButtonKind.Secondary, 20f);

        HabitatZoomView view = rootObject.AddComponent<HabitatZoomView>();
        UiKit.Wire(view, "zoomOut", zoomOut);
        UiKit.Wire(view, "fit", fit);
        UiKit.Wire(view, "zoomIn", zoomIn);
    }

    private static void BuildFacilityPanel(GameObject rootObject, RectTransform root)
    {
        RectTransform panel = UiKit.TopRight(UiKit.Rect("FacilityPanel", root), Pad, BarHeight + Pad, PanelWidth, PanelHeight);
        UiKit.Panel(panel, HudPalette.Surface, HudPalette.Border, true);
        float inner = 20f;
        float width = PanelWidth - inner * 2f;

        TextMeshProUGUI title = Label(panel, "Title", "수정 광맥", 22f, HudPalette.Text, inner, 14f, width - 60f, 32f, true);
        UiFrameButton close = UiKit.Button(UiKit.TopRight(UiKit.Rect("CloseButton", panel), 14f, 14f, 40f, 32f), "X", UiKit.ButtonKind.Quiet, 16f);
        TextMeshProUGUI stock = Label(panel, "Stock", "남은 회분 4 / 4", 18f, HudPalette.TextBody, inner, 56f, width, 28f);
        TextMeshProUGUI status = Label(panel, "Status", "비어 있음", 16f, HudPalette.TextDim, inner, 88f, width, 26f);

        UiFrameButton upgrade = UiKit.Button(UiKit.TopLeft(UiKit.Rect("UpgradeButton", panel), inner, 132f, width, 44f), "강화 · 35  (0/2)", UiKit.ButtonKind.Primary, 17f);
        float half = (width - 12f) / 2f;
        UiFrameButton move = UiKit.Button(UiKit.TopLeft(UiKit.Rect("MoveButton", panel), inner, 188f, half, 44f), "옮기기", UiKit.ButtonKind.Secondary, 16f);
        UiFrameButton remove = UiKit.Button(UiKit.TopLeft(UiKit.Rect("RemoveButton", panel), inner + half + 12f, 188f, half, 44f), "치우기 · +0", UiKit.ButtonKind.Danger, 16f);
        TextMeshProUGUI note = Label(panel, "Note", "손님이 쓰는 동안은 바꿀 수 없습니다", 13f, HudPalette.TextMuted, inner, 244f, width, 24f);

        Divider(panel, inner, 276f, width);
        TextMeshProUGUI workersHeader = Label(panel, "WorkersHeader", "일꾼 0 / 3 · 힘 0 · 재생 +0%", 15f, HudPalette.TextDim, inner, 284f, width, 28f, true);
        TextMeshProUGUI[] workerNames = new TextMeshProUGUI[3];
        UiFrameButton[] unassign = new UiFrameButton[3];
        for (int i = 0; i < workerNames.Length; i++)
        {
            float y = 318f + i * 42f;
            workerNames[i] = Label(panel, $"Worker{i}", "빈 자리", 15f, HudPalette.TextBody, inner, y, width - 92f, 36f);
            unassign[i] = UiKit.Button(UiKit.TopLeft(UiKit.Rect($"Unassign{i}", panel), inner + width - 84f, y + 2f, 84f, 32f), "빼기", UiKit.ButtonKind.Secondary, 14f);
        }

        HabitatFacilityPanelView view = rootObject.AddComponent<HabitatFacilityPanelView>();
        UiKit.Wire(view, "root", panel.gameObject);
        UiKit.Wire(view, "title", title);
        UiKit.Wire(view, "stock", stock);
        UiKit.Wire(view, "status", status);
        UiKit.Wire(view, "upgradeButton", upgrade);
        UiKit.Wire(view, "moveButton", move);
        UiKit.Wire(view, "removeButton", remove);
        UiKit.Wire(view, "note", note);
        UiKit.Wire(view, "closeButton", close);
        UiKit.Wire(view, "workersHeader", workersHeader);
        UiKit.WireArray(view, "workerNames", workerNames);
        UiKit.WireArray(view, "unassignButtons", unassign);
        panel.gameObject.SetActive(false);
    }

    /// <summary>왼쪽 영입 창: 첫 버전 레벨 1 일꾼 단일 영입.</summary>
    private static void BuildHireWindow(GameObject rootObject, RectTransform root)
    {
        RectTransform panel = UiKit.TopLeft(UiKit.Rect("HireWindow", root), Pad, BarHeight + Pad, SideWidth, 230f);
        UiKit.Panel(panel, HudPalette.Surface, HudPalette.Border, true);
        float inner = 20f;
        float width = SideWidth - inner * 2f;
        Label(panel, "Title", "영입", 22f, HudPalette.Text, inner, 14f, width - 60f, 32f, true);
        UiFrameButton close = UiKit.Button(UiKit.TopRight(UiKit.Rect("CloseButton", panel), 14f, 14f, 40f, 32f), "X", UiKit.ButtonKind.Quiet, 16f);
        Label(panel, "Note", "들인 일꾼은 일꾼 창에서 시설에 붙입니다", 13f, HudPalette.TextMuted, inner, 50f, width, 22f);

        TextMeshProUGUI[] names = new TextMeshProUGUI[1];
        TextMeshProUGUI[] stats = new TextMeshProUGUI[1];
        UiFrameButton[] hires = new UiFrameButton[1];
        for (int i = 0; i < names.Length; i++)
        {
            RectTransform card = UiKit.TopLeft(UiKit.Rect($"Candidate{i}", panel), inner, 84f + i * 118f, width, 106f);
            UiKit.Panel(card, HudPalette.SurfaceRaised, HudPalette.BorderQuiet);
            names[i] = Label(card, "Name", "일꾼", 17f, HudPalette.Text, 16f, 10f, width - 32f, 26f, true);
            stats[i] = Label(card, "Stats", "레벨 1 · 힘 10 · 재생 +10%", 14f, HudPalette.TextDim, 16f, 38f, width - 32f, 22f);
            hires[i] = UiKit.Button(UiKit.TopRight(UiKit.Rect("HireButton", card), 14f, 62f, 150f, 34f), "영입 · 50", UiKit.ButtonKind.Primary, 15f);
        }

        HabitatHireView view = rootObject.AddComponent<HabitatHireView>();
        UiKit.Wire(view, "root", panel.gameObject);
        UiKit.WireArray(view, "candidateNames", names);
        UiKit.WireArray(view, "candidateStats", stats);
        UiKit.WireArray(view, "hireButtons", hires);
        UiKit.Wire(view, "closeButton", close);
        panel.gameObject.SetActive(false);
    }

    /// <summary>왼쪽 일꾼 창: 목록(스크롤, 줄 높이 고정)과 줄 틀 하나. 줄은 실행 중에 틀을 복제해 늘린다.</summary>
    private static void BuildWorkerWindow(GameObject rootObject, RectTransform root)
    {
        RectTransform panel = UiKit.TopLeft(UiKit.Rect("WorkerWindow", root), Pad, BarHeight + Pad, SideWidth, SideHeight);
        UiKit.Panel(panel, HudPalette.Surface, HudPalette.Border, true);
        float inner = 20f;
        float width = SideWidth - inner * 2f;
        Label(panel, "Title", "일꾼", 22f, HudPalette.Text, inner, 14f, 120f, 32f, true);
        TextMeshProUGUI count = Label(panel, "Count", "0명", 16f, HudPalette.TextDim, inner + 80f, 14f, 120f, 32f);
        UiFrameButton close = UiKit.Button(UiKit.TopRight(UiKit.Rect("CloseButton", panel), 14f, 14f, 40f, 32f), "X", UiKit.ButtonKind.Quiet, 16f);

        RectTransform area = UiKit.TopLeft(UiKit.Rect("List", panel), inner, 60f, width, SideHeight - 80f);
        UiKit.ScrollArea(area, out RectTransform content);
        UnityEngine.UI.VerticalLayoutGroup layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.spacing = 8f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        TextMeshProUGUI empty = Label(area, "Empty", "들인 일꾼이 없습니다. 영입에서 들이세요", 15f, HudPalette.TextMuted, 8f, 8f, width - 24f, 28f);
        HabitatWorkerRowView template = BuildWorkerRow(content, width - 12f);

        HabitatWorkerListView view = rootObject.AddComponent<HabitatWorkerListView>();
        UiKit.Wire(view, "root", panel.gameObject);
        UiKit.Wire(view, "content", content);
        UiKit.Wire(view, "rowTemplate", template);
        UiKit.Wire(view, "empty", empty);
        UiKit.Wire(view, "count", count);
        UiKit.Wire(view, "closeButton", close);
        panel.gameObject.SetActive(false);
    }

    private static HabitatWorkerRowView BuildWorkerRow(RectTransform content, float width)
    {
        RectTransform row = UiKit.TopLeft(UiKit.Rect("WorkerRowTemplate", content), 0f, 0f, width, WorkerRowHeight);
        UnityEngine.UI.LayoutElement element = row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = WorkerRowHeight;
        element.minHeight = WorkerRowHeight;
        UiKit.Panel(row, HudPalette.SurfaceRaised, HudPalette.BorderQuiet);
        TextMeshProUGUI title = Label(row, "Title", "일꾼 1 · 레벨 1", 16f, HudPalette.Text, 14f, 8f, width - 170f, 24f, true);
        TextMeshProUGUI stats = Label(row, "Stats", "힘 10 · 재생 +10%", 14f, HudPalette.TextDim, 14f, 34f, width - 170f, 22f);
        TextMeshProUGUI status = Label(row, "Status", "시설 없음 · 일하지 않음", 14f, HudPalette.TextBody, 14f, 60f, width - 170f, 24f);
        TextMeshProUGUI progress = Label(row, "Progress", "경험 0/30 · 진화까지 승리 0/5", 13f, HudPalette.TextMuted, 14f, 88f, width - 28f, 22f);
        UiFrameButton assign = UiKit.Button(UiKit.TopRight(UiKit.Rect("AssignButton", row), 12f, 10f, 146f, 34f), "붙이기", UiKit.ButtonKind.Secondary, 14f);
        UiFrameButton level = UiKit.Button(UiKit.TopRight(UiKit.Rect("LevelButton", row), 12f, 52f, 146f, 34f), "레벨 올리기 · 25", UiKit.ButtonKind.Primary, 14f);

        HabitatWorkerRowView view = row.gameObject.AddComponent<HabitatWorkerRowView>();
        UiKit.Wire(view, "title", title);
        UiKit.Wire(view, "stats", stats);
        UiKit.Wire(view, "status", status);
        UiKit.Wire(view, "progress", progress);
        UiKit.Wire(view, "assignButton", assign);
        UiKit.Wire(view, "levelButton", level);
        row.gameObject.SetActive(false);
        return view;
    }

    private static void Divider(RectTransform parent, float x, float y, float width)
    {
        RectTransform line = UiKit.TopLeft(UiKit.Rect("Divider", parent), x, y, width, 1f);
        UiKit.Image(line, null, HudPalette.BorderQuiet, false);
    }

    // 위 막대 아래 왼쪽 첫 성장 목표 줄(F1). 가운데 알림(560)과 겹치지 않는 폭이고 클릭을 막지 않는다.
    private static void BuildGoal(GameObject rootObject, RectTransform root)
    {
        RectTransform card = UiKit.TopLeft(UiKit.Rect("Goal", root), 16f, BarHeight + 8f, 520f, 36f);
        UiKit.Panel(card, HudPalette.Surface, HudPalette.Border, false);
        TextMeshProUGUI text = Label(card, "Text", "목표 · 등급 5 (0/5) · 첫 진화 아직", 15f, HudPalette.TextBody, 14f, 0f, 492f, 36f, true);

        HabitatGoalView view = rootObject.AddComponent<HabitatGoalView>();
        UiKit.Wire(view, "text", text);
    }

    // 위 막대 아래 가운데 한 줄 알림(등급 오름 · 진화). 클릭을 막지 않는다.
    private static void BuildNotice(GameObject rootObject, RectTransform root)
    {
        RectTransform card = UiKit.Place(UiKit.Rect("Notice", root), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -BarHeight - 12f), new Vector2(560f, 44f));
        UiKit.Panel(card, HudPalette.Surface, HudPalette.BorderAccent, false);
        CanvasGroup group = card.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        TextMeshProUGUI text = UiKit.Text("Text", card, "등급 1 · 손님 최대 4명", 18f, HudPalette.Accent, TextAlignmentOptions.Center, true, true);
        UiKit.Fill(text.rectTransform);

        HabitatNoticeView view = rootObject.AddComponent<HabitatNoticeView>();
        UiKit.Wire(view, "group", group);
        UiKit.Wire(view, "text", text);
    }

    // 왼쪽 아래 안내 카드. 가운데 도구줄(900) 왼쪽 끝보다 안쪽에 두고, 높이는 설명 세 줄 기준으로 고정한다.
    private static void BuildTutorialCard(GameObject rootObject, RectTransform root)
    {
        const float width = 420f;
        RectTransform card = UiKit.Place(UiKit.Rect("TutorialCard", root), Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(16f, 16f), new Vector2(width, 150f));
        UiKit.Panel(card, HudPalette.Surface, HudPalette.Border, true);
        TextMeshProUGUI title = Label(card, "Title", "안내 1/9 · 시설 놓기", 17f, HudPalette.Text, 18f, 14f, width - 120f, 28f, true);
        TextMeshProUGUI body = UiKit.Text("Body", card, "아래 놓기 버튼으로 수정 광맥이나 버섯밭을 놓으세요.", 15f, HudPalette.TextBody, TextAlignmentOptions.TopLeft);
        UiKit.TopLeft(body.rectTransform, 18f, 50f, width - 36f, 88f);
        UiFrameButton close = UiKit.Button(UiKit.TopRight(UiKit.Rect("CloseButton", card), 12f, 12f, 88f, 32f), "닫기", UiKit.ButtonKind.Secondary, 14f);

        HabitatTutorialView view = rootObject.AddComponent<HabitatTutorialView>();
        UiKit.Wire(view, "root", card.gameObject);
        UiKit.Wire(view, "title", title);
        UiKit.Wire(view, "body", body);
        UiKit.Wire(view, "closeButton", close);
    }

    private static HabitatSettingsPanelView BuildSettingsPanel(GameObject rootObject, RectTransform root)
    {
        RectTransform scrim = UiKit.Fill(UiKit.Rect("SettingsPanel", root));
        UiKit.Image(scrim, null, HudPalette.Scrim, true);
        RectTransform card = UiKit.Place(UiKit.Rect("Card", scrim), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(440f, 440f));
        UiKit.Panel(card, HudPalette.Surface, HudPalette.Border, true);
        Label(card, "Title", "설정", 26f, HudPalette.Text, 28f, 22f, 380f, 38f, true);
        Label(card, "Paused", "설정 창이 열린 동안 시간이 멈춥니다", 16f, HudPalette.TextDim, 28f, 72f, 384f, 26f);
        UiFrameButton resume = UiKit.Button(UiKit.Place(UiKit.Rect("ContinueButton", card), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(200f, 48f)),
            "계속하기", UiKit.ButtonKind.Primary, 18f);
        UiFrameButton toTitle = UiKit.Button(UiKit.Place(UiKit.Rect("TitleButton", card), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 88f), new Vector2(200f, 44f)),
            "타이틀로", UiKit.ButtonKind.Secondary, 17f);
        Label(card, "SaveNote", "저장한 뒤 타이틀로 갑니다", 14f, HudPalette.TextMuted, 28f, 282f, 384f, 22f);
        // 안내 다시 보기 · 전체 화면(2026-12-09 사용자, 목업 habitat-settings-window "이대로 구현").
        UiFrameButton tutorial = UiKit.Button(UiKit.Place(UiKit.Rect("TutorialButton", card), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -124f), new Vector2(260f, 44f)),
            "안내 다시 보기", UiKit.ButtonKind.Secondary, 17f);
        UiFrameButton fullscreen = UiKit.Button(UiKit.Place(UiKit.Rect("FullscreenButton", card), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -184f), new Vector2(260f, 44f)),
            "전체 화면: 켬", UiKit.ButtonKind.Secondary, 17f);

        HabitatSettingsPanelView view = rootObject.AddComponent<HabitatSettingsPanelView>();
        UiKit.Wire(view, "root", scrim.gameObject);
        UiKit.Wire(view, "continueButton", resume);
        UiKit.Wire(view, "titleButton", toTitle);
        UiKit.Wire(view, "tutorialButton", tutorial);
        UiKit.Wire(view, "fullscreenButton", fullscreen);
        scrim.gameObject.SetActive(false);
        return view;
    }

    private static void BuildScene(HabitatSettingsSO settings, HabitatArtSO art)
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // 새 씬을 열면 안 쓰는 에셋이 내려가 앞에서 불러 둔 SO 참조가 끊긴다. 경로로 다시 불러 배선한다.
        settings = AssetDatabase.LoadAssetAtPath<HabitatSettingsSO>(SettingsPath);
        art = AssetDatabase.LoadAssetAtPath<HabitatArtSO>(ArtPath);

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 10f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = HudPalette.Deep;
        camera.transform.position = new Vector3(28f, -17f, -10f);

        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<InputSystemUIInputModule>();

        GameObject game = new GameObject("Habitat");
        HabitatDirector director = game.AddComponent<HabitatDirector>();
        UiKit.Wire(director, "settings", settings);
        HabitatCameraController cameraController = game.AddComponent<HabitatCameraController>();
        UiKit.Wire(cameraController, "fieldCamera", camera);
        UiKit.Wire(cameraController, "director", director);
        HabitatPlayController controller = game.AddComponent<HabitatPlayController>();
        UiKit.Wire(controller, "director", director);
        UiKit.Wire(controller, "fieldCamera", camera);
        UiKit.Wire(controller, "cameraController", cameraController);

        GameObject field = new GameObject("Field");
        HabitatFieldView fieldView = field.AddComponent<HabitatFieldView>();
        UiKit.Wire(fieldView, "controller", controller);
        UiKit.Wire(fieldView, "spriteMaterial", AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath));
        UiKit.Wire(fieldView, "art", art);
        HabitatFieldPopupView popupView = field.AddComponent<HabitatFieldPopupView>();
        UiKit.Wire(popupView, "controller", controller);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GameObject screen = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        UiKit.Wire(screen.GetComponent<HabitatHudView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatToolbarView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatFacilityPanelView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatSettingsPanelView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatZoomView>(), "cameraController", cameraController);
        UiKit.Wire(screen.GetComponent<HabitatHireView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatWorkerListView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatTutorialView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatNoticeView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatGoalView>(), "controller", controller);

        if (!EditorSceneManager.SaveScene(scene, ScenePath))
            throw new InvalidOperationException($"{ScenePath} 저장 실패");
    }

    private static TextMeshProUGUI Label(RectTransform parent, string name, string value, float size, Color color,
        float x, float y, float width, float height, bool bold = false)
    {
        TextMeshProUGUI text = UiKit.Text(name, parent, value, size, color, TextAlignmentOptions.MidlineLeft, bold, true);
        UiKit.TopLeft(text.rectTransform, x, y, width, height);
        return text;
    }
}
