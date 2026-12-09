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
        [field: SerializeField, Tooltip("장식 물(지하수).")] public HabitatArtPiece[] Water { get; private set; }
        [field: SerializeField, Tooltip("바깥 어둠. 필드 전체에 반복해 깐다.")] public HabitatArtPiece Outer { get; private set; }
        [field: SerializeField, Tooltip("바닥 가까운 바깥 칸 장식(종유석 · 바위).")] public HabitatArtPiece[] OuterDecor { get; private set; }
        [field: SerializeField, Tooltip("수정 광맥 한 무리를 이루는 수정.")] public HabitatArtPiece[] Crystals { get; private set; }
        [field: SerializeField, Tooltip("버섯밭 한 무리를 이루는 버섯.")] public HabitatArtPiece[] Mushrooms { get; private set; }
        [field: SerializeField, Tooltip("일꾼(초록 슬라임) 움직임 장면.")] public HabitatArtPiece[] Slime { get; private set; }
        [field: SerializeField, Tooltip("진화한 일꾼(푸른 슬라임) 움직임 장면.")] public HabitatArtPiece[] SlimeEvolved { get; private set; }
        [field: SerializeField, Tooltip("채굴 손님(곡괭이) 첫 색의 움직임 장면.")] public HabitatArtPiece[] HeroMine { get; private set; }
        [field: SerializeField, Tooltip("채집 손님(맨손) 첫 색의 움직임 장면.")] public HabitatArtPiece[] HeroGather { get; private set; }
        [field: SerializeField, Tooltip("전투 손님(활) 첫 색의 움직임 장면.")] public HabitatArtPiece[] HeroFight { get; private set; }
        [field: SerializeField, Tooltip("영웅 색 수. 색마다 시트에서 오른쪽으로 HeroColorStride만큼 옮겨 간다.")] public int HeroColorCount { get; private set; } = 4;
        [field: SerializeField] public int HeroColorStride { get; private set; } = 64;
        [field: SerializeField, Tooltip("움직임 장면 넘김(초당 장).")] public float FramesPerSecond { get; private set; } = 6f;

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
