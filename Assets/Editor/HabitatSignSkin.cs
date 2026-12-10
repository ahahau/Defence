using System;
using Code.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 채집 던전 간판 · 패널 스킨(목업 3 승인안, 목업 6 Docs/Design/Mockups/habitat-mockup6-*.png). 나무 간판, 밤색 창과 띠 제목 · 둥근 빨간 닫기,
/// 모래색 · 살구색 버튼 면, 둥근 버튼. 색은 HudPalette의 Habitat* 팔레트만 쓰고, 그림은 처음 한 번 픽셀로 만들어 Skin/Sign에 둔다.
/// 그림 한 픽셀은 화면 3픽셀이다(목업 P = 3).
/// </summary>
public static class HabitatSignSkin
{
    public const float Pixel = 3f;
    private const string SkinFolder = "Assets/09.UI/Skin/Sign";
    private const string OutlineMaterialPath = SkinFolder + "/TextOutline.mat";
    private const float PixelFontStep = 12f;
    private const float PixelFontMin = 24f;

    public enum CardTone
    {
        Plum,
        Night,
        Rose
    }

    /// <summary>나무 간판(목업 sign): 밤색 테 · 모래색 판 · 위 살구 줄 · 아래 벽돌 줄 · 네 귀 못. 판자 줄 둘과 사슬은 자식으로 둔다.</summary>
    public static Image Sign(RectTransform rt)
    {
        Image image = Sliced(rt, EnsureSign(), false);
        float height = rt.sizeDelta.y;
        for (int i = 1; i < 3; i++)
        {
            RectTransform line = UiKit.Place(UiKit.Rect("Plank", rt), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -Mathf.Round(height * i / 3f)), new Vector2(-4f * Pixel, Pixel));
            UiKit.Image(line, null, HudPalette.HabitatBrick, false);
        }

        foreach (float x in new[] { 10f * Pixel, rt.sizeDelta.x - 12f * Pixel })
        {
            RectTransform chain = UiKit.TopLeft(UiKit.Rect("Chain", rt), x, -12f * Pixel, 2f * Pixel, 12f * Pixel);
            Image links = UiKit.Image(chain, EnsureChain(), Color.white, false);
            links.type = Image.Type.Tiled;
            links.pixelsPerUnitMultiplier = 1f / Pixel;
        }

        return image;
    }

    /// <summary>등급 오름 반짝이: 7×7 픽셀 십자(흰색, 색은 Image.color로 바꾼다).</summary>
    public static Image Sparkle(RectTransform rt)
    {
        Sprite cross = EnsureTexture("Sparkle", 7, 7, Vector4.zero, (x, y, w, h) =>
            x == 3 || y == 3 ? Color.white : new Color(0f, 0f, 0f, 0f));
        return UiKit.Image(rt, cross, Color.white, false);
    }

    /// <summary>막대 위 번쩍임 칸: 막대 채움과 같은 안쪽을 덮는 흰 면.</summary>
    public static Image BarFlash(RectTransform bar)
    {
        Sprite white = EnsureTexture("White", 1, 1, Vector4.zero, (x, y, w, h) => Color.white);
        return UiKit.Image(UiKit.Fill(UiKit.Rect("Flash", bar), 2f * Pixel), white, Color.white, false);
    }

    /// <summary>값 판(마력 · 손님 · 등급 막대): 먹색 테 · 밤하늘 바탕 · 위 돌 줄.</summary>
    public static Image Plate(RectTransform rt, bool raycast) => Sliced(rt, EnsurePlate(), raycast);

    /// <summary>밤색 창: 먹색 · 모래 테, 안쪽 벽돌 줄과 귀 살구 표시.</summary>
    public static Image Dialog(RectTransform rt, bool raycast) => Sliced(rt, EnsureDialog(), raycast);

    /// <summary>창 위 가운데 띠 제목(› 제목 ‹). 창 위로 반쯤 걸친다.</summary>
    public static TextMeshProUGUI Banner(RectTransform dialog, string title, float width)
    {
        RectTransform band = UiKit.Place(UiKit.Rect("Banner", dialog), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 4f), new Vector2(width, 14f * Pixel));
        Sliced(band, EnsureBanner(), false);
        TextMeshProUGUI text = UiKit.Text("Title", band, title, 26f, HudPalette.HabitatCream, TextAlignmentOptions.Center, true, true);
        UiKit.Fill(text.rectTransform, 6f);
        return text;
    }

    /// <summary>창 오른쪽 위 귀에 걸친 둥근 빨간 닫기 버튼.</summary>
    public static UiFrameButton CloseButton(RectTransform dialog)
    {
        RectTransform rt = UiKit.Place(UiKit.Rect("CloseButton", dialog), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
            new Vector2(-2f * Pixel, -2f * Pixel), new Vector2(17f * Pixel, 17f * Pixel));
        return RoundButton(rt, string.Empty, EnsureClose());
    }

    /// <summary>오른쪽 위 둥근 버튼(배속 · 설정 · 확대). 글자는 크림색.</summary>
    public static UiFrameButton Round(RectTransform rt, string label) => RoundButton(rt, label, EnsureRound());

    /// <summary>설치 카드 · 일꾼 줄 바탕: 먹색 테, 위 밝은 줄.</summary>
    public static Image Card(RectTransform rt, CardTone tone, bool raycast) => Sliced(rt, EnsureCard(tone), raycast);

    /// <summary>등급 막대: 먹색 · 밤하늘 홈에 장미색 채움. 채움 이미지를 돌려준다.</summary>
    public static Image Bar(RectTransform rt)
    {
        Sliced(rt, EnsurePlate(), false);
        RectTransform inner = UiKit.Fill(UiKit.Rect("Fill", rt), 2f * Pixel);
        Image fill = UiKit.Image(inner, EnsureSolid("BarFill", HudPalette.HabitatRose, HudPalette.HabitatPeach), Color.white, false);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillAmount = 0f;
        return fill;
    }

    /// <summary>버튼 면을 바꾼다: 보통 = 어두운 밤하늘, 강조 = 살구(목업 light), 위험 = 빨강, 골라짐 = 모래.</summary>
    public static int ApplyButtonFaces(GameObject root)
    {
        return UiKit.ApplyButtonFaces(root,
            EnsureFace("FaceDark", HudPalette.HabitatNight, HudPalette.HabitatStoneUi, HudPalette.HabitatInk),
            EnsureFace("FaceLight", HudPalette.HabitatPeach, HudPalette.HabitatCream, HudPalette.HabitatSand),
            EnsureFace("FaceRed", HudPalette.HabitatRed, HudPalette.HabitatPeach, HudPalette.HabitatMaroon),
            EnsureFace("FaceSand", HudPalette.HabitatSand, HudPalette.HabitatPeach, HudPalette.HabitatBrick),
            HudPalette.HabitatCream, true);
    }

    /// <summary>
    /// 글자에 먹색 테를 두른다(목업 글자 외곽선). 버튼 면 테두리를 1배로 그리는 UiKit 규칙을 따르되 테 굵기는 그림 픽셀(3배)에 맞춘다.
    /// </summary>
    public static void ApplyTextOutline(GameObject root)
    {
        Material material = EnsureOutlineMaterial();
        if (material == null) return;
        foreach (TMP_Text text in root.GetComponentsInChildren<TMP_Text>(true))
        {
            text.fontSharedMaterial = material;
            SnapToPixelGrid(text);
        }
        foreach (Image image in root.GetComponentsInChildren<Image>(true))
        {
            // 버튼 면은 그림 픽셀 3배로 맞춘다(UiKit 기본 2배).
            if (image.sprite != null && image.sprite.name.StartsWith("Face", StringComparison.Ordinal)) image.pixelsPerUnitMultiplier = 1f / Pixel;
        }
    }

    /// <summary>
    /// 픽셀 글꼴(10×12)이 흐려지지 않게 글자 크기를 12의 배수로 키우고(최소 24) 가짜 굵게를 끈다
    /// (2026-12-10 사용자 "12배수로 키워"). 굵게는 픽셀을 번지게 한다.
    /// </summary>
    public static void SnapToPixelGrid(TMP_Text text)
    {
        text.fontSize = Mathf.Max(PixelFontMin, Mathf.Round(text.fontSize / PixelFontStep) * PixelFontStep);
        text.fontStyle &= ~FontStyles.Bold;
        text.enableAutoSizing = false;
    }

    private static UiFrameButton RoundButton(RectTransform rt, string label, Sprite sprite)
    {
        UiFrameButton button = UiKit.Button(rt, label, UiKit.ButtonKind.Secondary, label.Length > 1 ? 18f : 30f);
        Image face = (Image)button.Button.targetGraphic;
        face.sprite = sprite;
        face.type = Image.Type.Simple;
        face.color = Color.white;
        face.pixelsPerUnitMultiplier = 1f;
        // 둥근 면은 팩 버튼 면으로 바꾸지 않게 테두리 조각만 지우고 글자만 크림색으로 둔다.
        Transform outline = rt.Find("Outline");
        if (outline != null) UnityEngine.Object.DestroyImmediate(outline.gameObject);
        RectTransform labelRect = button.Label.rectTransform;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        button.Label.color = HudPalette.HabitatCream;
        SerializedObject so = new SerializedObject(button);
        so.FindProperty("faceRole").enumValueIndex = (int)UiFrameButton.FaceRole.None;
        so.FindProperty("outline").objectReferenceValue = null;
        so.ApplyModifiedPropertiesWithoutUndo();
        // 투명한 표시 그림을 하나 두면 UiKit.ApplyButtonFaces가 이 버튼을 건너뛴다(둥근 면 유지).
        UiKit.Image(UiKit.Fill(UiKit.Rect("RoundFace", rt)), null, new Color(0f, 0f, 0f, 0f), false);
        return button;
    }

    private static Image Sliced(RectTransform rt, Sprite sprite, bool raycast)
    {
        Image image = UiKit.Image(rt, sprite, Color.white, raycast);
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 1f / Pixel;
        return image;
    }

    private static Sprite EnsureSign()
    {
        return EnsureTexture("Sign", 16, 16, new Vector4(5, 5, 5, 5), (x, y, w, h) =>
        {
            int ring = Ring(x, y, w, h);
            int top = h - 1 - y;
            if (ring == 0) return HudPalette.HabitatMaroon;
            bool nail = (x == 2 || x == 3 || x == w - 4 || x == w - 3) && (top == 2 || top == 3 || top == h - 5 || top == h - 4);
            if (nail) return HudPalette.HabitatMist;
            if (top == 1) return HudPalette.HabitatPeach;
            if (top >= h - 3) return HudPalette.HabitatBrick;
            return HudPalette.HabitatSand;
        });
    }

    private static Sprite EnsureChain()
    {
        return EnsureTexture("Chain", 2, 3, Vector4.zero, (x, y, w, h) =>
            h - 1 - y == 2 ? new Color(0f, 0f, 0f, 0f) : x == 1 && h - 1 - y == 1 ? HudPalette.HabitatInk : HudPalette.HabitatMist);
    }

    private static Sprite EnsurePlate()
    {
        return EnsureTexture("Plate", 8, 8, new Vector4(2, 2, 2, 2), (x, y, w, h) =>
        {
            int ring = Ring(x, y, w, h);
            if (ring == 0) return HudPalette.HabitatInk;
            return h - 1 - y == 1 ? HudPalette.HabitatStoneUi : HudPalette.HabitatNight;
        });
    }

    private static Sprite EnsureDialog()
    {
        return EnsureTexture("Dialog", 24, 24, new Vector4(8, 8, 8, 8), (x, y, w, h) =>
        {
            int ring = Ring(x, y, w, h);
            if (ring == 0) return HudPalette.HabitatInk;
            if (ring == 1) return HudPalette.HabitatSand;
            // 귀 살구 표시(L자 5칸).
            int cx = Mathf.Min(x, w - 1 - x);
            int cy = Mathf.Min(y, h - 1 - y);
            if (ring == 2 && (cx == 2 && cy < 7 || cy == 2 && cx < 7)) return HudPalette.HabitatPeach;
            if (ring == 6) return HudPalette.HabitatBrick;
            return HudPalette.HabitatMaroon;
        });
    }

    private static Sprite EnsureBanner()
    {
        return EnsureTexture("Banner", 12, 12, new Vector4(4, 4, 4, 4), (x, y, w, h) =>
        {
            int ring = Ring(x, y, w, h);
            if (ring == 0) return HudPalette.HabitatInk;
            if (ring == 1) return HudPalette.HabitatSand;
            return HudPalette.HabitatMaroon;
        });
    }

    private static Sprite EnsureRound()
    {
        return EnsureTexture("Round", 21, 21, Vector4.zero, (x, y, w, h) =>
        {
            float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(w / 2f, h / 2f));
            if (d > 10.5f) return new Color(0f, 0f, 0f, 0f);
            if (d > 9.5f) return HudPalette.HabitatInk;
            if (d > 8.5f) return HudPalette.HabitatMist;
            if (d > 7.5f) return HudPalette.HabitatStoneUi;
            return HudPalette.HabitatNight;
        });
    }

    private static Sprite EnsureClose()
    {
        return EnsureTexture("Close", 17, 17, Vector4.zero, (x, y, w, h) =>
        {
            float cx = x + 0.5f - w / 2f;
            float cy = y + 0.5f - h / 2f;
            float d = Mathf.Sqrt(cx * cx + cy * cy);
            int dx = x - w / 2;
            int dy = y - h / 2;
            if (d > 8.5f) return new Color(0f, 0f, 0f, 0f);
            if (d > 7.5f) return HudPalette.HabitatInk;
            if (d > 6.5f) return HudPalette.HabitatPeach;
            if (Mathf.Abs(dx) <= 2 && (dx == dy || dx == -dy)) return HudPalette.HabitatCream;
            if (d > 4.5f) return HudPalette.HabitatRed;
            return cy < -1.5f ? HudPalette.HabitatMaroon : HudPalette.HabitatRed;
        });
    }

    private static Sprite EnsureCard(CardTone tone)
    {
        Color fill = tone == CardTone.Rose ? HudPalette.HabitatRose : tone == CardTone.Plum ? HudPalette.HabitatPlum : HudPalette.HabitatNight;
        Color light = tone == CardTone.Rose ? HudPalette.HabitatPeach : tone == CardTone.Plum ? HudPalette.HabitatRose : HudPalette.HabitatStoneUi;
        return EnsureTexture("Card" + tone, 8, 8, new Vector4(2, 2, 2, 2), (x, y, w, h) =>
            Ring(x, y, w, h) == 0 ? HudPalette.HabitatInk : h - 1 - y == 1 ? light : fill);
    }

    // 16×16 버튼 면(목업 button): 먹색 테, 채움, 위 1줄 밝게, 아래 2줄 그림자.
    private static Sprite EnsureFace(string name, Color fill, Color light, Color shade)
    {
        return EnsureTexture(name, 16, 16, new Vector4(4, 4, 4, 4), (x, y, w, h) =>
        {
            int top = h - 1 - y;
            if (Ring(x, y, w, h) == 0) return HudPalette.HabitatInk;
            if (top == 1) return light;
            if (top >= h - 3) return shade;
            return fill;
        });
    }

    private static Sprite EnsureSolid(string name, Color fill, Color light)
    {
        return EnsureTexture(name, 4, 4, Vector4.zero, (x, y, w, h) => h - 1 - y == 0 ? light : fill);
    }

    private static int Ring(int x, int y, int w, int h) => Mathf.Min(Mathf.Min(x, y), Mathf.Min(w - 1 - x, h - 1 - y));

    private static Sprite EnsureTexture(string name, int width, int height, Vector4 border, Func<int, int, int, int, Color> pixel)
    {
        string path = $"{SkinFolder}/{name}.png";
        if (!System.IO.File.Exists(path))
        {
            UiKit.EnsureFolder(SkinFolder);
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++) texture.SetPixel(x, y, pixel(x, y, width, height));
            }

            texture.Apply();
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

        UiKit.ImportPixelSprite(path, border);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Material EnsureOutlineMaterial()
    {
        TMP_FontAsset font = TMP_Settings.defaultFontAsset;
        if (font == null || font.material == null) return null;

        // 기본 글꼴이 바뀌면 예전 글자 그림을 가리키는 재질을 새로 만든다.
        Material material = AssetDatabase.LoadAssetAtPath<Material>(OutlineMaterialPath);
        if (material != null && material.mainTexture == font.material.mainTexture) return material;
        if (material != null) AssetDatabase.DeleteAsset(OutlineMaterialPath);

        UiKit.EnsureFolder(SkinFolder);
        material = new Material(font.material) { name = "TextOutline" };
        material.EnableKeyword(ShaderUtilities.Keyword_Outline);
        material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.14f);
        material.SetColor(ShaderUtilities.ID_OutlineColor, HudPalette.HabitatInk);
        material.SetFloat(ShaderUtilities.ID_FaceDilate, 0f);
        AssetDatabase.CreateAsset(material, OutlineMaterialPath);
        return material;
    }
}
