using UnityEngine;

namespace Code.UI
{
    /// <summary>
    /// UI 색(A안 "장부형"). 검은 석판 바탕 + 금빛 테두리 + 양피지 글자.
    /// 화면 코드는 색을 직접 적지 않고 여기 의미값만 쓴다.
    /// 수입 초록·지출 빨강·경고 호박색·마력 파랑처럼 뜻이 있는 색은 모든 화면에서 같게 쓴다.
    /// </summary>
    public static class HudPalette
    {
        // ── 바탕 ──
        public static readonly Color Scrim = new Color32(10, 8, 14, 200);
        public static readonly Color Deep = new Color32(22, 19, 27, 245);
        public static readonly Color Surface = new Color32(27, 23, 32, 240);
        public static readonly Color SurfaceRaised = new Color32(36, 30, 42, 245);
        public static readonly Color Chip = new Color32(44, 37, 51, 255);
        public static readonly Color Track = new Color32(58, 50, 66, 255);
        public static readonly Color Control = new Color32(44, 37, 51, 255);
        public static readonly Color Primary = new Color32(90, 63, 22, 255);
        public static readonly Color DangerSurface = new Color32(90, 31, 26, 255);
        public static readonly Color AlertChip = new Color32(61, 42, 34, 255);

        // ── 선 ──
        public static readonly Color Border = new Color32(138, 111, 62, 255);
        public static readonly Color BorderQuiet = new Color32(107, 90, 120, 255);
        public static readonly Color BorderAccent = new Color32(242, 194, 90, 255);
        public static readonly Color BorderDanger = new Color32(230, 71, 41, 255);

        // ── 글자 ──
        public static readonly Color Text = new Color32(255, 243, 214, 255);
        public static readonly Color TextBody = new Color32(233, 227, 214, 255);
        public static readonly Color TextDim = new Color32(201, 183, 143, 255);
        public static readonly Color TextMuted = new Color32(141, 124, 154, 255);
        public static readonly Color Accent = new Color32(242, 194, 90, 255);
        public static readonly Color AccentSoft = new Color32(242, 212, 148, 255);
        public static readonly Color Info = new Color32(143, 214, 255, 255);

        // ── 뜻이 있는 색 ──
        public static readonly Color Gain = new Color32(155, 230, 160, 255);
        public static readonly Color Loss = new Color32(255, 159, 138, 255);
        public static readonly Color Warn = new Color32(240, 176, 112, 255);
        public static readonly Color Danger = new Color32(230, 71, 41, 255);
        public static readonly Color Magic = new Color32(127, 166, 255, 255);
        public static readonly Color Grade = new Color32(214, 160, 255, 255);

        // ── 던전 FTL 단면·상성·예고 ──
        public static readonly Color AffinityPhysical = new Color32(244, 167, 90, 255);
        public static readonly Color AffinityMagic = new Color32(115, 178, 255, 255);
        public static readonly Color AffinityCurse = new Color32(200, 144, 255, 255);
        public static readonly Color DungeonEarth = new Color32(42, 36, 32, 255);
        public static readonly Color DungeonSurface = new Color32(79, 107, 69, 255);
        public static readonly Color DungeonTunnel = new Color32(28, 25, 22, 255);
        public static readonly Color DungeonLadder = new Color32(140, 121, 94, 255);
        public static readonly Color DungeonFloor = new Color32(86, 73, 59, 255);
        public static readonly Color RoomEntrance = new Color32(30, 27, 25, 255);
        public static readonly Color RoomTrap = new Color32(46, 34, 40, 255);
        public static readonly Color RoomSpring = new Color32(32, 40, 42, 255);
        public static readonly Color RoomDoor = new Color32(37, 35, 46, 255);
        public static readonly Color RoomVault = new Color32(42, 38, 24, 255);
        public static readonly Color RoomHeart = new Color32(46, 27, 31, 255);
        public static readonly Color RoomEntranceBorder = new Color32(110, 90, 58, 255);
        public static readonly Color RoomTrapBorder = new Color32(176, 107, 90, 255);
        public static readonly Color RoomSpringBorder = new Color32(90, 165, 154, 255);
        public static readonly Color RoomDoorBorder = new Color32(138, 122, 176, 255);
        public static readonly Color RoomVaultBorder = new Color32(201, 162, 74, 255);
        public static readonly Color RoomHeartBorder = new Color32(226, 75, 74, 255);
        public static readonly Color DoorLocked = new Color32(181, 157, 241, 255);
        public static readonly Color DoorOpen = new Color32(94, 82, 111, 255);
        public static readonly Color TelegraphShade = new Color32(230, 71, 41, 32);
        public static readonly Color TelegraphHatch = new Color32(255, 107, 79, 115);
        public static readonly Color TelegraphBand = new Color32(230, 71, 41, 150);
        public static readonly Color TargetLine = new Color32(230, 71, 41, 180);

        // ── 채집 던전 필드(케주얼 목업 색, 새 에셋 전 임시 바닥) ──
        public static readonly Color HabitatGrass = new Color32(78, 112, 63, 255);
        public static readonly Color HabitatDirt = new Color32(116, 92, 66, 255);
        public static readonly Color HabitatStone = new Color32(104, 104, 116, 255);
        public static readonly Color HabitatWaterShallow = new Color32(57, 127, 141, 255);
        public static readonly Color HabitatWaterDeep = new Color32(40, 93, 116, 255);
        public static readonly Color HabitatWaterRipple = new Color32(105, 172, 179, 255);
        public static readonly Color HabitatWaterEdge = new Color32(154, 200, 177, 255);
        public static readonly Color HabitatBank = new Color32(102, 93, 71, 255);
        public static readonly Color HabitatGrassEdge = new Color32(113, 133, 81, 255);
        public static readonly Color HabitatGrassDetail = new Color32(125, 150, 81, 255);
        public static readonly Color HabitatBush = new Color32(52, 76, 49, 255);
        public static readonly Color HabitatDirtEdge = new Color32(173, 140, 92, 255);
        public static readonly Color HabitatDirtShadow = new Color32(103, 80, 62, 255);
        public static readonly Color HabitatStoneEdge = new Color32(164, 167, 170, 255);
        public static readonly Color HabitatStoneCrack = new Color32(79, 86, 95, 255);
        public static readonly Color HabitatOre = new Color32(150, 160, 190, 255);
        public static readonly Color HabitatPlant = new Color32(120, 190, 110, 255);
        public static readonly Color HabitatPortal = new Color32(39, 36, 42, 255);
        public static readonly Color HabitatBlocked = new Color32(230, 71, 41, 110);
        public static readonly Color HabitatGhostValid = new Color32(155, 230, 160, 150);
        public static readonly Color HabitatGhostInvalid = new Color32(230, 71, 41, 150);

        // 채집 던전 간판 · 패널 스킨(목업 3 · 6, Demonic Dungeon 팔레트).
        public static readonly Color HabitatInk = new Color32(0x16, 0x0d, 0x13, 255);
        public static readonly Color HabitatStoneUi = new Color32(0x5f, 0x57, 0x5e, 255);
        public static readonly Color HabitatMist = new Color32(0xa6, 0x99, 0x98, 255);
        public static readonly Color HabitatCream = new Color32(0xf6, 0xf2, 0xc3, 255);
        public static readonly Color HabitatMoss = new Color32(0x2f, 0x3d, 0x3a, 255);
        public static readonly Color HabitatTeal = new Color32(0x4d, 0x66, 0x60, 255);
        public static readonly Color HabitatMint = new Color32(0x8e, 0xb8, 0x9e, 255);
        public static readonly Color HabitatNight = new Color32(0x31, 0x29, 0x3e, 255);
        public static readonly Color HabitatPlum = new Color32(0x43, 0x21, 0x42, 255);
        public static readonly Color HabitatRose = new Color32(0x9b, 0x4c, 0x63, 255);
        public static readonly Color HabitatRed = new Color32(0xad, 0x40, 0x30, 255);
        public static readonly Color HabitatPeach = new Color32(0xe7, 0x9b, 0x7c, 255);
        public static readonly Color HabitatMaroon = new Color32(0x56, 0x21, 0x2a, 255);
        public static readonly Color HabitatBrick = new Color32(0x90, 0x4b, 0x41, 255);
        public static readonly Color HabitatSand = new Color32(0xd1, 0x93, 0x5f, 255);
        public static readonly Color HabitatGold = new Color32(0xef, 0x9e, 0x4e, 255);

        // ── 버튼 테두리 상태(테두리 그림에 곱한다) ──
        public static readonly Color Frame = Color.white;
        public static readonly Color FrameHover = new Color32(255, 236, 190, 255);
        public static readonly Color FramePressed = new Color32(180, 160, 120, 255);
        public static readonly Color FrameDisabled = new Color32(150, 140, 160, 120);
        public static readonly Color FrameSelected = Accent;

        /// <summary>한 글자 칸 안에서 줄마다 색을 달리할 때 쓰는 TMP 색 태그.</summary>
        public static string Paint(string text, Color color) =>
            $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }
}
