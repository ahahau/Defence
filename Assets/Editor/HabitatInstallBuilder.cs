using System;
using Code.Habitat;
using Code.UI;
using Code.UI.Habitat;
using TMPro;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// 채집 던전 설치 창(2026-12-15 사용자 "아래 설명 없애고 이런식으로", 목업 habitat-install-list-20261215 안 가).
/// 왼쪽 6줄 목록 + 오른쪽 상세 · 놓기 버튼. <see cref="HabitatScreenBuilder"/>가 화면 전체를 만들 때 부르고,
/// 메뉴는 이미 만든 화면 프리팹에서 설치 창만 다시 만든다(뷰 컴포넌트와 씬의 controller 배선은 그대로 둔다).
/// </summary>
public static class HabitatInstallBuilder
{
    private const float Width = 860f;
    private const float Height = 590f;
    private const float Inner = 40f;
    private const float ListTop = 104f;
    private const float ListWidth = 520f;
    private const float RowHeight = 58f;
    private const float RowStep = 66f;
    private const int RowCount = 6;
    private const float DetailLeft = Inner + ListWidth + 16f;
    private const float DetailWidth = Width - DetailLeft - Inner;
    private const float DetailHeight = RowStep * (RowCount - 1) + RowHeight;

    [MenuItem("Tools/Dungeon Keeper/Rebuild Habitat Install Panel")]
    public static void Rebuild()
    {
        GameObject prefab = PrefabUtility.LoadPrefabContents(HabitatScreenBuilder.PrefabPath);
        try
        {
            HabitatInstallView view = prefab.GetComponentInChildren<HabitatInstallView>(true);
            if (view == null)
            {
                Debug.LogError($"{nameof(HabitatInstallBuilder)}: {HabitatScreenBuilder.PrefabPath}에 HabitatInstallView가 없습니다");
                return;
            }

            SerializedObject so = new SerializedObject(view);
            GameObject old = so.FindProperty("root").objectReferenceValue as GameObject;
            if (old == null)
            {
                Debug.LogError($"{nameof(HabitatInstallBuilder)}: 설치 창 root 배선이 없습니다");
                return;
            }

            RectTransform parent = (RectTransform)old.transform.parent;
            int sibling = old.transform.GetSiblingIndex();
            Vector2 position = ((RectTransform)old.transform).anchoredPosition;
            Object.DestroyImmediate(old);
            RectTransform panel = Build(view, parent, -position.x, -position.y);
            panel.SetSiblingIndex(sibling);
            HabitatSignSkin.ApplyButtonFaces(panel.gameObject);
            HabitatSignSkin.ApplyTextOutline(panel.gameObject);
            PrefabUtility.SaveAsPrefabAsset(prefab, HabitatScreenBuilder.PrefabPath, out bool saved);
            Debug.Log(saved ? $"{nameof(HabitatInstallBuilder)}: 설치 창을 다시 만들었습니다" : $"{nameof(HabitatInstallBuilder)}: 저장 실패");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }

    /// <summary>설치 창을 만들고 view에 배선한다. 창 오른쪽 위가 화면 오른쪽 위에서 (right, top)만큼 떨어진다.</summary>
    public static RectTransform Build(HabitatInstallView view, RectTransform root, float right, float top)
    {
        RectTransform panel = UiKit.TopRight(UiKit.Rect("InstallPanel", root), right, top, Width, Height);
        HabitatSignSkin.Dialog(panel, true);
        TextMeshProUGUI title = HabitatSignSkin.Banner(panel, "설치 · 버섯 굴", 300f);
        UiFrameButton close = HabitatSignSkin.CloseButton(panel);

        UiFrameButton facilityTab = UiKit.Button(UiKit.TopLeft(UiKit.Rect("FacilityTabButton", panel), Inner, 44f, 180f, 44f), "시설 · 일꾼", UiKit.ButtonKind.Secondary, 20f);
        UiFrameButton decorationTab = UiKit.Button(UiKit.TopLeft(UiKit.Rect("DecorationTabButton", panel), Inner + 188f, 44f, 120f, 44f), "장식", UiKit.ButtonKind.Secondary, 20f);
        // 세트 버튼은 장식 탭에서만 보이고, 시설 탭에서도 자리는 비워 둔다.
        const float setWidth = 96f;
        const float setStep = 104f;
        float setLeft = Width - Inner - (setStep * (HabitatDecorationRules.SetCount - 1) + setWidth);
        UiFrameButton[] sets = new UiFrameButton[HabitatDecorationRules.SetCount];
        for (int i = 0; i < sets.Length; i++)
            sets[i] = UiKit.Button(UiKit.TopLeft(UiKit.Rect($"DecorSet{i}", panel), setLeft + i * setStep, 46f, setWidth, 40f), HabitatNodeNames.DecorationSetName(i), UiKit.ButtonKind.Secondary, 16f);

        UiFrameButton[] rows = new UiFrameButton[RowCount];
        GameObject[] picked = new GameObject[RowCount];
        CanvasGroup[] groups = new CanvasGroup[RowCount];
        UnityEngine.UI.Image[] icons = new UnityEngine.UI.Image[RowCount];
        TextMeshProUGUI[] kinds = new TextMeshProUGUI[RowCount];
        TextMeshProUGUI[] names = new TextMeshProUGUI[RowCount];
        TextMeshProUGUI[] costs = new TextMeshProUGUI[RowCount];
        TextMeshProUGUI[] notes = new TextMeshProUGUI[RowCount];
        for (int i = 0; i < RowCount; i++)
            rows[i] = Row(panel, i, out picked[i], out groups[i], out icons[i], out kinds[i], out names[i], out costs[i], out notes[i]);

        RectTransform detail = UiKit.TopLeft(UiKit.Rect("Detail", panel), DetailLeft, ListTop, DetailWidth, DetailHeight);
        RectTransform picture = UiKit.TopLeft(UiKit.Rect("Picture", detail), 0f, 0f, DetailWidth, 140f);
        HabitatSignSkin.Card(picture, HabitatSignSkin.CardTone.Night, false);
        RectTransform bigIcon = UiKit.TopLeft(UiKit.Rect("Icon", picture), (DetailWidth - 96f) / 2f, 22f, 96f, 96f);
        UnityEngine.UI.Image detailIcon = UiKit.Image(bigIcon, HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconMushroom), Color.white, false);
        detailIcon.type = UnityEngine.UI.Image.Type.Simple;
        detailIcon.preserveAspect = true;
        TextMeshProUGUI detailName = Label(detail, "Name", "버섯밭", 24f, HudPalette.HabitatCream, 0f, 150f, 30f, true);
        TextMeshProUGUI detailCost = Label(detail, "Cost", "마력 35", 18f, HudPalette.HabitatMint, 0f, 182f, 24f, true);
        TextMeshProUGUI detailText = UiKit.Text("Text", detail, "채집 손님이 찾는 시설\n버섯 굴에만 놓습니다", 15f, HudPalette.HabitatMist, TextAlignmentOptions.TopLeft);
        UiKit.TopLeft(detailText.rectTransform, 0f, 212f, DetailWidth, 60f);
        TextMeshProUGUI detailSize = Label(detail, "Size", "바닥 2 × 2칸", 15f, HudPalette.HabitatCream, 0f, 274f, 28f, false);
        TextMeshProUGUI detailState = Label(detail, "State", "이 굴에 놓기", 15f, HudPalette.HabitatPeach, 0f, 302f, 28f, false);
        UiFrameButton place = UiKit.Button(UiKit.TopLeft(UiKit.Rect("PlaceButton", detail), 0f, DetailHeight - 52f, DetailWidth, 52f), "놓기", UiKit.ButtonKind.Primary, 22f);

        UiFrameButton bottomClose = UiKit.Button(UiKit.TopLeft(UiKit.Rect("BottomClose", panel), 60f, ListTop + DetailHeight + 18f, Width - 120f, 48f), "닫기", UiKit.ButtonKind.Secondary, 20f);

        UiKit.Wire(view, "root", panel.gameObject);
        UiKit.Wire(view, "title", title);
        UiKit.Wire(view, "facilityTabButton", facilityTab);
        UiKit.Wire(view, "decorationTabButton", decorationTab);
        UiKit.WireArray(view, "decorationSetButtons", sets);
        UiKit.WireArray(view, "rows", rows);
        UiKit.WireArray(view, "rowPicked", picked);
        UiKit.WireArray(view, "rowGroups", groups);
        UiKit.WireArray(view, "rowIcons", icons);
        UiKit.WireArray(view, "rowKinds", kinds);
        UiKit.WireArray(view, "rowNames", names);
        UiKit.WireArray(view, "rowCosts", costs);
        UiKit.WireArray(view, "rowNotes", notes);
        UiKit.Wire(view, "detailIcon", detailIcon);
        UiKit.Wire(view, "detailName", detailName);
        UiKit.Wire(view, "detailCost", detailCost);
        UiKit.Wire(view, "detailText", detailText);
        UiKit.Wire(view, "detailSize", detailSize);
        UiKit.Wire(view, "detailState", detailState);
        UiKit.Wire(view, "placeButton", place);
        UiKit.WireArray(view, "facilityIcons", new Object[]
        {
            HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconMushroom),
            HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconCrystal),
            HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconSlime),
            HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconGolem),
            HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconFlower)
        });
        UiKit.WireArray(view, "decorationIcons", DecorationIcons());
        UiKit.Wire(view, "clearIcon", HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconClear));
        UiKit.Wire(view, "closeButton", close);
        UiKit.Wire(view, "bottomCloseButton", bottomClose);
        panel.gameObject.SetActive(false);
        return panel;
    }

    // 목록 한 줄: 고른 표시 · 아이콘 · 종류 · 이름 · 값 · 짧은 조건. 줄 전체가 버튼이다.
    private static UiFrameButton Row(RectTransform panel, int index, out GameObject picked, out CanvasGroup group, out UnityEngine.UI.Image icon,
        out TextMeshProUGUI kind, out TextMeshProUGUI label, out TextMeshProUGUI cost, out TextMeshProUGUI note)
    {
        RectTransform row = UiKit.TopLeft(UiKit.Rect($"Row{index}", panel), Inner, ListTop + index * RowStep, ListWidth, RowHeight);
        UiFrameButton button = UiKit.Button(row, string.Empty, UiKit.ButtonKind.Secondary, 14f);
        Object.DestroyImmediate(button.Button.targetGraphic);
        HabitatSignSkin.Card(row, HabitatSignSkin.CardTone.Plum, true);
        button.Button.targetGraphic = row.GetComponent<UnityEngine.UI.Image>();
        Transform outline = row.Find("Outline");
        if (outline != null) Object.DestroyImmediate(outline.gameObject);
        group = row.gameObject.AddComponent<CanvasGroup>();

        RectTransform mark = UiKit.Fill(UiKit.Rect("Picked", row));
        mark.SetAsFirstSibling();
        HabitatSignSkin.Card(mark, HabitatSignSkin.CardTone.Rose, false);
        picked = mark.gameObject;
        picked.SetActive(false);

        icon = HabitatCaveSkin.Icon(row, HabitatCaveSkin.IconMushroom, 10f, 9f, 40f);
        kind = Label(row, "Kind", "시설", 15f, HudPalette.HabitatMist, 58f, 16f, 26f, false, 52f);
        label = Label(row, "Name", "버섯밭", 21f, HudPalette.HabitatCream, 112f, 14f, 30f, true, 128f);
        cost = Label(row, "Cost", "35", 19f, HudPalette.HabitatMint, 240f, 15f, 28f, true, 64f, TextAlignmentOptions.Right);
        note = Label(row, "Note", "이 굴에 놓기", 15f, HudPalette.HabitatPeach, 316f, 16f, 26f, false, ListWidth - 316f - 12f, TextAlignmentOptions.Right);
        return button;
    }

    private static TextMeshProUGUI Label(RectTransform parent, string name, string value, float size, Color color, float x, float y, float height, bool bold,
        float width = DetailWidth, TextAlignmentOptions alignment = TextAlignmentOptions.Left)
    {
        TextMeshProUGUI text = UiKit.Text(name, parent, value, size, color, alignment, bold, true);
        UiKit.TopLeft(text.rectTransform, x, y, width, height);
        return text;
    }

    private static Object[] DecorationIcons()
    {
        Sprite[] sprites = new Sprite[Enum.GetValues(typeof(HabitatDecorationKind)).Length];
        for (int i = 0; i < sprites.Length; i++) sprites[i] = HabitatCaveSkin.LoadIcon(HabitatCaveSkin.DecorationIcon((HabitatDecorationKind)i));
        return sprites;
    }
}
