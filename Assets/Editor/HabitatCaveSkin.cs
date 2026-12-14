using System;
using Code.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 채집 던전 UI 돌벽 스킨(2026-12-09 사용자 A안, 목업 Docs/Design/Mockups/habitat-ui-demonic-ab.png).
/// Demonic Dungeon 시트에서 창 테두리(동굴 벽) · 카드 · 버튼 면 · 아이콘을 잘라 <c>Assets/09.UI/Skin/Cave/</c>에 그림으로 만든다.
/// 그림 색은 팩 팔레트 그대로라 칠하지 않는다(Image 색은 흰색).
/// </summary>
public static class HabitatCaveSkin
{
    private const string SkinFolder = "Assets/09.UI/Skin/Cave";
    private const string IconFolder = SkinFolder + "/Icons";
    private const string Sheets = "Assets/04.Sprites/Demonic-Dungeon-16x16/No-Background/";
    private const int WallBaseY = 48;

    // 팩 팔레트(Demonic-Dungeon-Palette-Text-Ref.md).
    private static readonly Color32 Ink = new Color32(0x16, 0x0d, 0x13, 255);
    private static readonly Color32 Stone = new Color32(0x5f, 0x57, 0x5e, 255);
    private static readonly Color32 Mist = new Color32(0xa6, 0x99, 0x98, 255);
    private static readonly Color32 Night = new Color32(0x31, 0x29, 0x3e, 255);
    private static readonly Color32 Plum = new Color32(0x43, 0x21, 0x42, 255);
    private static readonly Color32 Gold = new Color32(0xef, 0x9e, 0x4e, 255);
    private static readonly Color32 Maroon = new Color32(0x56, 0x21, 0x2a, 255);
    private static readonly Color32 Red = new Color32(0xad, 0x40, 0x30, 255);
    private static readonly Color32 Moss = new Color32(0x2f, 0x3d, 0x3a, 255);
    private static readonly Color32 Teal = new Color32(0x8e, 0xb8, 0x9e, 255);

    /// <summary>버튼 면이 어두워 글자는 양피지 쪽으로 당긴다.</summary>
    public static readonly Color FaceText = new Color32(0xf6, 0xf2, 0xc3, 255);

    public const string IconMana = "Mana";
    public const string IconGrade = "Grade";
    public const string IconGuest = "Guest";
    public const string IconCall = "Call";
    public const string IconSettings = "Settings";
    public const string IconGoal = "Goal";
    public const string IconCrystal = "Crystal";
    public const string IconMushroom = "Mushroom";
    public const string IconSlime = "Slime";
    public const string IconSlimeEvolved = "SlimeEvolved";
    public const string IconGolem = "Golem";
    public const string IconGolemEvolved = "GolemEvolved";
    public const string IconFlower = "Flower";
    public const string IconFlowerEvolved = "FlowerEvolved";
    public const string IconCandle = "DecorCandle";
    public const string IconPot = "DecorPot";
    public const string IconBookshelf = "DecorBookshelf";
    public const string IconCampfire = "DecorCampfire";
    public const string IconChest = "DecorChest";
    public const string IconClear = "DecorClear";

    // 테마 장식 세트 시트(2026-12-14 사용자, 케주얼 전환 14-1). 모두 Demonic Dungeon 테마 팩이다.
    public const string FrozenSheet = "Assets/04.Sprites/Demonic-Dungeon-Frozen-Cavern-16x16/No-Background/Cavern.png";
    public const string MagmaSheet = "Assets/04.Sprites/Demonic-Dungeon-Magma-Maze-16x16/No-Background/Cave-Magma.png";
    public const string HauntedSheet = "Assets/04.Sprites/Demonic-Dungeon-Haunted-Temple-16x16/No-Background/Temple.png";

    /// <summary>장식 종류의 아이콘 이름("Decor" + 종류). 기본 5종은 IconCandle ~ IconChest와 같다.</summary>
    public static string DecorationIcon(Code.Habitat.HabitatDecorationKind kind) => "Decor" + kind;

    /// <summary>창 · 막대: 동굴 벽 테두리 + 먹색 바탕. 벽 칸(16)은 1배로 그려 높이 72 막대에도 버튼이 안쪽에 든다.</summary>
    public static Image Panel(RectTransform rt, bool raycast)
    {
        Image image = UiKit.Image(rt, EnsurePanel(), Color.white, raycast);
        UiKit.ApplyPixelFrame(image);
        image.pixelsPerUnitMultiplier = 1f;
        return image;
    }

    /// <summary>창 안 카드 · 목록 줄 · 작은 알림: 얇은 3색 픽셀 테두리.</summary>
    public static Image Card(RectTransform rt, bool raycast)
    {
        Image image = UiKit.Image(rt, EnsureCard(), Color.white, raycast);
        UiKit.ApplyPixelFrame(image);
        return image;
    }

    /// <summary>16px 아이콘을 2배(32)로 놓는다. 이름은 Icon* 상수.</summary>
    public static Image Icon(RectTransform parent, string icon, float x, float y, float size = 32f)
    {
        RectTransform rt = UiKit.TopLeft(UiKit.Rect("Icon", parent), x, y, size, size);
        Image image = UiKit.Image(rt, LoadIcon(icon), Color.white, false);
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        return image;
    }

    /// <summary>버튼 글자 왼쪽에 아이콘을 넣고 글자를 오른쪽으로 민다.</summary>
    public static Image ButtonIcon(UiFrameButton button, string icon, float size = 28f)
    {
        RectTransform rt = (RectTransform)button.transform;
        RectTransform iconRect = UiKit.Place(UiKit.Rect("Icon", rt), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(size, size));
        Image image = UiKit.Image(iconRect, LoadIcon(icon), Color.white, false);
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        if (button.Label != null)
        {
            RectTransform label = button.Label.rectTransform;
            label.offsetMin = new Vector2(size + 14f, label.offsetMin.y);
        }

        return image;
    }

    public static Sprite LoadIcon(string icon)
    {
        EnsureIcons();
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{icon}.png");
        if (sprite == null) throw new InvalidOperationException("아이콘이 없습니다: " + icon);
        return sprite;
    }

    /// <summary>글자만 든 버튼(아이콘 칸 허용)을 어두운 픽셀 면으로 바꾼다.</summary>
    public static int ApplyButtonFaces(GameObject root)
    {
        return UiKit.ApplyButtonFaces(root, EnsureFace("FaceNormal", Night, Stone), EnsureFace("FacePrimary", Plum, Gold),
            EnsureFace("FaceDanger", Maroon, Red), EnsureFace("FaceHighlight", Moss, Teal), FaceText, true);
    }

    private static Sprite EnsurePanel()
    {
        string path = $"{SkinFolder}/Panel.png";
        if (!System.IO.File.Exists(path))
        {
            Texture2D cave = LoadSheet("Cave.png");
            Texture2D texture = new Texture2D(48, 48, TextureFormat.RGBA32, false);
            // 9칸(행 우선, 위에서부터): 모서리 · 가로 벽 · 세로 벽. 가운데는 먹색.
            Vector2Int[] cells =
            {
                new Vector2Int(2, 0), new Vector2Int(3, 0), new Vector2Int(4, 0),
                new Vector2Int(4, 1), new Vector2Int(-1, -1), new Vector2Int(4, 1),
                new Vector2Int(2, 1), new Vector2Int(3, 0), new Vector2Int(4, 2)
            };
            for (int k = 0; k < cells.Length; k++)
            {
                int ox = k % 3 * 16;
                int oyTop = k / 3 * 16;
                for (int y = 0; y < 16; y++)
                {
                    for (int x = 0; x < 16; x++)
                    {
                        Color color = Ink;
                        if (cells[k].x >= 0)
                        {
                            Color source = cave.GetPixel(cells[k].x * 16 + x, cave.height - 1 - (WallBaseY + cells[k].y * 16 + y));
                            color = Color.Lerp(Ink, source, source.a);
                            color.a = 1f;
                        }

                        texture.SetPixel(ox + x, 47 - (oyTop + y), color);
                    }
                }
            }

            Save(texture, path);
            UnityEngine.Object.DestroyImmediate(cave);
        }

        UiKit.ImportPixelSprite(path, new Vector4(16, 16, 16, 16));
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite EnsureCard()
    {
        string path = $"{SkinFolder}/Card.png";
        if (!System.IO.File.Exists(path))
        {
            Color32 fill = new Color32(0x23, 0x1b, 0x29, 255);
            Texture2D texture = new Texture2D(12, 12, TextureFormat.RGBA32, false);
            for (int y = 0; y < 12; y++)
            {
                for (int x = 0; x < 12; x++)
                {
                    int ring = Mathf.Min(Mathf.Min(x, y), Mathf.Min(11 - x, 11 - y));
                    // 바깥 먹색 1 · 돌 1 · 밤색 1 · 안쪽 채움. 네 귀퉁이 한 점은 비워 각이 덜 지게 한다.
                    bool corner = (x == 0 || x == 11) && (y == 0 || y == 11);
                    Color32 color = ring == 0 ? Ink : ring == 1 ? Stone : ring == 2 ? Night : fill;
                    texture.SetPixel(x, y, corner ? new Color32(0, 0, 0, 0) : color);
                }
            }

            Save(texture, path);
        }

        UiKit.ImportPixelSprite(path, new Vector4(4, 4, 4, 4));
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // 16×16 버튼 면: 바깥 먹색 1 · 테두리 1 · 채움, 아래 2줄은 그림자, 위 1줄은 밝게.
    private static Sprite EnsureFace(string name, Color32 fill, Color32 border)
    {
        string path = $"{SkinFolder}/{name}.png";
        if (!System.IO.File.Exists(path))
        {
            Color32 shade = Color32.Lerp(fill, Ink, 0.55f);
            Color32 light = Color32.Lerp(fill, Mist, 0.25f);
            Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    int ring = Mathf.Min(Mathf.Min(x, y), Mathf.Min(15 - x, 15 - y));
                    bool corner = (x == 0 || x == 15) && (y == 0 || y == 15);
                    Color32 color = ring == 0 ? Ink : ring == 1 ? border : y <= 3 ? shade : y == 13 ? light : fill;
                    texture.SetPixel(x, y, corner ? new Color32(0, 0, 0, 0) : color);
                }
            }

            Save(texture, path);
        }

        UiKit.ImportPixelSprite(path, new Vector4(5, 5, 5, 5));
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static void EnsureIcons()
    {
        EnsureThemeIcons();
        // 마지막에 더한 아이콘이 있으면 모두 있다(2026-12-10 장식 추가로 다시 만든다).
        if (System.IO.File.Exists($"{IconFolder}/{IconClear}.png")) return;

        UiKit.EnsureFolder(IconFolder);
        Texture2D items = LoadSheet("Items.png");
        Texture2D cave = LoadSheet("Cave.png");
        Texture2D monsters = LoadSheet("Monsters.png");
        Texture2D dungeon = LoadSheet("Dungeon.png");
        // 장식(2026-12-10 사용자 "꾸미기 장식"): 촛불 · 책장 · 보물상자는 던전 시트, 항아리 · 모닥불은 동굴 시트, 치우기는 망치.
        SaveIcon(dungeon, 0, 288, IconCandle);
        SaveIcon(cave, 0, 128, IconPot);
        SaveIcon(dungeon, 0, 128, IconBookshelf);
        SaveIcon(cave, 0, 144, IconCampfire);
        SaveIcon(dungeon, 0, 144, IconChest);
        SaveIcon(items, 32, 16, IconClear);
        UnityEngine.Object.DestroyImmediate(dungeon);
        SaveIcon(items, 32, 240, IconMana);
        SaveIcon(items, 112, 48, IconGrade);
        SaveIcon(items, 48, 80, IconGuest);
        SaveIcon(items, 144, 192, IconCall);
        SaveIcon(items, 0, 176, IconSettings);
        SaveIcon(items, 16, 160, IconGoal);
        SaveIcon(items, 48, 208, IconMushroom);
        SaveIcon(cave, 16, 176, IconCrystal);
        SaveIcon(monsters, 64, 48, IconSlime);
        SaveIcon(monsters, 0, 48, IconSlimeEvolved);
        SaveIcon(monsters, 0, 112, IconGolem);
        SaveIcon(monsters, 64, 112, IconGolemEvolved);
        SaveIcon(monsters, 64, 32, IconFlower);
        SaveIcon(monsters, 0, 32, IconFlowerEvolved);
        UnityEngine.Object.DestroyImmediate(items);
        UnityEngine.Object.DestroyImmediate(cave);
        UnityEngine.Object.DestroyImmediate(monsters);
    }

    // 테마 장식 아이콘(2026-12-14): 소품 크기가 제각각이라 정사각 칸 아래 가운데에 놓는다. 조각 칸은 생성기의 FillThemeDecorations와 같다.
    private static void EnsureThemeIcons()
    {
        if (System.IO.File.Exists($"{IconFolder}/{DecorationIcon(Code.Habitat.HabitatDecorationKind.Skull)}.png")) return;

        UiKit.EnsureFolder(IconFolder);
        Texture2D frozen = LoadSheetAt(FrozenSheet);
        Texture2D magma = LoadSheetAt(MagmaSheet);
        Texture2D haunted = LoadSheetAt(HauntedSheet);
        SaveIconRect(frozen, new RectInt(95, 16, 18, 16), Code.Habitat.HabitatDecorationKind.IceRock);
        SaveIconRect(frozen, new RectInt(97, 191, 7, 15), Code.Habitat.HabitatDecorationKind.Icicle);
        SaveIconRect(frozen, new RectInt(2, 400, 11, 15), Code.Habitat.HabitatDecorationKind.StoneUrns);
        SaveIconRect(frozen, new RectInt(1, 416, 14, 17), Code.Habitat.HabitatDecorationKind.IceBarrel);
        SaveIconRect(magma, new RectInt(95, 16, 18, 16), Code.Habitat.HabitatDecorationKind.RedRock);
        SaveIconRect(magma, new RectInt(128, 175, 16, 19), Code.Habitat.HabitatDecorationKind.Stalagmite);
        SaveIconRect(magma, new RectInt(0, 367, 16, 16), Code.Habitat.HabitatDecorationKind.OrePile);
        SaveIconRect(magma, new RectInt(0, 465, 16, 15), Code.Habitat.HabitatDecorationKind.SteamVent);
        SaveIconRect(haunted, new RectInt(1, 273, 14, 14), Code.Habitat.HabitatDecorationKind.Pumpkin);
        SaveIconRect(haunted, new RectInt(1, 319, 14, 17), Code.Habitat.HabitatDecorationKind.Tombstone);
        SaveIconRect(haunted, new RectInt(2, 335, 12, 18), Code.Habitat.HabitatDecorationKind.GraveCross);
        SaveIconRect(haunted, new RectInt(0, 352, 10, 9), Code.Habitat.HabitatDecorationKind.Skull);
        UnityEngine.Object.DestroyImmediate(frozen);
        UnityEngine.Object.DestroyImmediate(magma);
        UnityEngine.Object.DestroyImmediate(haunted);
    }

    // rect는 위 왼쪽 기준이다.
    private static void SaveIconRect(Texture2D sheet, RectInt rect, Code.Habitat.HabitatDecorationKind kind)
    {
        int side = Mathf.Max(16, Mathf.Max(rect.width, rect.height));
        Texture2D texture = new Texture2D(side, side, TextureFormat.RGBA32, false);
        texture.SetPixels32(new Color32[side * side]);
        texture.SetPixels((side - rect.width) / 2, 0, rect.width, rect.height, sheet.GetPixels(rect.x, sheet.height - rect.y - rect.height, rect.width, rect.height));
        string path = $"{IconFolder}/{DecorationIcon(kind)}.png";
        Save(texture, path);
        UiKit.ImportPixelSprite(path, Vector4.zero);
    }

    private static Texture2D LoadSheetAt(string path)
    {
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.LoadImage(System.IO.File.ReadAllBytes(path));
        return texture;
    }

    private static void SaveIcon(Texture2D sheet, int x, int yTop, string name)
    {
        Texture2D texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        texture.SetPixels(sheet.GetPixels(x, sheet.height - yTop - 16, 16, 16));
        string path = $"{IconFolder}/{name}.png";
        Save(texture, path);
        UiKit.ImportPixelSprite(path, Vector4.zero);
    }

    private static Texture2D LoadSheet(string name)
    {
        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.LoadImage(System.IO.File.ReadAllBytes(Sheets + name));
        return texture;
    }

    private static void Save(Texture2D texture, string path)
    {
        UiKit.EnsureFolder(System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/'));
        texture.Apply();
        System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
    }
}
