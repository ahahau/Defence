using System;
using Code.UI;
using Code.UI.Habitat;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>기존 화면을 보존하고 HUD·안내 영역과 강조 테두리만 배선한다.</summary>
public static class HabitatOnboardingBuilder
{
    [MenuItem("Tools/Dungeon Keeper/Apply Habitat Onboarding")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("편집 모드에서 컴파일 완료 후 실행하세요");
        Scene scene = SceneManager.GetSceneByPath(HabitatScreenBuilder.ScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (!opened && scene.isDirty) throw new InvalidOperationException("Habitat 씬에 저장하지 않은 변경이 있습니다");
        GameObject prefab = PrefabUtility.LoadPrefabContents(HabitatScreenBuilder.PrefabPath);
        try
        {
            Configure(prefab);
            PrefabUtility.SaveAsPrefabAsset(prefab, HabitatScreenBuilder.PrefabPath, out bool saved);
            if (!saved) throw new InvalidOperationException("안내 화면 저장 실패");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        if (opened) scene = EditorSceneManager.OpenScene(HabitatScreenBuilder.ScenePath, OpenSceneMode.Additive);
        try
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                HabitatTutorialView tutorial = root.GetComponentInChildren<HabitatTutorialView>(true);
                if (tutorial != null) Configure(tutorial.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("안내 씬 저장 실패");
        }
        finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
    }

    /// <summary>전체 화면 생성기와 부분 갱신에서 동일하게 사용한다.</summary>
    public static void Configure(GameObject screen)
    {
        HabitatHudView hud = screen.GetComponent<HabitatHudView>();
        HabitatTutorialView tutorial = screen.GetComponent<HabitatTutorialView>();
        HabitatGoalView goals = screen.GetComponent<HabitatGoalView>();
        if (hud == null || tutorial == null || goals == null) throw new InvalidOperationException("화면 필수 뷰가 없습니다");
        RectTransform canvas = (RectTransform)screen.transform;
        RectTransform sign = Read<RectTransform>(hud, "sign");
        TMP_Text grade = Read<TMP_Text>(hud, "grade");
        TMP_Text next = Read<TMP_Text>(hud, "gradeNext");
        TMP_Text mana = Read<TMP_Text>(hud, "mana");
        RectTransform stats = (RectTransform)mana.transform.parent;
        UnityEngine.UI.Image bar = Read<UnityEngine.UI.Image>(hud, "gradeBar");
        RectTransform barRoot = bar.rectTransform;
        // Bar는 바탕의 자식일 수 있어 전체 막대 부모를 옮긴다.
        if (barRoot.parent != stats && barRoot.parent != sign) barRoot = (RectTransform)barRoot.parent;
        next.transform.SetParent(sign, false);
        barRoot.SetParent(sign, false);
        UiKit.TopLeft(sign, 30f, 30f, 470f, 124f);
        UiKit.TopLeft(grade.rectTransform, 24f, 14f, 422f, 42f);
        grade.fontSize = 30f;
        UiKit.TopLeft(next.rectTransform, 274f, 69f, 172f, 32f);
        next.fontSize = 24f;
        next.color = HudPalette.HabitatCream;
        next.alignment = TextAlignmentOptions.MidlineRight;
        UiKit.TopLeft(barRoot, 24f, 74f, 234f, 20f);
        UiKit.TopLeft(stats, 30f, 164f, 470f, 56f);

        GameObject tutorialRoot = Read<GameObject>(tutorial, "root");
        TMP_Text tutorialTitle = Read<TMP_Text>(tutorial, "title");
        TMP_Text body = Read<TMP_Text>(tutorial, "body");
        UiKit.TopLeft((RectTransform)tutorialRoot.transform, 30f, 232f, 560f, 216f);
        UiKit.TopLeft(tutorialTitle.rectTransform, 28f, 20f, 380f, 32f);
        tutorialTitle.fontSize = 24f;
        UiKit.TopLeft(body.rectTransform, 28f, 60f, 504f, 62f);
        body.fontSize = 24f;
        body.textWrappingMode = TextWrappingModes.Normal;
        body.overflowMode = TextOverflowModes.Ellipsis;
        TMP_Text goalText = Read<TMP_Text>(goals, "text");
        GameObject goalRoot = goalText.transform.parent.gameObject;
        UiKit.TopLeft((RectTransform)goalRoot.transform, 30f, 232f, 560f, 84f);
        UiKit.TopLeft(goalText.rectTransform, 44f, 0f, 500f, 84f);
        TMP_Text summary = Optional<TMP_Text>(tutorial, "goalSummary");
        if (summary == null) summary = UiKit.Text("GrowthGoal", tutorialRoot.transform, string.Empty, 24f, HudPalette.HabitatCream, TextAlignmentOptions.TopLeft);
        UiKit.TopLeft(summary.rectTransform, 28f, 132f, 504f, 72f);
        summary.textWrappingMode = TextWrappingModes.NoWrap;
        summary.overflowMode = TextOverflowModes.Ellipsis;
        UiKit.Wire(tutorial, "goals", goals);
        UiKit.Wire(tutorial, "goalRoot", goalRoot);
        UiKit.Wire(tutorial, "goalSummary", summary);
        UiKit.Wire(tutorial, "nodes", screen.GetComponent<HabitatNodeOverlayView>());
        UiKit.Wire(tutorial, "install", screen.GetComponent<HabitatInstallView>());
        UiKit.Wire(tutorial, "facility", screen.GetComponent<HabitatFacilityPanelView>());
        UiKit.Wire(tutorial, "camp", screen.GetComponent<HabitatCampView>());
        UiKit.Wire(tutorial, "zoom", screen.GetComponent<HabitatZoomView>());
        UiKit.Wire(tutorial, "area", canvas);

        RectTransform focus = Optional<RectTransform>(tutorial, "highlight");
        if (focus == null)
        {
            focus = UiKit.Place(UiKit.Rect("TutorialFocus", canvas), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(100f, 50f));
            CanvasGroup group = focus.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            Border(focus, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 4f));
            Border(focus, "Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f));
            Border(focus, "Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(4f, 0f));
            Border(focus, "Right", new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0.5f), new Vector2(4f, 0f));
        }
        focus.SetAsLastSibling();
        focus.gameObject.SetActive(false);
        UiKit.Wire(tutorial, "highlight", focus);
        UiKit.Wire(tutorial, "highlightGroup", focus.GetComponent<CanvasGroup>());
        ConfigureFocusShade(tutorial, sign);
        ConfigureCompletion(tutorial, (RectTransform)tutorialRoot.transform);
        HabitatNoticeView notices = screen.GetComponent<HabitatNoticeView>();
        GameObject news = Optional<GameObject>(notices, "newsRoot");
        if (news != null) news.SetActive(false);
        EditorUtility.SetDirty(tutorial);
    }

    /// <summary>
    /// 대상 바깥을 38% 어둡게 덮는 네 조각. 간판·안내 카드·창보다 아래(지도 바로 위)에 놓아
    /// 그것들은 덮지 않고, 조각은 클릭을 받지 않는다(2026-12-15 사용자 "둘 다").
    /// </summary>
    private static void ConfigureFocusShade(HabitatTutorialView tutorial, RectTransform sign)
    {
        UiSpotlightDim shade = Optional<UiSpotlightDim>(tutorial, "shade");
        if (shade == null)
        {
            RectTransform area = UiKit.Fill(UiKit.Rect("TutorialShade", sign.parent));
            shade = area.gameObject.AddComponent<UiSpotlightDim>();
            Color tint = HudPalette.Scrim;
            tint.a = 0.38f;
            string[] names = { "Top", "Bottom", "Left", "Right" };
            foreach (string name in names)
            {
                RectTransform piece = UiKit.Place(UiKit.Rect(name, area), Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                UiKit.Image(piece, null, tint, false);
                UiKit.Wire(shade, name.ToLowerInvariant(), piece);
            }
            UiKit.Wire(shade, "area", area);
        }
        int index = sign.GetSiblingIndex();
        if (shade.transform.GetSiblingIndex() < index) index--;
        shade.transform.SetSiblingIndex(index);
        shade.gameObject.SetActive(false);
        UiKit.Wire(tutorial, "shade", shade);
    }

    /// <summary>카드 둘레 번쩍 테두리와 금빛 조각 8개(가장자리 점에서 바깥으로 튄다).</summary>
    private static void ConfigureCompletion(HabitatTutorialView tutorial, RectTransform card)
    {
        CanvasGroup flash = Optional<CanvasGroup>(tutorial, "flash");
        if (flash == null)
        {
            RectTransform rect = UiKit.Fill(UiKit.Rect("CompleteFlash", card), -4f);
            flash = rect.gameObject.AddComponent<CanvasGroup>();
            flash.blocksRaycasts = false;
            flash.interactable = false;
            Border(rect, "Top", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 4f));
            Border(rect, "Bottom", Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 4f));
            Border(rect, "Left", Vector2.zero, new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(4f, 0f));
            Border(rect, "Right", new Vector2(1f, 0f), Vector2.one, new Vector2(1f, 0.5f), new Vector2(4f, 0f));
        }
        flash.alpha = 0f;
        flash.transform.SetAsLastSibling();
        UiKit.Wire(tutorial, "flash", flash);

        SerializedProperty existing = new SerializedObject(tutorial).FindProperty("sparks");
        if (existing.arraySize > 0) return;
        Vector2[] points =
        {
            new Vector2(0.05f, 1f), new Vector2(0.5f, 1f), new Vector2(0.95f, 1f), new Vector2(1f, 0.55f),
            new Vector2(0.95f, 0f), new Vector2(0.5f, 0f), new Vector2(0.05f, 0f), new Vector2(0f, 0.45f)
        };
        UnityEngine.UI.Image[] sparks = new UnityEngine.UI.Image[points.Length];
        for (int i = 0; i < points.Length; i++)
        {
            RectTransform rect = UiKit.Place(UiKit.Rect("Spark", card), points[i], points[i], new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f));
            sparks[i] = UiKit.Image(rect, null, HudPalette.HabitatGold, false);
            sparks[i].enabled = false;
        }
        UiKit.WireArray(tutorial, "sparks", sparks);
    }

    private static void Border(RectTransform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
    {
        RectTransform rect = UiKit.Place(UiKit.Rect(name, parent), min, max, pivot, Vector2.zero, size);
        UiKit.Image(rect, null, HudPalette.HabitatGold, false);
    }

    private static T Read<T>(UnityEngine.Object target, string name) where T : UnityEngine.Object
    {
        T value = Optional<T>(target, name);
        if (value == null) throw new InvalidOperationException($"{target.name}.{name} 배선 누락");
        return value;
    }

    private static T Optional<T>(UnityEngine.Object target, string name) where T : UnityEngine.Object =>
        target == null ? null : new SerializedObject(target).FindProperty(name).objectReferenceValue as T;
}
