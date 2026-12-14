using System;
using System.IO;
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
/// 채집 던전 씬(<c>Habitat</c>)과 화면 프리팹을 만든다. 씬은 통째로 새로 만들어 저장한다(생성물이라 손으로 고치지 않는다).
/// 화면은 목업 6(Docs/Design/Mockups/habitat-mockup6-*.png, 케주얼 전환 R9): 아래 막대 없이 왼쪽 위 간판 · 값 판, 오른쪽 위 둥근 버튼(배속 · 설정 · + · − · 맞춤),
/// 노드 위 열기 버튼 · 설치 쪽지, 오른쪽 설치 패널 · 야영지 패널 · 시설 패널, 칸 그리드 중 위 가운데 안내 막대. 가운데: 설정 창(열린 동안만 시간이 멈춤).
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
    // 돌벽 테두리(16)가 위아래를 차지해도 버튼(40)이 안쪽에 들도록 72.
    private const float BarHeight = 72f;
    private const float Pad = 20f;
    private const float PanelWidth = 440f;
    // 위에 "시설 / 도전 대결" 탭이 붙어 520에서 640으로(2026-12-10 도전 목업).
    private const float PanelHeight = 640f;
    private const float TabShift = 60f;
    private const float WideWidth = 640f;
    // 오른쪽 창은 둥근 버튼 줄(오른쪽 끝 30 + 지름 60) 왼쪽에 두고, 위는 띠 제목이 걸칠 자리를 남긴다.
    private const float RightPad = 54f;
    private const float RightTop = 360f;
    private const float WorkerRowHeight = 124f;
    private const int NodeSlots = 12;
    private const float P = HabitatSignSkin.Pixel;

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
            new[] { Piece(floor, 32, 96), Piece(floor, 32, 112), Piece(floor, 32, 128) },
            new[] { Piece(floor, 16, 144), Piece(floor, 16, 160), Piece(floor, 16, 176) },
            new[] { Piece(floor, 0, 0), Piece(floor, 0, 16), Piece(floor, 0, 32) },
            WaterSlices(water),
            Piece(water, 200, 100),
            new[] { Piece(cave, 0, 224), Piece(cave, 80, 66), Piece(cave, 16, 240), Piece(cave, 80, 20) },
            new[] { Piece(cave, 16, 176), Piece(cave, 0, 176), Piece(cave, 32, 176) },
            new[] { Piece(cave, 0, 192), Piece(cave, 16, 192), Piece(cave, 32, 192) },
            new[] { Piece(monsters, 64, 48), Piece(monsters, 80, 48), Piece(monsters, 96, 48) },
            new[] { Piece(monsters, 0, 48), Piece(monsters, 16, 48), Piece(monsters, 32, 48) },
            new[] { Piece(heroes, 0, 480), Piece(heroes, 16, 480), Piece(heroes, 32, 480) },
            new[] { Piece(heroes, 0, 0), Piece(heroes, 16, 0), Piece(heroes, 32, 0) },
            new[] { Piece(heroes, 0, 720), Piece(heroes, 16, 720), Piece(heroes, 32, 720) });
        Texture2D dungeon = Sheet("No-Background/Dungeon.png");
        // 노드 지도 그림(목업 6 · R1): 갈색 벽, 구역 장식, 굴 입구 · 계단.
        art.FillNodes(
            CaveWalls(cave, 0),
            new[] { Piece(cave, 0, 208), Piece(cave, 0, 192), Piece(cave, 16, 192), Piece(cave, 32, 192) },
            new[] { Piece(cave, 0, 176), Piece(cave, 16, 176), Piece(cave, 32, 176), Piece(cave, 0, 224), Piece(cave, 16, 224) },
            new[] { Piece(cave, 0, 144), Piece(cave, 16, 144), Piece(cave, 32, 144), Piece(dungeon, 0, 144), Piece(dungeon, 0, 112) },
            Piece(cave, 80, 80),
            Piece(dungeon, 0, 96));
        art.FillCave(
            CaveWalls(cave, 48),
            new[] { Piece(cave, 32, 256), Piece(cave, 16, 256), Piece(cave, 0, 256) },
            new[] { Piece(cave, 0, 160), Piece(cave, 16, 160), Piece(cave, 32, 160), Piece(cave, 48, 160) },
            Piece(cave, 16, 96));
        // 효과 조각(2026-12-09 효과 목업 "이대로 구현", 2026-12-10 "이대로 진행"): Particles.png 8×8, 줄 6개 × 크기 5단계. 마력 조각은 Items의 수정.
        Texture2D particles = Sheet("No-Background/Particles.png");
        HabitatArtPiece[] fx = new HabitatArtPiece[6 * 5];
        for (int row = 0; row < 6; row++)
        {
            for (int size = 0; size < 5; size++) fx[row * 5 + size] = Piece(particles, size * 8, row * 8, 8, 8);
        }

        art.FillFx(fx, Piece(Sheet("No-Background/Items.png"), 32, 240));
        // 시설 강화 · 빈 모습(2026-12-10 사용자 A안, 목업 habitat-facility-upgrade-look-20261210): 금빛 수정 · 앞줄 버섯 · 돌무더기 둘.
        Texture2D caveArt = Sheet("No-Background/Cave.png");
        art.FillUpgradeLook(Piece(caveArt, 64, 176), Piece(caveArt, 0, 192), new[] { Piece(caveArt, 80, 16), Piece(caveArt, 96, 16) });
        // 영웅 상태 동작(2026-12-10 사용자 ①~⑤, 목업 habitat-hero-motion-20261210). 시트 줄: 묶음 위 +48 지침, +96 다침, +144 환호.
        // 묶음 위치는 채굴(곡괭이) 480 · 채집(맨손) 0 · 전투(활) 720. 머리 위 조각은 시트 오른쪽(256부터)의 혼란 점 · 다침 조각.
        Texture2D heroSheet = Sheet("No-Background/Heroes.png");
        int[] heroBlocks = { 480, 0, 720 };
        HabitatArtPiece[] heroWait = new HabitatArtPiece[heroBlocks.Length * 2];
        HabitatArtPiece[] heroCheer = new HabitatArtPiece[heroBlocks.Length * 3];
        for (int purpose = 0; purpose < heroBlocks.Length; purpose++)
        {
            for (int frame = 0; frame < 2; frame++) heroWait[purpose * 2 + frame] = Piece(heroSheet, frame * 16, heroBlocks[purpose] + 48);
            for (int frame = 0; frame < 3; frame++) heroCheer[purpose * 3 + frame] = Piece(heroSheet, frame * 16, heroBlocks[purpose] + 144);
        }

        art.FillHeroMotions(heroWait, heroCheer,
            new[] { Piece(heroSheet, 0, 720 + 96), Piece(heroSheet, 16, 720 + 96) },
            new[] { Piece(heroSheet, 320, 32), Piece(heroSheet, 336, 32), Piece(heroSheet, 352, 32) },
            new[] { Piece(heroSheet, 256, 96), Piece(heroSheet, 272, 96), Piece(heroSheet, 288, 96) });
        // 일꾼 종류(2026-12-10 사용자, 목업 habitat-worker-kinds-20261210): 골렘 갈색 → 회색, 꽃눈 초록 → 푸른색. 몬스터 시트 3장면씩.
        art.FillWorkerKinds(
            new[] { Piece(monsters, 0, 112), Piece(monsters, 16, 112), Piece(monsters, 32, 112) },
            new[] { Piece(monsters, 64, 112), Piece(monsters, 80, 112), Piece(monsters, 96, 112) },
            new[] { Piece(monsters, 64, 32), Piece(monsters, 80, 32), Piece(monsters, 96, 32) },
            new[] { Piece(monsters, 0, 32), Piece(monsters, 16, 32), Piece(monsters, 32, 32) });
        // 장식(2026-12-10 사용자 "꾸미기 장식"): 촛불 · 모닥불은 4장면으로 타오른다.
        Texture2D dungeonSheet = Sheet("No-Background/Dungeon.png");
        art.FillDecorations(
            new[] { Piece(dungeonSheet, 0, 288), Piece(dungeonSheet, 16, 288), Piece(dungeonSheet, 32, 288), Piece(dungeonSheet, 48, 288) },
            new[] { Piece(cave, 0, 128) },
            new[] { Piece(dungeonSheet, 0, 128) },
            new[] { Piece(cave, 0, 144), Piece(cave, 16, 144), Piece(cave, 32, 144), Piece(cave, 48, 144) },
            new[] { Piece(dungeonSheet, 0, 144) });
        // 테마 장식 세트(2026-12-14 사용자, 케주얼 전환 14-1, 목업 habitat-theme-decor-mockup-20261214): 테마 팩의 한 칸짜리 소품 한 장면씩.
        Texture2D frozen = SheetAt(HabitatCaveSkin.FrozenSheet);
        Texture2D magma = SheetAt(HabitatCaveSkin.MagmaSheet);
        Texture2D haunted = SheetAt(HabitatCaveSkin.HauntedSheet);
        art.FillThemeDecorations(new[]
        {
            Piece(frozen, 95, 16, 18, 16), Piece(frozen, 97, 191, 7, 15), Piece(frozen, 2, 400, 11, 15), Piece(frozen, 1, 416, 14, 17),
            Piece(magma, 95, 16, 18, 16), Piece(magma, 128, 175, 16, 19), Piece(magma, 0, 367, 16, 16), Piece(magma, 0, 465, 16, 15),
            Piece(haunted, 1, 273, 14, 14), Piece(haunted, 1, 319, 14, 17), Piece(haunted, 2, 335, 12, 18), Piece(haunted, 0, 352, 10, 9)
        });
        Texture2D challenger = BakeChallenger(Sheet("No-Background/Heroes.png"));
        art.FillChallenger(new[]
        {
            Piece(challenger, 0, 0, ChallengerFrame, ChallengerFrame),
            Piece(challenger, ChallengerFrame, 0, ChallengerFrame, ChallengerFrame),
            Piece(challenger, ChallengerFrame * 2, 0, ChallengerFrame, ChallengerFrame)
        });
        EditorUtility.SetDirty(art);
        AssetDatabase.SaveAssetIfDirty(art);
        return art;
    }

    private static HabitatArtPiece[] WaterSlices(Texture2D water)
    {
        HabitatArtPiece[] slices = new HabitatArtPiece[9];
        for (int i = 0; i < 9; i++) slices[i] = Piece(water, i % 3 * 16, i / 3 * 16);
        return slices;
    }

    // 동굴 벽(회색은 시트 0,48부터, 갈색은 0,0부터 16칸 격자). 번호는 이웃 벽 방향 합(북 1 · 동 2 · 남 4 · 서 8), 없는 조합은 가장 가까운 모양으로 둔다.
    private static HabitatArtPiece[] CaveWalls(Texture2D cave, int baseY)
    {
        Vector2Int[] cells =
        {
            new Vector2Int(5, 0), new Vector2Int(0, 2), new Vector2Int(3, 2), new Vector2Int(2, 1),
            new Vector2Int(1, 2), new Vector2Int(4, 1), new Vector2Int(2, 0), new Vector2Int(0, 1),
            new Vector2Int(3, 1), new Vector2Int(4, 2), new Vector2Int(3, 0), new Vector2Int(5, 0),
            new Vector2Int(4, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(5, 0)
        };
        HabitatArtPiece[] walls = new HabitatArtPiece[cells.Length];
        for (int mask = 0; mask < cells.Length; mask++) walls[mask] = Piece(cave, cells[mask].x * 16, baseY + cells[mask].y * 16);
        return walls;
    }

    private static Texture2D Sheet(string name) => SheetAt(ArtSheets + name);

    private static Texture2D SheetAt(string path)
    {
        // 픽셀 그림이 흐려지지 않게 시트는 점 필터로 가져온다(Cave.png와 같게).
        if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.filterMode != FilterMode.Point)
        {
            importer.filterMode = FilterMode.Point;
            importer.SaveAndReimport();
        }

        Texture2D sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (sheet == null) throw new InvalidOperationException("그림 시트가 없습니다: " + path);
        return sheet;
    }

    private const string ChallengerPath = "Assets/04.Sprites/Habitat/HabitatChallenger.png";
    private const int ChallengerFrame = 18;
    private const int ChallengerHeroTop = 960;

    // 도전 모험가(2026-12-10 사용자 C안 "검 + 윤곽선 + 크게"): 검 든 영웅(첫 색)의 서 있는 장면 3개에 1픽셀 흰 윤곽선을 둘러 한 장으로 굽는다.
    // 팩 원본은 읽기만 한다. 원본은 읽기 불가 시트라 렌더 텍스처로 옮겨 읽는다.
    private static Texture2D BakeChallenger(Texture2D heroes)
    {
        RenderTexture rt = RenderTexture.GetTemporary(heroes.width, heroes.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        Graphics.Blit(heroes, rt);
        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;
        Texture2D source = new Texture2D(heroes.width, heroes.height, TextureFormat.RGBA32, false);
        source.ReadPixels(new Rect(0, 0, heroes.width, heroes.height), 0, 0);
        source.Apply();
        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);

        const int frames = 3;
        Texture2D baked = new Texture2D(ChallengerFrame * frames, ChallengerFrame, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[baked.width * baked.height];
        Color32 outline = HudPalette.HabitatCream;
        for (int frame = 0; frame < frames; frame++)
        {
            for (int y = -1; y <= 16; y++)
            {
                for (int x = -1; x <= 16; x++)
                {
                    Color32 color = HeroPixel(source, frame * 16 + x, y, frame * 16);
                    if (color.a < 26)
                    {
                        bool edge = HeroPixel(source, frame * 16 + x + 1, y, frame * 16).a >= 26 || HeroPixel(source, frame * 16 + x - 1, y, frame * 16).a >= 26
                            || HeroPixel(source, frame * 16 + x, y + 1, frame * 16).a >= 26 || HeroPixel(source, frame * 16 + x, y - 1, frame * 16).a >= 26;
                        if (!edge) continue;
                        color = outline;
                    }

                    pixels[(y + 1) * baked.width + frame * ChallengerFrame + x + 1] = color;
                }
            }
        }

        baked.SetPixels32(pixels);
        baked.Apply();
        UiKit.EnsureFolder("Assets/04.Sprites/Habitat");
        File.WriteAllBytes(ChallengerPath, baked.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(source);
        UnityEngine.Object.DestroyImmediate(baked);
        AssetDatabase.ImportAsset(ChallengerPath, ImportAssetOptions.ForceUpdate);
        if (AssetImporter.GetAtPath(ChallengerPath) is TextureImporter importer)
        {
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Texture2D>(ChallengerPath);
    }

    // x는 시트 왼쪽부터, y는 장면 아래부터 센다. 장면(16칸) 밖은 투명이다.
    private static Color32 HeroPixel(Texture2D source, int x, int y, int frameLeft)
    {
        if (x < frameLeft || x >= frameLeft + 16 || y < 0 || y >= 16) return new Color32(0, 0, 0, 0);
        return source.GetPixel(x, source.height - ChallengerHeroTop - 16 + y);
    }

    private static HabitatArtPiece Piece(Texture2D sheet, int x, int y, int width = 16, int height = 16) => new HabitatArtPiece(sheet, new RectInt(x, y, width, height));

    public static void BuildPrefab()
    {
        GameObject rootObject = UiKit.Canvas("HabitatScreen", SortingOrder);
        RectTransform root = UiKit.Fill(UiKit.Rect("Root", rootObject.transform));

        // 노드를 따라다니는 버튼 · 쪽지는 맨 아래(먼저)에 두어 창이 덮게 한다.
        BuildNodeOverlay(rootObject, root);
        BuildHud(rootObject, root);
        BuildGoal(rootObject, root);
        BuildModeBar(rootObject, root);
        BuildNotice(rootObject, root);
        BuildTutorialCard(rootObject, root);
        BuildFacilityPanel(rootObject, root);
        BuildInstallPanel(rootObject, root);
        BuildCampPanel(rootObject, root);
        HabitatSettingsPanelView settingsPanel = BuildSettingsPanel(rootObject, root);

        UiEscapeRouter router = rootObject.AddComponent<UiEscapeRouter>();
        // 위에 그려지는 창부터: 설정 → 설치 · 야영지 패널 → 칸 그리드 모드 → 시설 패널 → 설치 쪽지.
        UiKit.WireArray(router, "windows", new Object[]
        {
            settingsPanel,
            rootObject.GetComponent<HabitatInstallView>(),
            rootObject.GetComponent<HabitatCampView>(),
            rootObject.GetComponent<HabitatModeBarView>(),
            rootObject.GetComponent<HabitatFacilityPanelView>(),
            rootObject.GetComponent<HabitatNodeOverlayView>()
        });

        UiKit.EnsureFolder("Assets/03.Prefabs/UI/Habitat");
        HabitatSignSkin.ApplyButtonFaces(rootObject);
        HabitatSignSkin.ApplyTextOutline(rootObject);
        PrefabUtility.SaveAsPrefabAsset(rootObject, PrefabPath, out bool saved);
        Object.DestroyImmediate(rootObject);
        if (!saved)
            Debug.LogError($"{nameof(HabitatScreenBuilder)}: {PrefabPath} 저장 실패");
    }

    // 왼쪽 위 나무 간판(등급) · 값 판(마력 · 손님 · 다음 등급 막대), 오른쪽 위 둥근 버튼(목업 6 hud).
    private static void BuildHud(GameObject rootObject, RectTransform root)
    {
        RectTransform sign = UiKit.TopLeft(UiKit.Rect("Sign", root), 30f, 34f, 470f, 92f);
        HabitatSignSkin.Sign(sign);
        TextMeshProUGUI grade = UiKit.Text("Grade", sign, "빈 굴 · 등급 0", 34f, HudPalette.HabitatCream, TextAlignmentOptions.Center, true, true);
        UiKit.Fill(grade.rectTransform, 6f * P);

        RectTransform plate = UiKit.TopLeft(UiKit.Rect("Stats", root), 30f, 140f, 470f, 96f);
        HabitatSignSkin.Plate(plate, false);
        HabitatCaveSkin.Icon(plate, HabitatCaveSkin.IconMana, 16f, 12f, 36f);
        TextMeshProUGUI mana = Label(plate, "Mana", "0", 26f, HudPalette.HabitatMint, 60f, 10f, 120f, 40f, true);
        HabitatCaveSkin.Icon(plate, HabitatCaveSkin.IconGuest, 184f, 14f);
        TextMeshProUGUI guests = Label(plate, "Guests", "0 / 3", 22f, HudPalette.HabitatCream, 224f, 10f, 200f, 40f, true);
        TextMeshProUGUI gradeNext = Label(plate, "GradeNext", "다음 등급까지 10점", 16f, HudPalette.HabitatPeach, 16f, 56f, 200f, 28f);
        RectTransform gradeBarRect = UiKit.TopLeft(UiKit.Rect("GradeBar", plate), 220f, 58f, 236f, 24f);
        UnityEngine.UI.Image gradeBar = HabitatSignSkin.Bar(gradeBarRect);
        UnityEngine.UI.Image gradeBarFlash = HabitatSignSkin.BarFlash(gradeBarRect);

        // 등급 오름 반짝이(2026-12-10 사용자 C안): 간판 네 귀퉁이와 위 가운데. 간판과 함께 돌지 않게 root에 둔다.
        Vector2[] sparkleAt = { new Vector2(6f, 12f), new Vector2(497f, 20f), new Vector2(26f, 124f), new Vector2(480f, 124f), new Vector2(254f, 2f) };
        UnityEngine.UI.Image[] sparkles = new UnityEngine.UI.Image[sparkleAt.Length];
        for (int i = 0; i < sparkleAt.Length; i++)
            sparkles[i] = HabitatSignSkin.Sparkle(UiKit.TopLeft(UiKit.Rect("GradeSparkle", root), sparkleAt[i].x, sparkleAt[i].y, 7f * P, 7f * P));

        UiFrameButton settingsButton = HabitatSignSkin.Round(UiKit.TopRight(UiKit.Rect("SettingsButton", root), 30f, 40f, 60f, 60f), "설정");
        UiFrameButton speed = HabitatSignSkin.Round(UiKit.TopRight(UiKit.Rect("SpeedButton", root), 104f, 40f, 60f, 60f), "1배");
        UiFrameButton zoomIn = HabitatSignSkin.Round(UiKit.TopRight(UiKit.Rect("ZoomIn", root), 30f, 120f, 60f, 60f), "+");
        UiFrameButton zoomOut = HabitatSignSkin.Round(UiKit.TopRight(UiKit.Rect("ZoomOut", root), 30f, 190f, 60f, 60f), "-");
        UiFrameButton fit = HabitatSignSkin.Round(UiKit.TopRight(UiKit.Rect("Fit", root), 30f, 260f, 60f, 60f), "맞춤");

        HabitatHudView view = rootObject.AddComponent<HabitatHudView>();
        UiKit.Wire(view, "mana", mana);
        UiKit.Wire(view, "grade", grade);
        UiKit.Wire(view, "gradeNext", gradeNext);
        UiKit.Wire(view, "gradeBar", gradeBar);
        UiKit.Wire(view, "sign", sign);
        UiKit.Wire(view, "gradeBarFlash", gradeBarFlash);
        UiKit.WireArray(view, "sparkles", sparkles);
        UiKit.Wire(view, "guests", guests);
        UiKit.Wire(view, "speedButton", speed);
        UiKit.Wire(view, "settingsButton", settingsButton);

        HabitatZoomView zoom = rootObject.AddComponent<HabitatZoomView>();
        UiKit.Wire(zoom, "zoomOut", zoomOut);
        UiKit.Wire(zoom, "fit", fit);
        UiKit.Wire(zoom, "zoomIn", zoomIn);
    }

    // 잠긴 노드 가운데 열기 버튼 · 앞 노드 먼저 글자, 고른 노드 옆 설치 쪽지(목업 6 node-select). 위치는 뷰가 매 프레임 옮긴다.
    private static void BuildNodeOverlay(GameObject rootObject, RectTransform root)
    {
        RectTransform area = UiKit.Fill(UiKit.Rect("NodeOverlay", root));
        UiFrameButton[] opens = new UiFrameButton[NodeSlots];
        RectTransform[] notes = new RectTransform[NodeSlots];
        Vector2 middle = new Vector2(0.5f, 0.5f);
        for (int i = 0; i < NodeSlots; i++)
        {
            RectTransform button = UiKit.Place(UiKit.Rect($"Open{i}", area), middle, middle, middle, Vector2.zero, new Vector2(176f, 54f));
            opens[i] = UiKit.Button(button, "열기 · 100", UiKit.ButtonKind.Primary, 22f);
            HabitatCaveSkin.ButtonIcon(opens[i], HabitatCaveSkin.IconMana, 28f);
            opens[i].gameObject.SetActive(false);

            RectTransform note = UiKit.Place(UiKit.Rect($"Locked{i}", area), middle, middle, middle, Vector2.zero, new Vector2(220f, 44f));
            UiKit.Image(note, null, new Color(HudPalette.HabitatInk.r, HudPalette.HabitatInk.g, HudPalette.HabitatInk.b, 0.87f), false);
            TextMeshProUGUI text = UiKit.Text("Text", note, "앞 노드를 먼저 열기", 17f, HudPalette.HabitatMist, TextAlignmentOptions.Center, true, true);
            UiKit.Fill(text.rectTransform);
            note.gameObject.SetActive(false);
            notes[i] = note;
        }

        RectTransform popup = UiKit.Place(UiKit.Rect("NodePopup", area), middle, middle, middle, Vector2.zero, new Vector2(300f, 200f));
        HabitatSignSkin.Dialog(popup, true);
        TextMeshProUGUI title = UiKit.Text("Title", popup, "버섯 굴", 22f, HudPalette.HabitatCream, TextAlignmentOptions.Center, true, true);
        UiKit.TopLeft(title.rectTransform, 20f, 14f, 260f, 34f);
        TextMeshProUGUI body = UiKit.Text("Body", popup, "버섯밭 1 · 일꾼 1\n놓을 수 있는 칸 90", 16f, HudPalette.HabitatPeach, TextAlignmentOptions.TopLeft, true);
        UiKit.TopLeft(body.rectTransform, 26f, 54f, 250f, 56f);
        UiFrameButton install = UiKit.Button(UiKit.TopLeft(UiKit.Rect("InstallButton", popup), 20f, 122f, 260f, 56f), "설치", UiKit.ButtonKind.Primary, 22f);
        HabitatCaveSkin.ButtonIcon(install, HabitatCaveSkin.IconMushroom, 32f);
        popup.gameObject.SetActive(false);

        HabitatNodeOverlayView view = rootObject.AddComponent<HabitatNodeOverlayView>();
        UiKit.Wire(view, "area", area);
        UiKit.WireArray(view, "openButtons", opens);
        UiKit.WireArray(view, "lockedNotes", notes);
        UiKit.Wire(view, "popup", popup);
        UiKit.Wire(view, "popupTitle", title);
        UiKit.Wire(view, "popupBody", body);
        UiKit.Wire(view, "installButton", install);
    }

    // 칸 그리드 중 위 가운데 안내 막대(목업 6 grid).
    private static void BuildModeBar(GameObject rootObject, RectTransform root)
    {
        RectTransform bar = UiKit.Place(UiKit.Rect("ModeBar", root), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(780f, 92f));
        HabitatSignSkin.Dialog(bar, true);
        UnityEngine.UI.Image icon = HabitatCaveSkin.Icon(bar, HabitatCaveSkin.IconMushroom, 26f, 18f, 56f);
        TextMeshProUGUI title = Label(bar, "Title", "버섯밭 놓기 · 35", 24f, HudPalette.HabitatCream, 96f, 14f, 560f, 34f, true);
        TextMeshProUGUI hint = Label(bar, "Hint", "밝은 칸을 누르면 놓습니다 · 오른쪽 클릭 / ESC 취소", 16f, HudPalette.HabitatPeach, 96f, 50f, 560f, 26f);
        UiFrameButton cancel = UiKit.Button(UiKit.TopRight(UiKit.Rect("CancelButton", bar), 24f, 22f, 92f, 48f), "취소", UiKit.ButtonKind.Secondary, 18f);

        HabitatModeBarView view = rootObject.AddComponent<HabitatModeBarView>();
        UiKit.Wire(view, "root", bar.gameObject);
        UiKit.Wire(view, "icon", icon);
        UiKit.Wire(view, "plantIcon", HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconMushroom));
        UiKit.Wire(view, "oreIcon", HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconCrystal));
        UiKit.WireArray(view, "workerIcons", WorkerIcons(false));
        UiKit.WireArray(view, "decorationIcons", DecorationIcons());
        UiKit.Wire(view, "clearIcon", HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconClear));
        UiKit.Wire(view, "title", title);
        UiKit.Wire(view, "hint", hint);
        UiKit.Wire(view, "cancelButton", cancel);
        bar.gameObject.SetActive(false);
    }

    private static void BuildFacilityPanel(GameObject rootObject, RectTransform root)
    {
        RectTransform panel = UiKit.TopRight(UiKit.Rect("FacilityPanel", root), RightPad, RightTop, PanelWidth, PanelHeight);
        HabitatSignSkin.Dialog(panel, true);
        TextMeshProUGUI title = HabitatSignSkin.Banner(panel, "수정 광맥", 240f);
        UiFrameButton close = HabitatSignSkin.CloseButton(panel);
        float inner = 36f;
        float width = PanelWidth - inner * 2f;
        float half = (width - 12f) / 2f;

        // 탭: 시설(지금 내용) / 도전 대결(목표 사슬 C11). 두 내용은 패널을 채우는 묶음이고, 하나만 켠다.
        UiFrameButton facilityTabButton = UiKit.Button(UiKit.TopLeft(UiKit.Rect("FacilityTabButton", panel), inner, 44f, half, 48f), "시설", UiKit.ButtonKind.Secondary, 24f);
        UiFrameButton challengeTabButton = UiKit.Button(UiKit.TopLeft(UiKit.Rect("ChallengeTabButton", panel), inner + half + 12f, 44f, half, 48f), "도전 대결", UiKit.ButtonKind.Secondary, 24f);
        RectTransform facilityTab = UiKit.Fill(UiKit.Rect("FacilityTab", panel));
        RectTransform challengeTab = UiKit.Fill(UiKit.Rect("ChallengeTab", panel));
        BuildChallengeTab(rootObject, challengeTab, inner, width, facilityTab, facilityTabButton, challengeTabButton);

        float t = TabShift;
        TextMeshProUGUI stock = Label(facilityTab, "Stock", "남은 회분 4 / 4", 20f, HudPalette.HabitatCream, inner, t + 40f, width, 30f, true);
        TextMeshProUGUI status = Label(facilityTab, "Status", "비어 있음", 16f, HudPalette.HabitatPeach, inner, t + 72f, width, 26f);

        UiFrameButton upgrade = UiKit.Button(UiKit.TopLeft(UiKit.Rect("UpgradeButton", facilityTab), inner, t + 110f, width, 50f), "강화 · 35  (0/2)", UiKit.ButtonKind.Primary, 18f);
        UiFrameButton move = UiKit.Button(UiKit.TopLeft(UiKit.Rect("MoveButton", facilityTab), inner, t + 170f, half, 46f), "옮기기", UiKit.ButtonKind.Secondary, 17f);
        UiFrameButton remove = UiKit.Button(UiKit.TopLeft(UiKit.Rect("RemoveButton", facilityTab), inner + half + 12f, t + 170f, half, 46f), "치우기 · +0", UiKit.ButtonKind.Danger, 17f);
        TextMeshProUGUI note = Label(facilityTab, "Note", "손님이 쓰는 동안은 바꿀 수 없습니다", 14f, HudPalette.HabitatMist, inner, t + 222f, width, 24f);

        TextMeshProUGUI workersHeader = Label(facilityTab, "WorkersHeader", "일꾼 0 / 3 · 힘 0 · 재생 +0%", 17f, HudPalette.HabitatGold, inner, t + 262f, width, 28f, true);
        TextMeshProUGUI[] workerNames = new TextMeshProUGUI[3];
        UiFrameButton[] unassign = new UiFrameButton[3];
        UiFrameButton[] moveWorkers = new UiFrameButton[3];
        for (int i = 0; i < workerNames.Length; i++)
        {
            float y = t + 298f + i * 62f;
            RectTransform row = UiKit.TopLeft(UiKit.Rect($"WorkerRow{i}", facilityTab), inner, y, width, 54f);
            HabitatSignSkin.Card(row, HabitatSignSkin.CardTone.Plum, false);
            workerNames[i] = Label(row, "Name", "빈 자리", 15f, HudPalette.HabitatCream, 14f, 0f, width - 180f, 54f, true);
            moveWorkers[i] = UiKit.Button(UiKit.TopRight(UiKit.Rect("MoveWorker", row), 90f, 8f, 76f, 38f), "옮기기", UiKit.ButtonKind.Secondary, 14f);
            unassign[i] = UiKit.Button(UiKit.TopRight(UiKit.Rect("Unassign", row), 8f, 8f, 76f, 38f), "빼기", UiKit.ButtonKind.Secondary, 14f);
        }

        HabitatFacilityPanelView view = rootObject.AddComponent<HabitatFacilityPanelView>();
        UiKit.Wire(view, "root", panel.gameObject);
        UiKit.Wire(view, "title", title);
        UiKit.Wire(view, "oreIcon", HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconCrystal));
        UiKit.Wire(view, "plantIcon", HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconMushroom));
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
        UiKit.WireArray(view, "moveWorkerButtons", moveWorkers);
        panel.gameObject.SetActive(false);
    }

    // 도전 탭(2026-12-10 목업 "이 배치로 시작"): 단계 고르기 · 우리 힘 : 상대 힘 · 규칙 · 보상 · 최종 버튼 · 상태 한 줄. 버튼과 칸 크기는 문구와 상관없이 고정이다.
    private static void BuildChallengeTab(GameObject rootObject, RectTransform tab, float inner, float width,
        RectTransform facilityTab, UiFrameButton facilityTabButton, UiFrameButton challengeTabButton)
    {
        Label(tab, "StageHeader", "단계 고르기", 24f, HudPalette.HabitatPeach, inner, 102f, width, 30f);
        // 단계 7개(2026-12-10 사용자 "목표 3개 + 최종 도전")는 두 줄: 위 1 ~ 4단계, 아래 5 · 6단계 · 용사. 버튼 폭은 두 줄이 같다.
        UiFrameButton[] stages = new UiFrameButton[HabitatChallengeRules.StageCount];
        const int perRow = 4;
        float stageWidth = (width - 8f * (perRow - 1)) / perRow;
        for (int i = 0; i < stages.Length; i++)
        {
            int row = i / perRow;
            int column = i % perRow;
            int rowCount = Mathf.Min(perRow, stages.Length - row * perRow);
            float rowLeft = inner + (width - (rowCount * stageWidth + 8f * (rowCount - 1))) / 2f;
            stages[i] = UiKit.Button(UiKit.TopLeft(UiKit.Rect($"Stage{i + 1}", tab), rowLeft + column * (stageWidth + 8f), 132f + row * 68f, stageWidth, 64f), $"{HabitatNodeNames.ChallengeName(i + 1)}\n목표 {i + 1}", UiKit.ButtonKind.Secondary, 24f);
            stages[i].Label.textWrappingMode = TextWrappingModes.Normal;
            stages[i].Label.overflowMode = TextOverflowModes.Overflow;
        }

        float cardWidth = (width - 16f) / 2f;
        TextMeshProUGUI ours = PowerCard(tab, "OurCard", "우리 힘", inner, cardWidth);
        TextMeshProUGUI enemy = PowerCard(tab, "EnemyCard", "상대 힘", inner + cardWidth + 16f, cardWidth);
        TextMeshProUGUI colon = UiKit.Text("Colon", tab, ":", 24f, HudPalette.HabitatGold, TextAlignmentOptions.Center, false, true);
        UiKit.TopLeft(colon.rectTransform, inner + cardWidth, 298f, 16f, 30f);

        TextMeshProUGUI rule = UiKit.Text("Rule", tab, "같으면 반반 · 지면 일꾼 하나 쉼", 24f, HudPalette.HabitatMist, TextAlignmentOptions.Center, false, true);
        UiKit.TopLeft(rule.rectTransform, inner, 362f, width, 30f);
        TextMeshProUGUI reward = UiKit.Text("Reward", tab, "이기면 마력 600 · 등급 +20점\n일꾼 경험 +10 · 승리 +1", 24f, HudPalette.HabitatCream, TextAlignmentOptions.Center);
        UiKit.TopLeft(reward.rectTransform, inner, 394f, width, 72f);
        UiFrameButton call = UiKit.Button(UiKit.TopLeft(UiKit.Rect("CallButton", tab), inner, 472f, width, 56f), "도전 부르기 · 300", UiKit.ButtonKind.Primary, 24f);
        TextMeshProUGUI status = UiKit.Text("Status", tab, "지금 부를 수 있음 · 부르면 취소 안 됨", 24f, HudPalette.HabitatMint, TextAlignmentOptions.Center);
        UiKit.TopLeft(status.rectTransform, inner, 536f, width, 64f);

        HabitatChallengePanelView view = rootObject.AddComponent<HabitatChallengePanelView>();
        UiKit.Wire(view, "facilityTab", facilityTab.gameObject);
        UiKit.Wire(view, "challengeTab", tab.gameObject);
        UiKit.Wire(view, "facilityTabButton", facilityTabButton);
        UiKit.Wire(view, "challengeTabButton", challengeTabButton);
        UiKit.WireArray(view, "stageButtons", stages);
        UiKit.Wire(view, "ourPower", ours);
        UiKit.Wire(view, "enemyPower", enemy);
        UiKit.Wire(view, "rule", rule);
        UiKit.Wire(view, "reward", reward);
        UiKit.Wire(view, "callButton", call);
        UiKit.Wire(view, "status", status);
        tab.gameObject.SetActive(false);
    }

    // 힘 카드: 위에 이름, 아래에 큰 숫자. 숫자 칸만 돌려준다.
    private static TextMeshProUGUI PowerCard(RectTransform tab, string name, string caption, float x, float width)
    {
        RectTransform card = UiKit.TopLeft(UiKit.Rect(name, tab), x, 272f, width, 84f);
        HabitatSignSkin.Card(card, HabitatSignSkin.CardTone.Plum, false);
        TextMeshProUGUI title = UiKit.Text("Caption", card, caption, 24f, HudPalette.HabitatPeach, TextAlignmentOptions.Center, false, true);
        UiKit.TopLeft(title.rectTransform, 0f, 4f, width, 30f);
        TextMeshProUGUI value = UiKit.Text("Value", card, "0", 48f, HudPalette.HabitatMint, TextAlignmentOptions.Center, false, true);
        UiKit.TopLeft(value.rectTransform, 0f, 32f, width, 48f);
        return value;
    }

    // 종류별 일꾼 아이콘: 슬라임 · 골렘 · 꽃눈 순서(HabitatWorkerKind).
    private static Sprite[] WorkerIcons(bool evolved)
    {
        return evolved
            ? new[] { HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconSlimeEvolved), HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconGolemEvolved), HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconFlowerEvolved) }
            : new[] { HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconSlime), HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconGolem), HabitatCaveSkin.LoadIcon(HabitatCaveSkin.IconFlower) };
    }

    // 장식 아이콘: HabitatDecorationKind 번호 순서(테마 세트 포함).
    private static Sprite[] DecorationIcons()
    {
        Sprite[] sprites = new Sprite[Enum.GetValues(typeof(HabitatDecorationKind)).Length];
        for (int i = 0; i < sprites.Length; i++) sprites[i] = HabitatCaveSkin.LoadIcon(HabitatCaveSkin.DecorationIcon((HabitatDecorationKind)i));
        return sprites;
    }

    // 설치 패널: 탭 "시설·일꾼" · "장식"(2026-12-10 사용자). 시설 탭은 위 줄 버섯밭 · 수정 광맥, 아래 줄 슬라임 · 골렘 · 꽃눈(목업 6 install-panel, "두 줄").
    // 장식 탭은 세트 줄(기본 · 얼음 · 용암 · 무덤) 아래 2줄 × 3칸이고, 마지막 칸은 치우기다(2026-12-14 사용자 "가: 세트 줄", 목업 habitat-theme-decor-tab-20261214).
    private static void BuildInstallPanel(GameObject rootObject, RectTransform root)
    {
        const float cardWidth = 176f;
        const float cardHeight = 180f;
        const float cardStep = 190f;
        const float firstRowTop = 108f;
        const float secondRowTop = 300f;
        RectTransform panel = UiKit.TopRight(UiKit.Rect("InstallPanel", root), RightPad, RightTop, WideWidth, 640f);
        HabitatSignSkin.Dialog(panel, true);
        TextMeshProUGUI title = HabitatSignSkin.Banner(panel, "설치 · 버섯 굴", 300f);
        UiFrameButton close = HabitatSignSkin.CloseButton(panel);

        float inner = 42f;
        float half = (WideWidth - inner * 2f - 12f) / 2f;
        UiFrameButton facilityTabButton = UiKit.Button(UiKit.TopLeft(UiKit.Rect("FacilityTabButton", panel), inner, 44f, half, 48f), "시설·일꾼", UiKit.ButtonKind.Secondary, 22f);
        UiFrameButton decorationTabButton = UiKit.Button(UiKit.TopLeft(UiKit.Rect("DecorationTabButton", panel), inner + half + 12f, 44f, half, 48f), "장식", UiKit.ButtonKind.Secondary, 22f);
        RectTransform facilityTab = UiKit.Fill(UiKit.Rect("FacilityTab", panel));
        RectTransform decorationTab = UiKit.Fill(UiKit.Rect("DecorationTab", panel));

        string[] icons = { HabitatCaveSkin.IconMushroom, HabitatCaveSkin.IconCrystal, HabitatCaveSkin.IconSlime, HabitatCaveSkin.IconGolem, HabitatCaveSkin.IconFlower };
        string[] names = { "버섯밭", "수정 광맥", "슬라임", "골렘", "꽃눈" };
        UiFrameButton[] cards = new UiFrameButton[icons.Length];
        TextMeshProUGUI[] costs = new TextMeshProUGUI[icons.Length];
        TextMeshProUGUI[] notes = new TextMeshProUGUI[icons.Length];
        CanvasGroup[] groups = new CanvasGroup[icons.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            // 위 줄 2장은 가운데로 모으고, 아래 줄 3장은 예전 한 줄 자리 그대로.
            bool facilityRow = i < 2;
            float left = facilityRow ? inner + cardStep / 2f + i * cardStep : inner + (i - 2) * cardStep;
            cards[i] = InstallCard(facilityTab, $"Card{i}", icons[i], names[i], left, facilityRow ? firstRowTop : secondRowTop, cardWidth, cardHeight, out costs[i], out notes[i], out groups[i], out _, out _);
        }

        // 세트 줄: 버튼 132 × 40, 간격 140. 카드는 높이 164로 줄여 그 아래에 둔다.
        const float setTop = 104f;
        const float setWidth = 132f;
        const float setStep = 140f;
        const float decorTop = 156f;
        const float decorHeight = 164f;
        const float decorRowStep = 176f;
        UiFrameButton[] setButtons = new UiFrameButton[HabitatDecorationRules.SetCount];
        for (int i = 0; i < setButtons.Length; i++)
            setButtons[i] = UiKit.Button(UiKit.TopLeft(UiKit.Rect($"DecorSet{i}", decorationTab), inner + i * setStep, setTop, setWidth, 40f), HabitatNodeNames.DecorationSetName(i), UiKit.ButtonKind.Secondary, 18f);

        string[] decorationIcons = { HabitatCaveSkin.IconCandle, HabitatCaveSkin.IconPot, HabitatCaveSkin.IconBookshelf, HabitatCaveSkin.IconCampfire, HabitatCaveSkin.IconChest, HabitatCaveSkin.IconClear };
        string[] decorationNames = { "촛불", "항아리", "책장", "모닥불", "보물상자", "치우기" };
        UiFrameButton[] decorationCards = new UiFrameButton[decorationIcons.Length];
        TextMeshProUGUI[] decorationCosts = new TextMeshProUGUI[decorationIcons.Length];
        TextMeshProUGUI[] decorationLabels = new TextMeshProUGUI[decorationIcons.Length];
        UnityEngine.UI.Image[] decorationCardIcons = new UnityEngine.UI.Image[decorationIcons.Length];
        for (int i = 0; i < decorationCards.Length; i++)
        {
            bool clear = i == decorationCards.Length - 1;
            float left = inner + i % 3 * cardStep;
            decorationCards[i] = InstallCard(decorationTab, $"DecorCard{i}", decorationIcons[i], decorationNames[i], left, decorTop + i / 3 * decorRowStep, cardWidth, decorHeight,
                out decorationCosts[i], out TextMeshProUGUI note, out _, out decorationCardIcons[i], out decorationLabels[i], true);
            note.SetText(clear ? "장식을 누름" : "빈 바닥 한 칸");
            if (!clear) continue;
            decorationCosts[i].SetText("환불 없음");
            decorationCosts[i].color = HudPalette.Warn;
        }

        // 장식 카드가 496까지 내려와 안내 · 닫기를 조금 내렸다(2026-12-14).
        TextMeshProUGUI guide = UiKit.Text("Guide", panel, "고른 뒤 굴의 밝은 칸을 누르세요", 18f, HudPalette.HabitatCream, TextAlignmentOptions.Center, true, true);
        UiKit.TopLeft(guide.rectTransform, 40f, 504f, WideWidth - 80f, 26f);
        TextMeshProUGUI guide2 = UiKit.Text("Guide2", panel, "놓을 수 없는 칸은 어둡게 보입니다", 16f, HudPalette.HabitatMist, TextAlignmentOptions.Center, false, true);
        UiKit.TopLeft(guide2.rectTransform, 40f, 530f, WideWidth - 80f, 24f);
        UiFrameButton bottomClose = UiKit.Button(UiKit.TopLeft(UiKit.Rect("BottomClose", panel), 60f, 564f, WideWidth - 120f, 50f), "닫기", UiKit.ButtonKind.Secondary, 20f);

        HabitatInstallView view = rootObject.AddComponent<HabitatInstallView>();
        UiKit.Wire(view, "root", panel.gameObject);
        UiKit.Wire(view, "title", title);
        UiKit.WireArray(view, "cards", cards);
        UiKit.WireArray(view, "costs", costs);
        UiKit.WireArray(view, "notes", notes);
        UiKit.WireArray(view, "cardGroups", groups);
        UiKit.Wire(view, "closeButton", close);
        UiKit.Wire(view, "bottomCloseButton", bottomClose);
        UiKit.Wire(view, "facilityTab", facilityTab.gameObject);
        UiKit.Wire(view, "decorationTab", decorationTab.gameObject);
        UiKit.Wire(view, "facilityTabButton", facilityTabButton);
        UiKit.Wire(view, "decorationTabButton", decorationTabButton);
        UiKit.WireArray(view, "decorationCards", decorationCards);
        UiKit.WireArray(view, "decorationCosts", decorationCosts);
        UiKit.WireArray(view, "decorationLabels", decorationLabels);
        UiKit.WireArray(view, "decorationCardIcons", decorationCardIcons);
        UiKit.WireArray(view, "decorationSetButtons", setButtons);
        UiKit.WireArray(view, "decorationIcons", DecorationIcons());
        decorationTab.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);
    }

    // 설치 카드 하나: 아이콘 · 이름 · 값 · 설명.
    // compact는 높이 164 장식 카드(2026-12-14 세트 줄)다. 아이콘 · 글을 조금씩 올린다.
    private static UiFrameButton InstallCard(RectTransform parent, string name, string icon, string label, float left, float top, float width, float height,
        out TextMeshProUGUI cost, out TextMeshProUGUI note, out CanvasGroup group, out UnityEngine.UI.Image iconImage, out TextMeshProUGUI title, bool compact = false)
    {
        RectTransform card = UiKit.TopLeft(UiKit.Rect(name, parent), left, top, width, height);
        UiFrameButton button = UiKit.Button(card, string.Empty, UiKit.ButtonKind.Secondary, 14f);
        UnityEngine.UI.Image face = (UnityEngine.UI.Image)button.Button.targetGraphic;
        Object.DestroyImmediate(face);
        HabitatSignSkin.Card(card, HabitatSignSkin.CardTone.Plum, true);
        button.Button.targetGraphic = card.GetComponent<UnityEngine.UI.Image>();
        Transform outline = card.Find("Outline");
        if (outline != null) Object.DestroyImmediate(outline.gameObject);
        group = card.gameObject.AddComponent<CanvasGroup>();
        float iconSize = compact ? 56f : 60f;
        iconImage = HabitatCaveSkin.Icon(card, icon, (width - iconSize) / 2f, compact ? 8f : 12f, iconSize);
        title = UiKit.Text("Name", card, label, 22f, HudPalette.HabitatCream, TextAlignmentOptions.Center, true, true);
        UiKit.TopLeft(title.rectTransform, 0f, compact ? 66f : 76f, width, 30f);
        cost = UiKit.Text("Cost", card, "35", 20f, HudPalette.HabitatMint, TextAlignmentOptions.Center, true, true);
        UiKit.TopLeft(cost.rectTransform, 0f, compact ? 94f : 106f, width, 28f);
        note = UiKit.Text("Note", card, "이 굴에 놓기", 15f, HudPalette.HabitatPeach, TextAlignmentOptions.Center, true, true);
        UiKit.TopLeft(note.rectTransform, 0f, compact ? 128f : 144f, width, 26f);
        return button;
    }

    // 야영지 패널: 손님 · 손님 부르기 · 일꾼 목록(목업 6 camp). 줄은 실행 중에 틀을 복제해 늘린다.
    private static void BuildCampPanel(GameObject rootObject, RectTransform root)
    {
        const float height = 640f;
        RectTransform panel = UiKit.TopRight(UiKit.Rect("CampPanel", root), RightPad, RightTop, WideWidth, height);
        HabitatSignSkin.Dialog(panel, true);
        HabitatSignSkin.Banner(panel, "야영지", 200f);
        UiFrameButton close = HabitatSignSkin.CloseButton(panel);
        float inner = 40f;
        float width = WideWidth - inner * 2f;

        TextMeshProUGUI guests = Label(panel, "Guests", "손님 0 / 3 · 3초 뒤 손님", 20f, HudPalette.HabitatCream, inner, 46f, width, 30f, true);
        UiFrameButton call = UiKit.Button(UiKit.TopLeft(UiKit.Rect("CallButton", panel), inner, 84f, width, 62f), "손님 부르기 · 300", UiKit.ButtonKind.Primary, 20f);
        HabitatCaveSkin.ButtonIcon(call, HabitatCaveSkin.IconCall, 32f);
        TextMeshProUGUI count = Label(panel, "Count", "일꾼 0명", 20f, HudPalette.HabitatGold, inner, 162f, width, 30f, true);

        RectTransform area = UiKit.TopLeft(UiKit.Rect("List", panel), inner, 198f, width, height - 238f);
        UiKit.ScrollArea(area, out RectTransform content);
        UnityEngine.UI.VerticalLayoutGroup layout = content.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childControlHeight = true;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;

        TextMeshProUGUI empty = Label(area, "Empty", "일꾼이 없습니다. 굴의 설치에서 슬라임을 들이세요", 15f, HudPalette.HabitatMist, 8f, 8f, width - 24f, 28f);
        HabitatWorkerRowView template = BuildWorkerRow(content, width - 12f);

        HabitatCampView view = rootObject.AddComponent<HabitatCampView>();
        UiKit.Wire(view, "root", panel.gameObject);
        UiKit.Wire(view, "guests", guests);
        UiKit.Wire(view, "callButton", call);
        UiKit.Wire(view, "count", count);
        UiKit.Wire(view, "content", content);
        UiKit.Wire(view, "rowTemplate", template);
        UiKit.Wire(view, "empty", empty);
        UiKit.Wire(view, "closeButton", close);
        panel.gameObject.SetActive(false);
    }

    private static HabitatWorkerRowView BuildWorkerRow(RectTransform content, float width)
    {
        RectTransform row = UiKit.TopLeft(UiKit.Rect("WorkerRowTemplate", content), 0f, 0f, width, WorkerRowHeight);
        UnityEngine.UI.LayoutElement element = row.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
        element.preferredHeight = WorkerRowHeight;
        element.minHeight = WorkerRowHeight;
        HabitatSignSkin.Card(row, HabitatSignSkin.CardTone.Plum, false);
        UnityEngine.UI.Image icon = HabitatCaveSkin.Icon(row, HabitatCaveSkin.IconSlime, 14f, 22f, 52f);
        // 위 세 줄은 옮기기 단추(오른쪽에서 152 + 96) 앞에서 끝난다. 248이면 단추가 오른쪽 28을 덮었다(2026-12-14 글 잘림 점검).
        // 218은 가장 긴 "시설 없음 · 일하지 않음"(218)까지 든다.
        TextMeshProUGUI title = Label(row, "Title", "일꾼 1 · 레벨 1", 19f, HudPalette.HabitatCream, 80f, 10f, width - 330f, 28f, true);
        TextMeshProUGUI status = Label(row, "Status", "버섯밭", 15f, HudPalette.HabitatPeach, 80f, 40f, width - 330f, 24f, true);
        TextMeshProUGUI stats = Label(row, "Stats", "힘 10 · 재생 +10%", 13f, HudPalette.HabitatMist, 80f, 66f, width - 330f, 26f);
        TextMeshProUGUI progress = Label(row, "Progress", "경험 0/30 · 진화까지 승리 0/5", 13f, HudPalette.HabitatMist, 80f, 94f, width - 104f, 26f);
        UiFrameButton move = UiKit.Button(UiKit.TopRight(UiKit.Rect("MoveButton", row), 152f, 24f, 96f, 52f), "옮기기", UiKit.ButtonKind.Secondary, 16f);
        UiFrameButton level = UiKit.Button(UiKit.TopRight(UiKit.Rect("LevelButton", row), 14f, 24f, 130f, 52f), "레벨 · 25", UiKit.ButtonKind.Primary, 18f);

        HabitatWorkerRowView view = row.gameObject.AddComponent<HabitatWorkerRowView>();
        UiKit.Wire(view, "title", title);
        UiKit.Wire(view, "icon", icon);
        UiKit.WireArray(view, "kindIcons", WorkerIcons(false));
        UiKit.WireArray(view, "evolvedIcons", WorkerIcons(true));
        UiKit.Wire(view, "stats", stats);
        UiKit.Wire(view, "status", status);
        UiKit.Wire(view, "progress", progress);
        UiKit.Wire(view, "moveButton", move);
        UiKit.Wire(view, "levelButton", level);
        row.gameObject.SetActive(false);
        return view;
    }

    // 값 판 아래 첫 성장 목표 줄(F1). 클릭을 막지 않는다.
    private static void BuildGoal(GameObject rootObject, RectTransform root)
    {
        // 목표 사슬은 조건이 둘이라 두 줄(2026-12-10 도전 목업).
        RectTransform card = UiKit.TopLeft(UiKit.Rect("Goal", root), 30f, 248f, 470f, 76f);
        HabitatSignSkin.Plate(card, false);
        HabitatCaveSkin.Icon(card, HabitatCaveSkin.IconGoal, 12f, 26f, 24f);
        TextMeshProUGUI text = UiKit.Text("Text", card, "목표 1/5 · 등급 5 (0/5)\n진화 일꾼 1 (0/1)", 24f, HudPalette.HabitatCream, TextAlignmentOptions.MidlineLeft);
        UiKit.TopLeft(text.rectTransform, 44f, 0f, 414f, 76f);
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;

        HabitatGoalView view = rootObject.AddComponent<HabitatGoalView>();
        UiKit.Wire(view, "text", text);
    }

    // 위 가운데(안내 막대 아래) 한 줄 알림과 왼쪽 소식판. 클릭을 막지 않는다.
    private static void BuildNotice(GameObject rootObject, RectTransform root)
    {
        RectTransform card = UiKit.Place(UiKit.Rect("Notice", root), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(560f, 48f));
        HabitatSignSkin.Plate(card, false);
        CanvasGroup group = card.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        TextMeshProUGUI text = UiKit.Text("Text", card, "등급 1 · 손님 최대 4명", 18f, HudPalette.HabitatGold, TextAlignmentOptions.Center, true, true);
        UiKit.Fill(text.rectTransform);

        // 소식판: 목표 카드 아래 최근 4줄(2026-12-14 사용자 "가: 왼쪽 소식판", 목업 habitat-news-log-20261214). 클릭을 막지 않는다.
        // 긴 줄이 잘려 560 폭으로 넓히고 일지에는 짧은 글을 남긴다(사용자 "560 폭 + 일지용 짧은 글", 목업 habitat-news-log-fit-ingame-20261214).
        // 글자는 픽셀 글꼴 규칙(12의 배수, 최소 24)대로 24다. 시간 칸 108은 "123시간 전"(104)까지, 글 칸 420은 가장 긴 짧은 글(용사 조합 안내 418)까지 든다.
        RectTransform board = UiKit.TopLeft(UiKit.Rect("News", root), 30f, 340f, 560f, 150f);
        HabitatSignSkin.Plate(board, false);
        TextMeshProUGUI[] newsTimes = new TextMeshProUGUI[HabitatNewsRules.Kept];
        TextMeshProUGUI[] newsLines = new TextMeshProUGUI[HabitatNewsRules.Kept];
        for (int i = 0; i < newsLines.Length; i++)
        {
            float top = 14f + i * 31f;
            newsTimes[i] = UiKit.Text($"Time{i}", board, "8분 전", 24f, HudPalette.HabitatMist, TextAlignmentOptions.MidlineLeft);
            UiKit.TopLeft(newsTimes[i].rectTransform, 16f, top, 108f, 30f);
            newsLines[i] = UiKit.Text($"Line{i}", board, "일꾼 3 진화 · 힘이 크게 오릅니다", 24f, HudPalette.HabitatCream, TextAlignmentOptions.MidlineLeft);
            UiKit.TopLeft(newsLines[i].rectTransform, 128f, top, 420f, 30f);
            newsLines[i].textWrappingMode = TextWrappingModes.NoWrap;
            newsLines[i].overflowMode = TextOverflowModes.Ellipsis;
        }

        HabitatNoticeView view = rootObject.AddComponent<HabitatNoticeView>();
        UiKit.Wire(view, "group", group);
        UiKit.Wire(view, "text", text);
        UiKit.Wire(view, "newsRoot", board.gameObject);
        UiKit.WireArray(view, "newsTimes", newsTimes);
        UiKit.WireArray(view, "newsLines", newsLines);
        board.gameObject.SetActive(false);
    }

    // 왼쪽 아래 안내 카드. 높이는 설명 세 줄(24 글자) 기준으로 고정한다.
    private static void BuildTutorialCard(GameObject rootObject, RectTransform root)
    {
        const float width = 560f;
        RectTransform card = UiKit.Place(UiKit.Rect("TutorialCard", root), Vector2.zero, Vector2.zero, Vector2.zero, new Vector2(30f, 30f), new Vector2(width, 176f));
        HabitatSignSkin.Dialog(card, true);
        TextMeshProUGUI title = Label(card, "Title", "안내 1/9 · 시설 놓기", 18f, HudPalette.HabitatGold, 30f, 24f, width - 150f, 28f, true);
        TextMeshProUGUI body = UiKit.Text("Body", card, "노드를 누르고 설치에서 수정 광맥이나 버섯밭을 놓으세요.", 15f, HudPalette.HabitatCream, TextAlignmentOptions.TopLeft);
        UiKit.TopLeft(body.rectTransform, 30f, 62f, width - 60f, 84f);
        UiFrameButton close = UiKit.Button(UiKit.TopRight(UiKit.Rect("CloseButton", card), 26f, 20f, 88f, 40f), "닫기", UiKit.ButtonKind.Secondary, 14f);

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
        RectTransform card = UiKit.Place(UiKit.Rect("Card", scrim), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 460f));
        HabitatSignSkin.Dialog(card, true);
        HabitatSignSkin.Banner(card, "설정", 180f);
        Label(card, "Paused", "설정 창이 열린 동안 시간이 멈춥니다", 16f, HudPalette.HabitatPeach, 40f, 56f, 380f, 26f);
        UiFrameButton resume = UiKit.Button(UiKit.Place(UiKit.Rect("ContinueButton", card), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(220f, 52f)),
            "계속하기", UiKit.ButtonKind.Primary, 19f);
        UiFrameButton toTitle = UiKit.Button(UiKit.Place(UiKit.Rect("TitleButton", card), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 100f), new Vector2(220f, 48f)),
            "타이틀로", UiKit.ButtonKind.Secondary, 18f);
        Label(card, "SaveNote", "저장한 뒤 타이틀로 갑니다", 14f, HudPalette.HabitatMist, 40f, 284f, 380f, 28f);
        // 안내 다시 보기 · 전체 화면(2026-12-09 사용자, 목업 habitat-settings-window "이대로 구현").
        UiFrameButton tutorial = UiKit.Button(UiKit.Place(UiKit.Rect("TutorialButton", card), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(280f, 48f)),
            "안내 다시 보기", UiKit.ButtonKind.Secondary, 18f);
        UiFrameButton fullscreen = UiKit.Button(UiKit.Place(UiKit.Rect("FullscreenButton", card), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -162f), new Vector2(280f, 48f)),
            "전체 화면: 켬", UiKit.ButtonKind.Secondary, 18f);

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
        HabitatFieldFxView fxView = field.AddComponent<HabitatFieldFxView>();
        UiKit.Wire(fxView, "controller", controller);
        UiKit.Wire(fxView, "field", fieldView);
        UiKit.Wire(fxView, "popups", popupView);
        UiKit.Wire(fxView, "art", art);
        UiKit.Wire(fxView, "spriteMaterial", AssetDatabase.LoadAssetAtPath<Material>(UnlitMaterialPath));

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GameObject screen = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        UiKit.Wire(screen.GetComponent<HabitatHudView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatNodeOverlayView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatModeBarView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatInstallView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatCampView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatFacilityPanelView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatSettingsPanelView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatZoomView>(), "cameraController", cameraController);
        UiKit.Wire(screen.GetComponent<HabitatTutorialView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatNoticeView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatGoalView>(), "controller", controller);
        UiKit.Wire(screen.GetComponent<HabitatChallengePanelView>(), "controller", controller);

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
