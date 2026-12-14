using Code.Habitat;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 채집 던전 필드 그림 목록(Demonic Dungeon 16×16, 기획 DungeonHabitatDemonicDungeonArt). 칸 위치만 담고 그림은 뷰가 실행 중에 만든다.
    /// 생성기(HabitatScreenBuilder)가 채운다.
    /// </summary>
    [CreateAssetMenu(menuName = "Habitat/Art", fileName = "HabitatArt")]
    public sealed class HabitatArtSO : ScriptableObject
    {
        public const int PixelsPerUnit = 16;

        [field: SerializeField, Tooltip("이끼 바닥(규칙상 풀밭).")] public HabitatArtPiece[] MossFloor { get; private set; }
        [field: SerializeField, Tooltip("동굴 흙(규칙상 흙).")] public HabitatArtPiece[] DirtFloor { get; private set; }
        [field: SerializeField, Tooltip("던전 돌바닥(규칙상 돌).")] public HabitatArtPiece[] StoneFloor { get; private set; }
        [field: SerializeField, Tooltip("지하수 9칸 판(행 우선, 가운데가 4). HabitatCaveLayout.WaterSlice 순서.")] public HabitatArtPiece[] Water { get; private set; }
        [field: SerializeField, Tooltip("동굴 벽 16칸. 이웃 벽 방향 합(북 1 · 동 2 · 남 4 · 서 8)이 번호다.")] public HabitatArtPiece[] Walls { get; private set; }
        [field: SerializeField, Tooltip("바닥 부스러기(이끼 · 흙 · 돌 순서). 드문드문 바닥 위에 얹는다.")] public HabitatArtPiece[] FloorDebris { get; private set; }
        [field: SerializeField, Tooltip("벽 횃불 움직임 장면.")] public HabitatArtPiece[] Torch { get; private set; }
        [field: SerializeField, Tooltip("입구 · 귀환 칸의 사다리 구덩이.")] public HabitatArtPiece Ladder { get; private set; }
        [field: SerializeField, Tooltip("바깥 어둠. 필드 전체에 반복해 깐다.")] public HabitatArtPiece Outer { get; private set; }
        [field: SerializeField, Tooltip("바닥 가까운 바깥 칸 장식(종유석 · 바위).")] public HabitatArtPiece[] OuterDecor { get; private set; }
        [field: SerializeField, Tooltip("수정 광맥 한 무리를 이루는 수정.")] public HabitatArtPiece[] Crystals { get; private set; }
        [field: SerializeField, Tooltip("버섯밭 한 무리를 이루는 버섯.")] public HabitatArtPiece[] Mushrooms { get; private set; }
        [field: SerializeField, Tooltip("수정 광맥 마지막 강화 때 앞줄에 더하는 금빛 수정(2026-12-10 사용자 A안).")] public HabitatArtPiece CrystalBonus { get; private set; }
        [field: SerializeField, Tooltip("버섯밭 마지막 강화 때 앞줄에 더하는 버섯.")] public HabitatArtPiece MushroomBonus { get; private set; }
        [field: SerializeField, Tooltip("다 캐서 재생 중일 때 무리 대신 보이는 돌무더기 둘.")] public HabitatArtPiece[] Rubble { get; private set; }
        [field: SerializeField, Tooltip("일꾼(초록 슬라임) 움직임 장면.")] public HabitatArtPiece[] Slime { get; private set; }
        [field: SerializeField, Tooltip("진화한 일꾼(푸른 슬라임) 움직임 장면.")] public HabitatArtPiece[] SlimeEvolved { get; private set; }
        [field: SerializeField, Tooltip("골렘 일꾼(갈색) 움직임 장면(2026-12-10 사용자 일꾼 종류).")] public HabitatArtPiece[] Golem { get; private set; }
        [field: SerializeField, Tooltip("진화한 골렘(회색) 움직임 장면.")] public HabitatArtPiece[] GolemEvolved { get; private set; }
        [field: SerializeField, Tooltip("꽃눈 일꾼(초록) 움직임 장면.")] public HabitatArtPiece[] Flower { get; private set; }
        [field: SerializeField, Tooltip("진화한 꽃눈(푸른색) 움직임 장면.")] public HabitatArtPiece[] FlowerEvolved { get; private set; }
        [field: SerializeField, Tooltip("장식 촛불(타오름) 장면(2026-12-10 사용자 꾸미기 장식).")] public HabitatArtPiece[] DecorCandle { get; private set; }
        [field: SerializeField, Tooltip("장식 항아리.")] public HabitatArtPiece[] DecorPot { get; private set; }
        [field: SerializeField, Tooltip("장식 책장.")] public HabitatArtPiece[] DecorBookshelf { get; private set; }
        [field: SerializeField, Tooltip("장식 모닥불(타오름) 장면.")] public HabitatArtPiece[] DecorCampfire { get; private set; }
        [field: SerializeField, Tooltip("장식 보물상자.")] public HabitatArtPiece[] DecorChest { get; private set; }
        [field: SerializeField, Tooltip("테마 세트 장식 한 장면씩. 순서는 HabitatDecorationKind.IceRock부터(2026-12-14 사용자, 케주얼 전환 14-1).")] public HabitatArtPiece[] DecorThemes { get; private set; }
        [field: SerializeField, Tooltip("채굴 손님(곡괭이) 첫 색의 움직임 장면.")] public HabitatArtPiece[] HeroMine { get; private set; }
        [field: SerializeField, Tooltip("채집 손님(맨손) 첫 색의 움직임 장면.")] public HabitatArtPiece[] HeroGather { get; private set; }
        [field: SerializeField, Tooltip("전투 손님(활) 첫 색의 움직임 장면.")] public HabitatArtPiece[] HeroFight { get; private set; }
        [field: SerializeField, Tooltip("도전 모험가(검 · 흰 윤곽선) 장면. 생성기가 영웅 시트에서 구워 낸 18×18 그림.")] public HabitatArtPiece[] HeroChallenger { get; private set; }
        [field: SerializeField, Tooltip("도전 모험가를 일반 손님보다 키우는 배율(2026-12-10 사용자 C안 1.25배).")] public float ChallengerScale { get; private set; } = 1.25f;
        [field: SerializeField, Tooltip("기다림 동작(지침). 채굴 · 채집 · 전투 순서로 2장면씩, 첫 색(2026-12-10 사용자 동작 ①~⑤).")] public HabitatArtPiece[] HeroWait { get; private set; }
        [field: SerializeField, Tooltip("환호 동작(만족 · 대결 승리). 채굴 · 채집 · 전투 순서로 3장면씩, 첫 색.")] public HabitatArtPiece[] HeroCheer { get; private set; }
        [field: SerializeField, Tooltip("전투 손님이 대결에 졌을 때의 다침 동작 2장면, 첫 색.")] public HabitatArtPiece[] HeroHurt { get; private set; }
        [field: SerializeField, Tooltip("기다릴 때 머리 위에 뜨는 혼란 점 3장면.")] public HabitatArtPiece[] OverlayWait { get; private set; }
        [field: SerializeField, Tooltip("대결에 졌을 때 머리 위에 뜨는 빨간 조각 3장면.")] public HabitatArtPiece[] OverlayHurt { get; private set; }
        [field: SerializeField, Tooltip("영웅 색 수. 색마다 시트에서 오른쪽으로 HeroColorStride만큼 옮겨 간다.")] public int HeroColorCount { get; private set; } = 4;
        [field: SerializeField] public int HeroColorStride { get; private set; } = 64;
        [field: SerializeField, Tooltip("움직임 장면 넘김(초당 장). 고전 게임처럼 느리게 4(2026-12-10 사용자).")] public float FramesPerSecond { get; private set; } = 4f;
        [field: SerializeField, Tooltip("효과 조각(Particles.png, 8×8). 줄마다 크기 5단계, 줄 순서 흙덩이 · 베기 · 반짝임 · 주황 · 초록 · 빨강.")] public HabitatArtPiece[] Particles { get; private set; }
        [field: SerializeField, Tooltip("마력을 버는 손님 머리 위에 떠오르는 마력 조각.")] public HabitatArtPiece ManaMote { get; private set; }
        [field: SerializeField, Tooltip("갈색 동굴 벽 16칸(버섯 굴 · 야영지, R1). 번호는 Walls와 같다. 회색 Walls는 수정 동굴이다.")] public HabitatArtPiece[] WallsBrown { get; private set; }
        [field: SerializeField, Tooltip("버섯 굴 벽가 장식: 거미줄, 버섯 셋.")] public HabitatArtPiece[] MushroomDecor { get; private set; }
        [field: SerializeField, Tooltip("수정 동굴 벽가 장식: 수정 셋, 석순 둘.")] public HabitatArtPiece[] CrystalDecor { get; private set; }
        [field: SerializeField, Tooltip("야영지 벽가 장식: 화로 셋, 상자, 나무 궤짝.")] public HabitatArtPiece[] CampDecor { get; private set; }
        [field: SerializeField, Tooltip("입구 아래 벽의 굴 입구.")] public HabitatArtPiece EntryArch { get; private set; }
        [field: SerializeField, Tooltip("귀환 칸의 계단.")] public HabitatArtPiece ExitStairs { get; private set; }

        /// <summary>생성기에서만 부른다(노드 지도, R1 · R2).</summary>
        public void FillNodes(HabitatArtPiece[] wallsBrown, HabitatArtPiece[] mushroomDecor, HabitatArtPiece[] crystalDecor, HabitatArtPiece[] campDecor,
            HabitatArtPiece entryArch, HabitatArtPiece exitStairs)
        {
            WallsBrown = wallsBrown;
            MushroomDecor = mushroomDecor;
            CrystalDecor = crystalDecor;
            CampDecor = campDecor;
            EntryArch = entryArch;
            ExitStairs = exitStairs;
        }

        /// <summary>장식 종류의 장면들. 없으면 null.</summary>
        public HabitatArtPiece[] DecorationFrames(HabitatDecorationKind kind) => kind switch
        {
            HabitatDecorationKind.Candle => DecorCandle,
            HabitatDecorationKind.Pot => DecorPot,
            HabitatDecorationKind.Bookshelf => DecorBookshelf,
            HabitatDecorationKind.Campfire => DecorCampfire,
            HabitatDecorationKind.Chest => DecorChest,
            _ => ThemeFrame(kind)
        };

        // 테마 장식은 한 장면이다. 없으면 null.
        private HabitatArtPiece[] ThemeFrame(HabitatDecorationKind kind)
        {
            int index = (int)kind - (int)HabitatDecorationKind.IceRock;
            return DecorThemes != null && index >= 0 && index < DecorThemes.Length && DecorThemes[index] != null ? new[] { DecorThemes[index] } : null;
        }

        /// <summary>생성기에서만 부른다(테마 장식 세트, 2026-12-14 사용자).</summary>
        public void FillThemeDecorations(HabitatArtPiece[] pieces) => DecorThemes = pieces;

        /// <summary>생성기에서만 부른다(장식, 2026-12-10 사용자).</summary>
        public void FillDecorations(HabitatArtPiece[] candle, HabitatArtPiece[] pot, HabitatArtPiece[] bookshelf, HabitatArtPiece[] campfire, HabitatArtPiece[] chest)
        {
            DecorCandle = candle;
            DecorPot = pot;
            DecorBookshelf = bookshelf;
            DecorCampfire = campfire;
            DecorChest = chest;
        }

        /// <summary>생성기에서만 부른다(일꾼 종류, 2026-12-10 사용자).</summary>
        public void FillWorkerKinds(HabitatArtPiece[] golem, HabitatArtPiece[] golemEvolved, HabitatArtPiece[] flower, HabitatArtPiece[] flowerEvolved)
        {
            Golem = golem;
            GolemEvolved = golemEvolved;
            Flower = flower;
            FlowerEvolved = flowerEvolved;
        }

        /// <summary>생성기에서만 부른다(영웅 상태 동작, 2026-12-10 사용자 ①~⑤).</summary>
        public void FillHeroMotions(HabitatArtPiece[] wait, HabitatArtPiece[] cheer, HabitatArtPiece[] hurt, HabitatArtPiece[] overlayWait, HabitatArtPiece[] overlayHurt)
        {
            HeroWait = wait;
            HeroCheer = cheer;
            HeroHurt = hurt;
            OverlayWait = overlayWait;
            OverlayHurt = overlayHurt;
        }

        /// <summary>생성기에서만 부른다(시설 강화 · 빈 모습, 2026-12-10 사용자 A안).</summary>
        public void FillUpgradeLook(HabitatArtPiece crystalBonus, HabitatArtPiece mushroomBonus, HabitatArtPiece[] rubble)
        {
            CrystalBonus = crystalBonus;
            MushroomBonus = mushroomBonus;
            Rubble = rubble;
        }

        /// <summary>생성기에서만 부른다(도전 모험가 모습, 2026-12-10 사용자 C안).</summary>
        public void FillChallenger(HabitatArtPiece[] heroChallenger)
        {
            HeroChallenger = heroChallenger;
        }

        /// <summary>생성기에서만 부른다.</summary>
        public void FillFx(HabitatArtPiece[] particles, HabitatArtPiece manaMote)
        {
            Particles = particles;
            ManaMote = manaMote;
        }

        /// <summary>생성기에서만 부른다.</summary>
        public void FillCave(HabitatArtPiece[] walls, HabitatArtPiece[] floorDebris, HabitatArtPiece[] torch, HabitatArtPiece ladder)
        {
            Walls = walls;
            FloorDebris = floorDebris;
            Torch = torch;
            Ladder = ladder;
        }

        /// <summary>생성기에서만 부른다.</summary>
        public void Fill(HabitatArtPiece[] moss, HabitatArtPiece[] dirt, HabitatArtPiece[] stone, HabitatArtPiece[] water, HabitatArtPiece outer,
            HabitatArtPiece[] outerDecor, HabitatArtPiece[] crystals, HabitatArtPiece[] mushrooms, HabitatArtPiece[] slime, HabitatArtPiece[] slimeEvolved,
            HabitatArtPiece[] heroMine, HabitatArtPiece[] heroGather, HabitatArtPiece[] heroFight)
        {
            MossFloor = moss;
            DirtFloor = dirt;
            StoneFloor = stone;
            Water = water;
            Outer = outer;
            OuterDecor = outerDecor;
            Crystals = crystals;
            Mushrooms = mushrooms;
            Slime = slime;
            SlimeEvolved = slimeEvolved;
            HeroMine = heroMine;
            HeroGather = heroGather;
            HeroFight = heroFight;
        }
    }
}
