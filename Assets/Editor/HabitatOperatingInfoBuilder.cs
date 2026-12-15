using System;
using Code.UI;
using Code.UI.Habitat;
using TMPro;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 야영지 패널에 오는 손님 구성 막대 · 비율을 넣는다(2026-12-15 사용자 "막대 + 비율", 개선 기획 5장).
/// 손님 줄 아래에 막대 · 비율과 손님 유치 방침 세 단추(2026-12-15 사용자 "구성 막대 아래 세 단추")를 끼우고
/// 손님 부르기 · 일꾼 수 · 목록을 100픽셀 내린다. 다시 돌려도 늘지 않는다.
/// </summary>
public static class HabitatOperatingInfoBuilder
{
    private const float MixTop = 82f;
    private const float Shift = 100f;
    private const float PolicyTop = 134f;
    private const float PolicyHeight = 40f;
    private const float PolicyGap = 8f;
    private const float CallTop = 84f + Shift;
    private const float CountTop = 162f + Shift;
    private const float ListTop = 198f + Shift;
    private const float PanelHeight = 640f;

    [MenuItem("Tools/Dungeon Keeper/Apply Habitat Operating Info")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            throw new InvalidOperationException("편집 모드에서 컴파일 완료 후 실행하세요");
        GameObject prefab = PrefabUtility.LoadPrefabContents(HabitatScreenBuilder.PrefabPath);
        try
        {
            Configure(prefab);
            PrefabUtility.SaveAsPrefabAsset(prefab, HabitatScreenBuilder.PrefabPath, out bool saved);
            if (!saved) throw new InvalidOperationException("운영 정보 화면 저장 실패");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }

    /// <summary>전체 화면 생성기와 부분 갱신에서 같이 쓴다.</summary>
    public static void Configure(GameObject screen)
    {
        HabitatCampView camp = screen.GetComponent<HabitatCampView>();
        if (camp == null) throw new InvalidOperationException("야영지 뷰가 없습니다");
        SerializedObject serialized = new SerializedObject(camp);
        TMP_Text guests = Read<TMP_Text>(serialized, "guests");
        UiFrameButton call = Read<UiFrameButton>(serialized, "callButton");
        TMP_Text count = Read<TMP_Text>(serialized, "count");
        RectTransform content = Read<RectTransform>(serialized, "content");
        RectTransform panel = (RectTransform)guests.transform.parent;
        RectTransform list = content;
        while (list.parent != panel)
        {
            list = (RectTransform)list.parent;
            if (list == null) throw new InvalidOperationException("야영지 목록 영역을 찾지 못했습니다");
        }

        float inner = guests.rectTransform.anchoredPosition.x;
        float width = guests.rectTransform.sizeDelta.x;
        UiKit.TopLeft((RectTransform)call.transform, inner, CallTop, width, 62f);
        UiKit.TopLeft(count.rectTransform, inner, CountTop, width, 30f);
        UiKit.TopLeft(list, inner, ListTop, width, PanelHeight - ListTop - 40f);

        if (serialized.FindProperty("policyButtons").arraySize == 0) BuildPolicyButtons(camp, panel, inner, width);

        TMP_Text text = serialized.FindProperty("mixText").objectReferenceValue as TMP_Text;
        if (text == null) text = Build(camp, panel, inner, width);
        // 손님 줄과 같은 글꼴 · 재질 · 크기로 맞춘다.
        text.font = guests.font;
        text.fontSharedMaterial = guests.fontSharedMaterial;
        text.fontSize = guests.fontSize;
        EditorUtility.SetDirty(text);
    }

    private static void BuildPolicyButtons(HabitatCampView camp, RectTransform panel, float inner, float width)
    {
        string[] labels = { "일반", "채집 유치", "대련 유치" };
        string[] names = { "PolicyNormal", "PolicyGather", "PolicyFight" };
        float each = (width - PolicyGap * 2f) / 3f;
        UiFrameButton[] buttons = new UiFrameButton[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            RectTransform rect = UiKit.TopLeft(UiKit.Rect(names[i], panel), inner + (each + PolicyGap) * i, PolicyTop, each, PolicyHeight);
            buttons[i] = UiKit.Button(rect, labels[i], UiKit.ButtonKind.Secondary, 20f);
            HabitatSignSkin.ApplyButtonFaces(rect.gameObject);
            HabitatSignSkin.ApplyTextOutline(rect.gameObject);
        }
        UiKit.WireArray(camp, "policyButtons", buttons);
    }

    private static TMP_Text Build(HabitatCampView camp, RectTransform panel, float inner, float width)
    {
        RectTransform bar = UiKit.TopLeft(UiKit.Rect("GuestMixBar", panel), inner, MixTop, width, 14f);
        UiKit.Image(bar, null, HudPalette.HabitatInk, false);
        Color[] colors = { HudPalette.HabitatOre, HudPalette.HabitatPlant, HudPalette.HabitatGold };
        string[] names = { "Mine", "Gather", "Fight" };
        RectTransform[] parts = new RectTransform[3];
        for (int i = 0; i < parts.Length; i++)
        {
            parts[i] = UiKit.Place(UiKit.Rect(names[i], bar), new Vector2(i / 3f, 0f), new Vector2((i + 1) / 3f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiKit.Image(parts[i], null, colors[i], false);
        }

        TMP_Text text = UiKit.Text("GuestMix", panel, "채굴 0% · 채집 0% · 전투 0%", 18f, HudPalette.HabitatCream, TextAlignmentOptions.MidlineLeft);
        UiKit.TopLeft(text.rectTransform, inner, MixTop + 18f, width, 28f);
        text.raycastTarget = false;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        UiKit.WireArray(camp, "mixParts", parts);
        UiKit.Wire(camp, "mixText", text);
        EditorUtility.SetDirty(camp);
        return text;
    }

    private static T Read<T>(SerializedObject serialized, string name) where T : UnityEngine.Object
    {
        T value = serialized.FindProperty(name).objectReferenceValue as T;
        if (value == null) throw new InvalidOperationException($"야영지 {name} 배선 누락");
        return value;
    }
}
