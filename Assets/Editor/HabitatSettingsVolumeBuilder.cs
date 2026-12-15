using System;
using Code.UI;
using Code.UI.Habitat;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 채집 던전 설정 창에 효과음 · 음악 음량 두 줄을 넣는다(2026-12-15 사용자 "전체 화면 아래").
/// 창 높이를 460 → 540으로 늘리고 "저장한 뒤 타이틀로" 글을 그만큼 내린다. 다시 돌려도 늘지 않는다.
/// </summary>
public static class HabitatSettingsVolumeBuilder
{
    private const float CardHeight = 540f;
    private const float SfxTop = 226f;
    private const float MusicTop = 272f;
    private const float SaveNoteTop = 364f;
    private const float RowHeight = 36f;

    [MenuItem("Tools/Dungeon Keeper/Apply Habitat Settings Volume")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("편집 모드에서 컴파일 완료 후 실행하세요");
        GameObject prefab = PrefabUtility.LoadPrefabContents(HabitatScreenBuilder.PrefabPath);
        try
        {
            Configure(prefab);
            PrefabUtility.SaveAsPrefabAsset(prefab, HabitatScreenBuilder.PrefabPath, out bool saved);
            if (!saved) throw new InvalidOperationException("설정 창 저장 실패");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }

    /// <summary>전체 화면 생성기와 부분 갱신에서 같이 쓴다.</summary>
    public static void Configure(GameObject screen)
    {
        HabitatSettingsPanelView view = screen.GetComponent<HabitatSettingsPanelView>();
        if (view == null) throw new InvalidOperationException("설정 창 뷰가 없습니다");
        SerializedObject serialized = new SerializedObject(view);
        UiFrameButton tutorial = serialized.FindProperty("tutorialButton").objectReferenceValue as UiFrameButton;
        if (tutorial == null) throw new InvalidOperationException("설정 창 tutorialButton 배선 누락");
        RectTransform card = (RectTransform)tutorial.transform.parent;
        card.sizeDelta = new Vector2(card.sizeDelta.x, CardHeight);

        Transform note = card.Find("SaveNote");
        TMP_Text style = note != null ? note.GetComponent<TMP_Text>() : null;
        if (style == null) throw new InvalidOperationException("설정 창 SaveNote 글이 없습니다");
        UiKit.TopLeft((RectTransform)note, 40f, SaveNoteTop, 380f, 28f);

        if (serialized.FindProperty("sfxSlider").objectReferenceValue == null)
        {
            Row(view, card, style, "Sfx", "효과음", SfxTop, "sfxSlider", "sfxValue");
            Row(view, card, style, "Music", "음악", MusicTop, "musicSlider", "musicValue");
        }
        // 설정 창 다른 글과 같은 크기로 맞춘다(만든 뒤에도 다시 맞춘다).
        foreach (string name in new[] { "SfxLabel", "SfxValue", "MusicLabel", "MusicValue" })
        {
            TMP_Text text = card.Find(name) != null ? card.Find(name).GetComponent<TMP_Text>() : null;
            if (text == null) continue;
            text.fontSize = style.fontSize;
            EditorUtility.SetDirty(text);
        }
        EditorUtility.SetDirty(view);
    }

    // 이름 · 0~100 정수 슬라이더 · 퍼센트 한 줄. 글꼴은 설정 창 글과 같게, 색은 채집 던전 팔레트로 칠한다.
    private static void Row(HabitatSettingsPanelView view, RectTransform card, TMP_Text style, string name, string label, float y, string sliderField, string valueField)
    {
        TMP_Text title = Text(card, style, name + "Label", label, TextAlignmentOptions.MidlineLeft);
        UiKit.TopLeft(title.rectTransform, 40f, y, 80f, RowHeight);

        RectTransform sliderRect = UiKit.TopLeft(UiKit.Rect(name + "Slider", card), 128f, y, 210f, RowHeight);
        UnityEngine.UI.Slider slider = UiKit.Slider(sliderRect);
        slider.minValue = 0f;
        slider.maxValue = 100f;
        slider.wholeNumbers = true;
        slider.value = 50f;
        Transform track = sliderRect.Find("Track");
        if (track != null) track.GetComponent<UnityEngine.UI.Image>().color = HudPalette.HabitatInk;
        slider.fillRect.GetComponent<UnityEngine.UI.Image>().color = HudPalette.HabitatGold;
        slider.targetGraphic.color = HudPalette.HabitatCream;

        TMP_Text value = Text(card, style, name + "Value", "50%", TextAlignmentOptions.MidlineRight);
        UiKit.TopLeft(value.rectTransform, 346f, y, 74f, RowHeight);
        value.color = HudPalette.HabitatGold;

        UiKit.Wire(view, sliderField, slider);
        UiKit.Wire(view, valueField, value);
    }

    private static TMP_Text Text(RectTransform card, TMP_Text style, string name, string value, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI text = UiKit.Text(name, card, value, 20f, HudPalette.HabitatCream, alignment, false, true);
        text.font = style.font;
        text.fontSharedMaterial = style.fontSharedMaterial;
        return text;
    }
}
