using System;
using Code.Habitat;
using Code.UI;
using Code.UI.Habitat;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 채집 던전 타이틀 다듬기(2026-12-15 사용자 "타이틀씬 수정" → 배경 · 튜토리얼 빼기 · 배치 · 판 정보, 목업
/// Docs/Design/Mockups/habitat-title-refresh-20261215.html 안 가). 이미 놓인 Start 씬을 고치고 저장한다.
/// 여러 번 돌려도 같은 결과다.
/// </summary>
public static class HabitatTitleBuilder
{
    private const string TitleScenePath = "Assets/00.Scenes/Start.unity";
    private const string ArtPath = "Assets/07.SO/Habitat/HabitatArt.asset";
    private const string SettingsPath = "Assets/07.SO/Habitat/HabitatSettings.asset";
    private const string FontPath = "Assets/08.Fonts/x10y12pxDenkiChipHangul SDF.asset";
    private const int PixelScale = 4;
    private const string SkinFolder = "Assets/09.UI/Skin/Ledger/";

    // 1920 × 1080 기준, 화면 가운데에서 잰 높이.
    private const float TitleY = 340f;
    private const float IntroY = 250f;
    private const float NewRunY = 170f;
    private const float ContinueY = 100f;
    private const float InfoY = 56f;
    private const float SettingsY = 0f;
    private const float QuitY = -70f;

    [MenuItem("Tools/Dungeon Keeper/Refresh Habitat Title")]
    public static string Refresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("컴파일 완료 후 편집 모드에서 실행하세요");

        HabitatArtSO art = AssetDatabase.LoadAssetAtPath<HabitatArtSO>(ArtPath);
        HabitatSettingsSO settings = AssetDatabase.LoadAssetAtPath<HabitatSettingsSO>(SettingsPath);
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (art == null || settings == null || font == null) throw new InvalidOperationException("그림 묶음 · 설정 · 글꼴 중 없는 것이 있습니다");

        Scene scene = SceneManager.GetSceneByPath(TitleScenePath);
        bool opened = !scene.IsValid() || !scene.isLoaded;
        if (!opened && scene.isDirty) throw new InvalidOperationException("Start 씬에 저장하지 않은 변경이 있습니다");
        if (opened) scene = EditorSceneManager.OpenScene(TitleScenePath, OpenSceneMode.Additive);
        try
        {
            TitleMenuActions menu = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                TitleMenuActions candidate = root.GetComponentInChildren<TitleMenuActions>(true);
                if (candidate == null) continue;
                if (menu != null) throw new InvalidOperationException("타이틀 메뉴가 중복되어 있습니다");
                menu = candidate;
            }
            if (menu == null) throw new InvalidOperationException("타이틀 메뉴가 없습니다");

            SerializedObject wiring = new SerializedObject(menu);
            Button continueButton = wiring.FindProperty("continueButton").objectReferenceValue as Button;
            Button tutorialButton = wiring.FindProperty("tutorialButton").objectReferenceValue as Button;
            TMP_Text intro = wiring.FindProperty("clearRecord").objectReferenceValue as TMP_Text;
            if (continueButton == null || intro == null) throw new InvalidOperationException("타이틀 메뉴 배선이 없습니다");

            RectTransform canvas = (RectTransform)menu.transform;
            RectTransform menuRoot = (RectTransform)continueButton.transform.parent;
            RectTransform logo = Child(canvas, "Logo");
            RectTransform newRun = Child(menuRoot, "Button NewRun");
            RectTransform settingsButton = Child(menuRoot, "Button Settings");
            RectTransform quit = Child(menuRoot, "Button Quit");

            Move(logo, TitleY);
            Move(newRun, NewRunY);
            Move((RectTransform)continueButton.transform, ContinueY);
            Move(settingsButton, SettingsY);
            Move(quit, QuitY);
            Move(intro.rectTransform, IntroY);
            Sprite roundFill = AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + "RoundFill.png");
            Sprite roundLine = AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + "RoundLine.png");
            Sprite play = AssetDatabase.LoadAssetAtPath<Sprite>(SkinFolder + "Glyph_214.png");
            if (roundFill == null || roundLine == null || play == null) throw new InvalidOperationException("둥근 석판 · 화살표 그림이 없습니다");
            StyleButton(newRun, true, roundFill, roundLine, play);
            StyleButton((RectTransform)continueButton.transform, false, roundFill, roundLine, play);
            StyleButton(settingsButton, false, roundFill, roundLine, play);
            StyleButton(quit, false, roundFill, roundLine, play);

            // 채집 던전 안내는 게임 안 12단계가 맡는다. 버튼은 지우지 않고 숨겨 옛 배선을 남긴다.
            if (tutorialButton != null) tutorialButton.gameObject.SetActive(false);

            TextMeshProUGUI info = FindText(menuRoot, "RunInfo");
            if (info == null) info = UiKit.Text("RunInfo", menuRoot, string.Empty, 20f, HudPalette.HabitatMist, TextAlignmentOptions.Center, false, true);
            UiKit.Place(info.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, InfoY), new Vector2(420f, 24f));
            info.font = font;
            info.fontSize = 20f;
            info.color = HudPalette.HabitatMist;
            info.raycastTarget = false;
            info.textWrappingMode = TextWrappingModes.NoWrap;
            info.overflowMode = TextOverflowModes.Ellipsis;
            info.text = string.Empty;
            TitleRunInfoView infoView = info.GetComponent<TitleRunInfoView>();
            if (infoView == null) infoView = info.gameObject.AddComponent<TitleRunInfoView>();
            UiKit.Wire(infoView, "label", info);
            UiKit.Wire(infoView, "settings", settings);

            RectTransform strip = canvas.Find("HabitatDiorama") as RectTransform;
            if (strip == null) strip = UiKit.Rect("HabitatDiorama", canvas);
            UiKit.Place(strip, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, TitleHabitatDiorama.StripHeight(PixelScale)));
            Transform background = canvas.Find("Background");
            strip.SetSiblingIndex(background != null ? background.GetSiblingIndex() + 1 : 0);
            if (strip.GetComponent<RectMask2D>() == null) strip.gameObject.AddComponent<RectMask2D>();
            TitleHabitatDiorama diorama = strip.GetComponent<TitleHabitatDiorama>();
            if (diorama == null) diorama = strip.gameObject.AddComponent<TitleHabitatDiorama>();
            UiKit.Wire(diorama, "art", art);
            SerializedObject dioramaWiring = new SerializedObject(diorama);
            dioramaWiring.FindProperty("pixelScale").intValue = PixelScale;
            dioramaWiring.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(menu);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Start 씬 저장 실패");
            return "Start: 타이틀 배치 · 판 정보 · 아래 던전 방 · 둥근 석판 버튼";
        }
        finally
        {
            if (opened) EditorSceneManager.CloseScene(scene, true);
        }
    }

    /// <summary>타이틀 버튼을 둥근 석판 모양으로 바꾼다(2026-12-15 사용자 "안 가 · 둥근 석판"). 게임 안 버튼은 건드리지 않는다.</summary>
    private static void StyleButton(RectTransform rect, bool primary, Sprite roundFill, Sprite roundLine, Sprite play)
    {
        Button button = rect.GetComponent<Button>();
        Image fill = rect.GetComponent<Image>();
        Image line = Child(rect, "Outline").GetComponent<Image>();
        TMP_Text label = rect.GetComponentInChildren<TMP_Text>(true);
        if (button == null || fill == null || line == null || label == null) throw new InvalidOperationException($"{rect.name} 버튼 구성이 다릅니다");

        button.transition = Selectable.Transition.None;
        fill.sprite = roundFill;
        fill.type = Image.Type.Sliced;
        fill.pixelsPerUnitMultiplier = 1f;
        fill.color = HudPalette.Surface;
        line.sprite = roundLine;
        line.type = Image.Type.Sliced;
        line.pixelsPerUnitMultiplier = 1f;
        line.color = primary ? HudPalette.BorderAccent : HudPalette.BorderQuiet;
        line.raycastTarget = false;
        if (primary) label.color = HudPalette.Accent;

        Image arrow = rect.Find("Arrow") is Transform found ? found.GetComponent<Image>() : null;
        if (arrow == null)
        {
            RectTransform arrowRect = UiKit.Rect("Arrow", rect);
            arrow = arrowRect.gameObject.AddComponent<Image>();
        }
        UiKit.Place(arrow.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(34f, 0f), new Vector2(16f, 24f));
        arrow.sprite = play;
        arrow.color = HudPalette.Accent;
        arrow.raycastTarget = false;
        arrow.enabled = false;

        TitleMenuButton style = rect.GetComponent<TitleMenuButton>();
        if (style == null) style = rect.gameObject.AddComponent<TitleMenuButton>();
        UiKit.Wire(style, "fill", fill);
        UiKit.Wire(style, "line", line);
        UiKit.Wire(style, "arrow", arrow);
        SerializedObject wiring = new SerializedObject(style);
        wiring.FindProperty("primary").boolValue = primary;
        wiring.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(button);
        EditorUtility.SetDirty(fill);
        EditorUtility.SetDirty(line);
        EditorUtility.SetDirty(label);
    }

    private static RectTransform Child(Transform parent, string name)
    {
        RectTransform child = parent.Find(name) as RectTransform;
        if (child == null) throw new InvalidOperationException($"{parent.name}/{name} 이(가) 없습니다");
        return child;
    }

    private static TextMeshProUGUI FindText(Transform parent, string name)
    {
        Transform child = parent.Find(name);
        return child != null ? child.GetComponent<TextMeshProUGUI>() : null;
    }

    private static void Move(RectTransform rect, float y)
    {
        rect.anchoredPosition = new Vector2(0f, y);
        EditorUtility.SetDirty(rect);
    }
}
