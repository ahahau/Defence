using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 필드를 그린다: 바닥 칸, 입구 · 귀환 칸, 시설(남은 회분 · 재생), 손님(목적 색 · 기다림 초), 놓기 미리보기와 못 놓는 칸(K3, 색으로만).
    /// 그림 목록(HabitatArtSO)이 있으면 동굴 던전 그림(바닥 · 수정 · 버섯 · 슬라임 · 영웅)으로, 없으면 색 칸과 글자로 그린다. 상태는 읽기만 하고 계산하지 않는다.
    /// </summary>
    public sealed class HabitatFieldView : MonoBehaviour
    {
        private const int TileOrder = 0;
        private const int OverlayOrder = 2;
        private const int GridOrder = 3;
        private const int OutlineOrder = 4;
        private const float LockedShade = 0.62f;
        private const float OtherRoleShade = 0.55f;
        private const float BlockedShade = 0.78f;
        private const float OpenTint = 0.16f;
        private const float DashStep = 0.6f;
        private const float DashLength = 0.35f;
        private const float DashThickness = 0.12f;
        private const int FacilityOrder = 5;
        private const int GuestOrder = 10;
        private const float HeroBodyY = -0.5f;
        private const int LabelOrder = 20;
        private const float FacilityBodySize = 1.7f;
        private const float FacilityFrameSize = 1.95f;
        private const float GuestWidth = 0.45f;
        private const float GuestHeight = 0.6f;
        private const float ArtLift = 0.12f;
        private const float FacilityLabelY = -0.1f;
        private const float StockBarY = -0.5f;
        private const float WorkerLineY = -0.71f;
        private const float CaveMargin = 60f;
        // 그림이 있을 때 시설 카드: 위쪽은 수정 · 버섯 무리, 아래쪽 판에 이름 · 남은 양 · 일꾼 줄.
        private const float ArtPlateY = -0.5f;
        private const float ArtPlateHeight = 1f;
        private const float LabelOutlineWidth = 0.2f;
        private const float ArtLabelY = -0.22f;
        // 용사 회차 길 미리 보기 글자(카드 바로 위 바닥, 2026-12-10 사용자 "가장 약한 곳 + 지도 번호").
        private const float RouteLabelY = 1.2f;
        // 길 미리 보기 글자는 화면에서 늘 같은 크기다: "맞춤" 카메라(1920×1080에서 잰 크기)일 때 바닥 글자의 3배(2026-12-11 사용자 "화면에서 늘 ×3 맞춤 크기").
        private const float RouteLabelFitOrtho = 21.5f;
        private const float RouteLabelScale = 3f;
        private const float RouteLabelLift = 0.6f;
        private static readonly Vector2[] ClusterOffsets = { new Vector2(-0.5f, -0.05f), new Vector2(0f, 0.12f), new Vector2(0.5f, -0.05f) };
        // 강화 단계별 무리(2026-12-10 사용자 A안): 0은 둘, 1은 셋, 2는 셋 + 앞줄 하나. 다 캐면 무리 대신 돌무더기 둘.
        private static readonly Vector2[] PairOffsets = { new Vector2(-0.31f, 0f), new Vector2(0.31f, 0f) };
        private static readonly Vector2 FrontOffset = new Vector2(0f, -0.31f);
        private static readonly Vector2[] RubbleOffsets = { new Vector2(-0.31f, 0f), new Vector2(0.38f, -0.06f) };
        private const int ClusterLeft = 0;
        private const int ClusterCenter = 1;
        private const int ClusterRight = 2;
        private const int ClusterFront = 3;
        private const int ClusterRubble = 4;
        private static readonly Vector2 SlimeOffset = new Vector2(0.55f, -0.12f);
        // 붙은 일꾼 수만큼(최대 3) 슬라임을 보인다(2026-12-10 사용자 A안). 첫째는 예전 자리, 둘째는 오른쪽 뒤, 셋째는 오른쪽 앞(이름표를 가리지 않게).
        private static readonly Vector2[] SlimeOffsets = { SlimeOffset, new Vector2(0.9f, 0.14f), new Vector2(0.98f, -0.28f) };
        private static readonly int[] SlimeOrders = { 4, 3, 5 };
        private static readonly Vector3 SlimeZOffset = new Vector3(0.42f, 0.5f, 0f);
        private const float RestingSquash = 0.7f;

        [SerializeField] private HabitatPlayController controller;
        [SerializeField, Tooltip("2D 조명 없이 색 그대로 그리는 재질(Sprite-Unlit-Default).")] private Material spriteMaterial;
        [SerializeField, Tooltip("비우면 TMP 기본 글꼴.")] private TMP_FontAsset font;
        [SerializeField] private float facilityLabelSize = 3f;
        [SerializeField] private float guestLabelSize = 2.4f;
        [SerializeField, Tooltip("동굴 던전 그림 목록. 비우면 예전 도형으로 그린다(테스트 · 그림 없는 씬).")] private HabitatArtSO art;

        private readonly List<FacilityVisual> _facilities = new List<FacilityVisual>();
        private HabitatArtSprites _sprites;
        private Sprite[][] _floorSprites;
        private Sprite[] _waterSprites;
        private Sprite[] _wallSprites;
        private Sprite[] _wallBrownSprites;
        private Sprite[] _mushroomDecor;
        private Sprite[] _crystalDecor;
        private Sprite[] _campDecor;
        private Sprite _archSprite;
        private Sprite _stairsSprite;
        // 노드에 딸린 그림(바닥 · 물 · 벽 · 장식). 잠긴 노드 · 칸 그리드에서 색을 바꾼다. 칸 번호는 바닥 · 물만 갖는다.
        private readonly List<SpriteRenderer> _nodeArt = new List<SpriteRenderer>();
        private readonly List<int> _nodeArtNode = new List<int>();
        private readonly List<int> _nodeArtCell = new List<int>();
        private readonly List<Color> _nodeArtBase = new List<Color>();
        private readonly List<SpriteRenderer> _decor = new List<SpriteRenderer>();
        private readonly List<Vector2Int> _decorCell = new List<Vector2Int>();
        private GameObject[] _outlines;
        private SpriteRenderer _grid;
        private Sprite _gridSprite;
        private Texture2D _gridTexture;
        private int _tintKey = int.MinValue;
        private int _decorStamp = int.MinValue;
        private int _shownOutline = int.MinValue;
        private Sprite[] _debrisSprites;
        private Sprite[] _torchSprites;
        private int _moveTick = int.MinValue;
        private bool _moveNow;
        private const float CatchUpRate = 1.6f;
        private const float CatchUpSnapTiles = 3f;
        private Sprite _ladderSprite;
        private readonly List<SpriteRenderer> _torches = new List<SpriteRenderer>();
        private Sprite[] _decorSprites;
        private Sprite[] _crystalSprites;
        private Sprite[] _mushroomSprites;
        private Sprite _crystalBonusSprite;
        private Sprite _mushroomBonusSprite;
        private Sprite[] _rubbleSprites = new Sprite[0];
        private Sprite[] _slimeSprites;
        private Sprite[] _slimeEvolvedSprites;
        // 종류별 일꾼 그림(2026-12-10 사용자: 골렘 갈색 → 회색, 꽃눈 초록 → 푸른색). [종류][0 보통 · 1 진화].
        private Sprite[][][] _workerSprites;
        private Sprite[][][] _heroSprites;
        private Sprite[] _challengerSprites = new Sprite[0];
        // 놓인 장식 그림(2026-12-10 사용자 꾸미기 장식). [HabitatDecorationKind][장면].
        private Sprite[][] _placedDecorSprites = new Sprite[0][];
        private readonly List<SpriteRenderer> _placedDecor = new List<SpriteRenderer>();
        private Transform _placedDecorRoot;
        // 상태 동작(2026-12-10 사용자 ①~⑤): [손님 종류][색][장면]. 다침은 전투 손님 하나뿐이라 종류 칸이 하나다.
        private Sprite[][][] _heroWait;
        private Sprite[][][] _heroCheer;
        private Sprite[][][] _heroHurt;
        private Sprite[] _overlayWait = new Sprite[0];
        private Sprite[] _overlayHurt = new Sprite[0];
        private readonly List<GuestVisual> _guests = new List<GuestVisual>();
        // 줄 그리기: 손님마다 줄 맨 앞 손님 번호와 그 뒤 몇 번째인가(-1 · 0이면 제자리).
        private readonly List<int> _lineLead = new List<int>();
        private readonly List<int> _lineBack = new List<int>();
        // 도전자 그림 하나(C2: 전체에서 하나). 처음 도전 때 만든다.
        private const int ChallengerVisualIndex = 999;
        private const float FinalChallengerBoost = 1.3f;
        private const float GuestLabelY = 0.85f;
        // 단골 인사 뒤 어두운 띠(2026-12-15 사용자 "④ 어두운 띠" · "단골 인사에만"). 글자 둘레 여백과 먹색 투명도.
        private static readonly Vector2 GreetBackPadding = new Vector2(0.3f, 0.12f);
        private const float GreetBackAlpha = 0.8f;
        private const float FinalChallengerLabelY = 1.3f;
        private GuestVisual _challenger;
        private Sprite _square;
        private Sprite _terrainSprite;
        private Texture2D _terrainTexture;
        private SpriteRenderer[] _tiles;
        private Color[] _tileColors;
        private SpriteRenderer _ghost;
        private bool _built;

        /// <summary>효과 뷰가 시설 그림을 튀길 때 쓴다. 상태의 시설 번호(순서)와 같은 자리의 그림을 준다. 아직 없으면 false.</summary>
        public bool TryGetFacilityParts(int index, out Transform root, out Transform cluster, out SpriteRenderer slime)
        {
            root = cluster = null;
            slime = null;
            if (index < 0 || index >= _facilities.Count) return false;

            FacilityVisual visual = _facilities[index];
            root = visual.Root.transform;
            cluster = visual.Ore.activeSelf ? visual.Ore.transform : visual.Plant.transform;
            slime = visual.Slime;
            return true;
        }

        /// <summary>손님 그림의 발 위치(필드 좌표). 상태의 손님 순서와 같다.</summary>
        public bool TryGetGuestPosition(int index, out Vector3 position)
        {
            position = default;
            if (index < 0 || index >= _guests.Count || !_guests[index].Root.activeSelf) return false;

            position = _guests[index].Root.transform.localPosition;
            return true;
        }

        private void Start()
        {
            Build();
        }

        private void LateUpdate()
        {
            if (!_built) return;

            HabitatWorld world = controller.World;
            int tick = HabitatFieldMath.ChunkyTick(Time.time);
            _moveNow = tick != _moveTick;
            _moveTick = tick;
            SyncFacilities(world);
            SyncDecorations(world);
            SyncGuests(world);
            SyncPlacement(world);
            AnimateTorches();
        }

        private void Build()
        {
            if (_built || controller == null) return;

            _square = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                new Vector2(0.5f, 0.5f), Texture2D.whiteTexture.width);
            _square.name = "HabitatSquare";

            HabitatMap map = controller.World.Map;
            if (art != null) PrepareArt();
            _tiles = new SpriteRenderer[map.CellCount];
            _tileColors = new Color[map.CellCount];
            Transform tileRoot = NewChild("Tiles", transform).transform;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    HabitatTile tile = map.Get(x, y);
                    if (tile == HabitatTile.None) continue;

                    int index = map.ToIndex(x, y);
                    if (art != null)
                    {
                        // 웅덩이는 동굴 그림(BuildCave)이 물 조각으로 그린다.
                        if (tile == HabitatTile.Water) continue;
                        _tileColors[index] = Color.white;
                        _tiles[index] = NewSprite($"Tile_{x}_{y}", tileRoot, HabitatFieldMath.CellCenter(x, y), PickFloor(_floorSprites[(int)tile - 1], x, y), TileOrder);
                        Track(_tiles[index], map.NodeOf(x, y), index);
                        continue;
                    }

                    // 같은 바닥이 이어져도 칸이 읽히게 체크 무늬로 조금씩 어둡게 한다.
                    Color color = TileColor(tile) * ((x + y) % 2 == 0 ? 1f : 0.93f);
                    color.a = 1f;
                    _tileColors[index] = color;
                    _tiles[index] = NewSquare($"Tile_{x}_{y}", tileRoot, HabitatFieldMath.CellCenter(x, y), Vector2.one, color, TileOrder);
                    Track(_tiles[index], map.NodeOf(x, y), index);
                }
            }

            if (art != null)
            {
                BuildCave(map, tileRoot);
                FinishBuild(map);
                return;
            }

            _terrainTexture = HabitatTerrainPainter.Create(map);
            _terrainSprite = Sprite.Create(_terrainTexture, new Rect(0f, 0f, _terrainTexture.width, _terrainTexture.height),
                new Vector2(0.5f, 0.5f), HabitatTerrainPainter.PixelsPerCell, 0, SpriteMeshType.FullRect);
            _terrainSprite.name = "HabitatTerrainDecoration";
            _terrainSprite.hideFlags = HideFlags.DontSave;
            SpriteRenderer terrain = NewSquare("TerrainDecoration", transform,
                new Vector3(map.Width / 2f, -map.Height / 2f, 0f), Vector2.one, HudPalette.Frame, TileOrder + 1);
            terrain.sprite = _terrainSprite;
            FinishBuild(map);
        }

        private void FinishBuild(HabitatMap map)
        {
            // 그림이 있으면 굴 입구(벽) · 계단 · 사다리를 BuildCave가 그린다. 없으면 칸 표시만 둔다.
            if (art == null)
            {
                BuildPortal("Entry", "입구", map.Entry);
                BuildPortal("Exit", "귀환", map.Exit);
                IReadOnlyList<HabitatLadderLink> links = map.Links;
                for (int i = 0; i < links.Count; i++)
                {
                    Track(NewSquare("Ladder", transform, HabitatFieldMath.CellCenter(links[i].From), new Vector2(0.6f, 0.8f), HudPalette.HabitatPortal, OverlayOrder), links[i].FromNode, -1);
                    Track(NewSquare("Ladder", transform, HabitatFieldMath.CellCenter(links[i].To), new Vector2(0.6f, 0.8f), HudPalette.HabitatPortal, OverlayOrder), links[i].ToNode, -1);
                }
            }

            BuildGrid(map);
            BuildOutlines(map);
            _ghost = NewSquare("PlacementGhost", transform, Vector3.zero, new Vector2(2f, 2f), HudPalette.HabitatGhostValid, OverlayOrder + 1);
            _ghost.enabled = false;
            _built = true;
        }

        private void BuildPortal(string name, string label, Vector2Int cell)
        {
            Vector3 center = HabitatFieldMath.CellCenter(cell);
            SpriteRenderer portal = NewSquare(name, transform, center, new Vector2(0.9f, 0.9f), HudPalette.HabitatPortal, OverlayOrder);
            TextMeshPro text = NewLabel(name + "Label", portal.transform.parent, center + new Vector3(0f, 0.75f, 0f), facilityLabelSize, HudPalette.TextDim);
            text.SetText(label);
        }

        // 칸 그리드: 땅 칸마다 왼쪽 · 위 1픽셀 선을 그은 한 장. 놓기 · 들이기 중에만 켠다(R9).
        private void BuildGrid(HabitatMap map)
        {
            const int cell = HabitatArtSO.PixelsPerUnit;
            _gridTexture = new Texture2D(map.Width * cell, map.Height * cell, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            Color[] pixels = new Color[_gridTexture.width * _gridTexture.height];
            Color line = HudPalette.HabitatInk;
            line.a = 0.55f;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (!map.IsGround(x, y)) continue;
                    // 텍스처는 아래에서 위로 센다. 칸의 위 줄은 그 칸 블록의 맨 위 픽셀이다.
                    int top = (map.Height - y) * cell - 1;
                    for (int i = 0; i < cell; i++)
                    {
                        pixels[top * _gridTexture.width + x * cell + i] = line;
                        pixels[(top - i) * _gridTexture.width + x * cell] = line;
                    }
                }
            }

            _gridTexture.SetPixels(pixels);
            _gridTexture.Apply();
            _gridSprite = Sprite.Create(_gridTexture, new Rect(0f, 0f, _gridTexture.width, _gridTexture.height), new Vector2(0.5f, 0.5f), cell, 0, SpriteMeshType.FullRect);
            _gridSprite.hideFlags = HideFlags.DontSave;
            _grid = NewSprite("Grid", transform, new Vector3(map.Width / 2f, -map.Height / 2f, 0f), _gridSprite, GridOrder);
            _grid.enabled = false;
        }

        // 고른 노드 둘레 점선(목업 6). 노드마다 미리 만들어 두고 켜고 끈다.
        private void BuildOutlines(HabitatMap map)
        {
            _outlines = new GameObject[map.NodeCount];
            for (int node = 0; node < map.NodeCount; node++)
            {
                Rect bounds = HabitatFieldMath.NodeBounds(map, node);
                GameObject root = NewChild($"Outline_{node}", transform);
                DashLine(root.transform, new Vector2(bounds.xMin, bounds.yMax), new Vector2(bounds.xMax, bounds.yMax));
                DashLine(root.transform, new Vector2(bounds.xMin, bounds.yMin), new Vector2(bounds.xMax, bounds.yMin));
                DashLine(root.transform, new Vector2(bounds.xMin, bounds.yMin), new Vector2(bounds.xMin, bounds.yMax));
                DashLine(root.transform, new Vector2(bounds.xMax, bounds.yMin), new Vector2(bounds.xMax, bounds.yMax));
                root.SetActive(false);
                _outlines[node] = root;
            }
        }

        private void DashLine(Transform parent, Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            Vector2 direction = delta / length;
            bool horizontal = Mathf.Abs(direction.x) > 0.5f;
            for (float t = 0f; t < length; t += DashStep)
            {
                float dash = Mathf.Min(DashLength, length - t);
                Vector2 center = from + direction * (t + dash / 2f);
                Vector2 size = horizontal ? new Vector2(dash, DashThickness) : new Vector2(DashThickness, dash);
                NewSquare("Dash", parent, center, size, HudPalette.HabitatGold, OutlineOrder);
            }
        }

        private void Track(SpriteRenderer renderer, int node, int cell)
        {
            if (renderer == null || node < 0) return;
            _nodeArt.Add(renderer);
            _nodeArtNode.Add(node);
            _nodeArtCell.Add(cell);
            _nodeArtBase.Add(renderer.color);
        }

        private void PrepareArt()
        {
            _sprites = new HabitatArtSprites();
            Vector2 center = new Vector2(0.5f, 0.5f);
            Vector2 foot = new Vector2(0.5f, 0f);
            _floorSprites = new[] { _sprites.MakeAll(art.MossFloor, center), _sprites.MakeAll(art.DirtFloor, center), _sprites.MakeAll(art.StoneFloor, center) };
            _waterSprites = _sprites.MakeAll(art.Water, center);
            _wallSprites = _sprites.MakeAll(art.Walls, center);
            _wallBrownSprites = art.WallsBrown == null ? new Sprite[0] : _sprites.MakeAll(art.WallsBrown, center);
            _mushroomDecor = art.MushroomDecor == null ? new Sprite[0] : _sprites.MakeAll(art.MushroomDecor, center);
            _crystalDecor = art.CrystalDecor == null ? new Sprite[0] : _sprites.MakeAll(art.CrystalDecor, center);
            _campDecor = art.CampDecor == null ? new Sprite[0] : _sprites.MakeAll(art.CampDecor, center);
            _archSprite = art.EntryArch?.Sheet == null ? null : _sprites.Make(art.EntryArch, center);
            _stairsSprite = art.ExitStairs?.Sheet == null ? null : _sprites.Make(art.ExitStairs, center);
            _debrisSprites = _sprites.MakeAll(art.FloorDebris, center);
            _torchSprites = _sprites.MakeAll(art.Torch, center);
            _ladderSprite = _sprites.Make(art.Ladder, center);
            _decorSprites = _sprites.MakeAll(art.OuterDecor, foot);
            _crystalSprites = _sprites.MakeAll(art.Crystals, foot);
            _mushroomSprites = _sprites.MakeAll(art.Mushrooms, foot);
            _crystalBonusSprite = _sprites.Make(art.CrystalBonus, foot);
            _mushroomBonusSprite = _sprites.Make(art.MushroomBonus, foot);
            _rubbleSprites = _sprites.MakeAll(art.Rubble, foot);
            _slimeSprites = _sprites.MakeAll(art.Slime, foot);
            _slimeEvolvedSprites = _sprites.MakeAll(art.SlimeEvolved, foot);
            _workerSprites = new[]
            {
                new[] { _slimeSprites, _slimeEvolvedSprites },
                new[] { _sprites.MakeAll(art.Golem, foot), _sprites.MakeAll(art.GolemEvolved, foot) },
                new[] { _sprites.MakeAll(art.Flower, foot), _sprites.MakeAll(art.FlowerEvolved, foot) },
            };
            HabitatArtPiece[][] purposes = { art.HeroMine, art.HeroGather, art.HeroFight };
            _heroSprites = new Sprite[purposes.Length][][];
            for (int purpose = 0; purpose < purposes.Length; purpose++)
            {
                _heroSprites[purpose] = new Sprite[Mathf.Max(1, art.HeroColorCount)][];
                for (int color = 0; color < _heroSprites[purpose].Length; color++)
                {
                    _heroSprites[purpose][color] = _sprites.MakeAll(purposes[purpose], foot, color * art.HeroColorStride);
                }
            }

            _heroWait = MakeHeroMotion(art.HeroWait, 2, 3, foot);
            _heroCheer = MakeHeroMotion(art.HeroCheer, 3, 3, foot);
            _heroHurt = MakeHeroMotion(art.HeroHurt, 2, 1, foot);
            _overlayWait = _sprites.MakeAll(art.OverlayWait, foot);
            _overlayHurt = _sprites.MakeAll(art.OverlayHurt, foot);

            // 종류 번호 순서. 테마 세트(2026-12-14)까지 모두 만든다.
            System.Array decorationKinds = System.Enum.GetValues(typeof(HabitatDecorationKind));
            _placedDecorSprites = new Sprite[decorationKinds.Length][];
            for (int i = 0; i < _placedDecorSprites.Length; i++)
                _placedDecorSprites[i] = _sprites.MakeAll(art.DecorationFrames((HabitatDecorationKind)i), center);

            // 구운 도전자 그림은 둘레에 윤곽선 1픽셀이 있어 발끝이 아래에서 한 칸 위다(18칸 중 1칸).
            _challengerSprites = _sprites.MakeAll(art.HeroChallenger, new Vector2(0.5f, 1f / 18f));
        }

        // 바깥은 어둠 한 장을 반복해 깔고, 땅 · 지하수 둘레에 벽 줄을 이은 뒤 벽 바로 바깥에 바위 · 종유석을 드문드문 놓는다(목업 habitat-cave-walls-field).
        private void BuildCave(HabitatMap map, Transform tileRoot)
        {
            Sprite outer = _sprites.Make(art.Outer, new Vector2(0.5f, 0.5f));
            SpriteRenderer dark = NewSprite("CaveDark", transform, new Vector3(map.Width / 2f, -map.Height / 2f, 0f), outer, TileOrder - 1);
            dark.drawMode = SpriteDrawMode.Tiled;
            // 화면을 넓게 빼도 끝이 보이지 않게 지도보다 넉넉히 깐다.
            dark.size = new Vector2(map.Width + CaveMargin, map.Height + CaveMargin);

            HabitatCaveLayout cave = new HabitatCaveLayout(map);
            Transform decorRoot = NewChild("CaveDecor", transform).transform;
            // 굴 입구는 입구 칸 바로 아래 벽에 낸다(목업 6).
            Vector2Int arch = new Vector2Int(map.Entry.x, map.Entry.y + 1);
            for (int y = cave.MinY; y < cave.MaxY; y++)
            {
                for (int x = cave.MinX; x < cave.MaxX; x++)
                {
                    Vector3 cell = HabitatFieldMath.CellCenter(x, y);
                    int roll = Variant(x, y);
                    if (cave.IsGround(x, y))
                    {
                        int node = map.NodeOf(x, y);
                        Sprite debris = _debrisSprites.Length == 0 ? null : _debrisSprites[((int)map.Get(x, y) - 1) % _debrisSprites.Length];
                        if (debris != null && roll % 11 == 0) Track(NewSprite($"Debris_{x}_{y}", decorRoot, cell, debris, TileOrder + 1), node, -1);
                        AddNodeDecor(map, cave, decorRoot, x, y, node);
                        continue;
                    }

                    if (cave.IsWater(x, y))
                    {
                        int slice = cave.WaterSlice(x, y);
                        Sprite water = _waterSprites.Length == 9 ? _waterSprites[slice] : Pick(_waterSprites, x, y);
                        Track(NewSprite($"Water_{x}_{y}", tileRoot, cell, water, TileOrder), map.NodeOf(x, y), map.Contains(x, y) ? map.ToIndex(x, y) : -1);
                        continue;
                    }

                    if (cave.IsWall(x, y))
                    {
                        int wallNode = cave.WallNode(x, y);
                        int mask = cave.WallMask(x, y);
                        // 수정 동굴은 회색 벽, 버섯 굴 · 야영지는 갈색 벽(R1).
                        Sprite[] walls = map.NodeTile(wallNode) == HabitatTile.Stone || _wallBrownSprites.Length != 16 ? _wallSprites : _wallBrownSprites;
                        Sprite wall = x == arch.x && y == arch.y && _archSprite != null ? _archSprite : walls.Length == 16 ? walls[mask] : null;
                        Track(NewSprite($"Wall_{x}_{y}", tileRoot, cell, wall, TileOrder), wallNode, -1);
                        // 땅 바로 위 가로 벽에 드문드문 횃불을 건다.
                        if ((mask & (HabitatCaveLayout.East | HabitatCaveLayout.West)) != 0 && cave.IsGround(x, y + 1) && roll % 6 == 0 && _torchSprites.Length > 0)
                        {
                            SpriteRenderer torch = NewSprite($"Torch_{x}_{y}", decorRoot, cell + new Vector3(0f, -0.25f, 0f), _torchSprites[0], TileOrder + 2);
                            _torches.Add(torch);
                            Track(torch, wallNode, -1);
                        }
                    }
                }
            }

            IReadOnlyList<HabitatLadderLink> links = map.Links;
            for (int i = 0; i < links.Count; i++)
            {
                Track(NewSprite("Ladder", decorRoot, HabitatFieldMath.CellCenter(links[i].From), _ladderSprite, TileOrder + 1), links[i].FromNode, -1);
                Track(NewSprite("Ladder", decorRoot, HabitatFieldMath.CellCenter(links[i].To), _ladderSprite, TileOrder + 1), links[i].ToNode, -1);
            }

            if (_stairsSprite != null) Track(NewSprite("ExitStairs", decorRoot, HabitatFieldMath.CellCenter(map.Exit), _stairsSprite, TileOrder + 1), map.NodeOf(map.Exit), -1);
        }

        // 벽에 붙은 땅 칸에 구역 장식(목업 6): 버섯 굴은 거미줄 · 버섯, 수정 동굴은 수정 · 석순, 야영지는 화로 · 상자 · 궤짝. 시설이 덮으면 숨긴다.
        private void AddNodeDecor(HabitatMap map, HabitatCaveLayout cave, Transform root, int x, int y, int node)
        {
            if (map.IsLadder(x, y) || (x == map.Entry.x && y == map.Entry.y) || (x == map.Exit.x && y == map.Exit.y)) return;
            bool north = cave.IsWall(x, y - 1);
            bool side = cave.IsWall(x + 1, y) || cave.IsWall(x - 1, y);
            if (!north && !side && !cave.IsWall(x, y + 1)) return;

            int roll = Roll(x, y);
            Sprite sprite = null;
            switch (map.NodeTile(node))
            {
                case HabitatTile.Grass:
                    if (north && side && roll % 2 == 0) sprite = At(_mushroomDecor, 0);
                    else if (roll % 5 == 1) sprite = At(_mushroomDecor, 1 + roll % 3);
                    break;
                case HabitatTile.Stone:
                    if (roll % 5 == 1) sprite = At(_crystalDecor, roll % 3);
                    else if (roll % 7 == 2) sprite = At(_crystalDecor, 3 + roll % 2);
                    break;
                default:
                    if (north && roll % 4 == 0) sprite = At(_campDecor, roll % 3);
                    else if (roll % 7 == 1) sprite = At(_campDecor, 3);
                    else if (roll % 7 == 2) sprite = At(_campDecor, 4);
                    break;
            }

            if (sprite == null) return;
            SpriteRenderer decor = NewSprite($"Decor_{x}_{y}", root, HabitatFieldMath.CellCenter(x, y), sprite, TileOrder + 1);
            Track(decor, node, -1);
            _decor.Add(decor);
            _decorCell.Add(new Vector2Int(x, y));
        }

        private static Sprite At(Sprite[] sprites, int index) => sprites != null && index < sprites.Length ? sprites[index] : null;

        private static int Roll(int x, int y) => (int)(((uint)(x + 100) * 73856093u ^ (uint)(y + 100) * 19349663u) % 97u);

        private void AnimateTorches()
        {
            if (_torches.Count == 0) return;
            for (int i = 0; i < _torches.Count; i++) _torches[i].sprite = Frame(_torchSprites, i);
        }

        // 대부분은 첫 무늬, 가끔 다른 무늬를 섞어 같은 바닥이 이어져도 덜 단조롭게 한다.
        private static Sprite PickFloor(Sprite[] sprites, int x, int y)
        {
            if (sprites == null || sprites.Length == 0) return null;
            int roll = (int)(((uint)(x + 100) * 73856093u ^ (uint)(y + 100) * 19349663u) % 100u);
            int pick = roll < 70 ? 0 : roll < 85 ? 1 : 2;
            return sprites[Mathf.Min(pick, sprites.Length - 1)];
        }

        private static int Variant(int x, int y) => (int)(((uint)x * 73856093u ^ (uint)y * 19349663u) % 17u);

        private static Sprite Pick(Sprite[] sprites, int x, int y) => sprites == null || sprites.Length == 0 ? null : sprites[Variant(x, y) % sprites.Length];

        // 종류마다 framesPer장면씩 이어 놓은 칸을 [종류][색][장면]으로 나눈다. 칸이 모자라면 null(서 있기로 그린다).
        private Sprite[][][] MakeHeroMotion(HabitatArtPiece[] pieces, int framesPer, int purposes, Vector2 pivot)
        {
            if (pieces == null || pieces.Length < framesPer * purposes) return null;

            int colorCount = Mathf.Max(1, art.HeroColorCount);
            Sprite[][][] motion = new Sprite[purposes][][];
            for (int purpose = 0; purpose < purposes; purpose++)
            {
                motion[purpose] = new Sprite[colorCount][];
                for (int color = 0; color < colorCount; color++)
                {
                    Sprite[] frames = new Sprite[framesPer];
                    for (int frame = 0; frame < framesPer; frame++)
                        frames[frame] = _sprites.Make(pieces[purpose * framesPer + frame], pivot, color * art.HeroColorStride);
                    motion[purpose][color] = frames;
                }
            }

            return motion;
        }

        // 상태로 동작을 고른다(2026-12-10 사용자 ①~⑤): 기다림은 지침 + 혼란 점, 만족은 환호,
        // 전투 손님 대결 결과 표시 중에는 졌으면 다침 + 빨간 조각, 이겼으면 환호. 나머지는 서 있기.
        private Sprite HeroFrame(HabitatGuest guest, out Sprite overlay)
        {
            overlay = null;
            int purpose = guest.Purpose == HabitatGuestPurpose.Mine ? 0 : guest.Purpose == HabitatGuestPurpose.Gather ? 1 : 2;
            // 단골은 처음 왔을 때의 옷 색을 이어받는다(2026-12-14 사용자 "목적 · 옷 색 모두").
            int look = guest.LookId > 0 ? guest.LookId - 1 : guest.Id;
            int color = look % _heroSprites[purpose].Length;
            Sprite[] frames = _heroSprites[purpose][color];
            switch (guest.Phase)
            {
                case HabitatGuestPhase.Waiting:
                    if (_heroWait != null) frames = _heroWait[purpose][color];
                    overlay = Frame(_overlayWait, guest.Id);
                    break;
                case HabitatGuestPhase.Staying:
                    if (_heroCheer != null) frames = _heroCheer[purpose][color];
                    break;
                case HabitatGuestPhase.Dueling when guest.Purpose == HabitatGuestPurpose.Fight:
                    if (guest.LastDuelWorkersWon)
                    {
                        if (_heroHurt != null) frames = _heroHurt[0][color];
                        overlay = Frame(_overlayHurt, guest.Id);
                    }
                    else if (_heroCheer != null)
                    {
                        frames = _heroCheer[purpose][color];
                    }

                    break;
            }

            return Frame(frames, guest.Id);
        }

        // 종류 그림이 비어 있으면(그림 칸이 아직 없는 에셋) 슬라임으로 그린다.
        private Sprite[] WorkerFrames(HabitatWorker worker)
        {
            int kind = (int)worker.Kind;
            int evolved = worker.Evolved ? 1 : 0;
            if (kind < _workerSprites.Length && _workerSprites[kind][evolved].Length > 0) return _workerSprites[kind][evolved];
            return worker.Evolved ? _slimeEvolvedSprites : _slimeSprites;
        }

        private Sprite Frame(Sprite[] frames, int seed)
        {
            if (frames == null || frames.Length == 0) return null;
            int frame = Mathf.FloorToInt(Time.time * art.FramesPerSecond) + seed;
            return frames[(frame % frames.Length + frames.Length) % frames.Length];
        }

        private SpriteRenderer NewSprite(string name, Transform parent, Vector3 position, Sprite sprite, int order)
        {
            GameObject go = NewChild(name, parent);
            go.transform.localPosition = position;
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = order;
            if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
            return renderer;
        }

        private void OnDestroy()
        {
            _sprites?.Release();
            ReleaseOwned(_terrainSprite);
            ReleaseOwned(_terrainTexture);
            ReleaseOwned(_gridSprite);
            ReleaseOwned(_gridTexture);
            ReleaseOwned(_square);
        }

        private static void ReleaseOwned(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Destroy(value);
            else DestroyImmediate(value);
        }

        private void SyncFacilities(HabitatWorld world)
        {
            List<HabitatFacility> facilities = world.State.Facilities;
            while (_facilities.Count < facilities.Count) _facilities.Add(CreateFacilityVisual(_facilities.Count));

            HabitatFacility selected = controller.SelectedFacility;
            int movingId = controller.MovingFacilityId;
            IReadOnlyList<HabitatFacility> route = controller.RoutePreview;
            int heroStrength = HabitatChallengeRules.Strength(world.Settings, HabitatChallengeRules.FinalStage);
            Camera fieldCamera = controller.FieldCamera;
            float routeZoom = fieldCamera != null ? fieldCamera.orthographicSize / RouteLabelFitOrtho : 1f;
            for (int i = 0; i < _facilities.Count; i++)
            {
                FacilityVisual visual = _facilities[i];
                bool active = i < facilities.Count;
                if (visual.Root.activeSelf != active) visual.Root.SetActive(active);
                if (!active) continue;

                SyncRouteLabel(world, visual, facilities[i], route, heroStrength, routeZoom);
                HabitatFacility facility = facilities[i];
                visual.Root.transform.localPosition = HabitatFieldMath.FacilityCenter(facility.Cell);
                bool regenerating = HabitatFacilityRules.IsRegenerating(facility);
                Color kindColor = facility.Kind == HabitatFacilityKind.Ore ? HudPalette.HabitatOre : HudPalette.HabitatPlant;
                visual.Body.color = art != null ? HudPalette.Deep : Color.Lerp(kindColor, HudPalette.HabitatPortal, regenerating ? 0.75f : 0.55f);
                bool ore = facility.Kind == HabitatFacilityKind.Ore;
                if (visual.Ore.activeSelf != ore) visual.Ore.SetActive(ore);
                if (visual.Plant.activeSelf == ore) visual.Plant.SetActive(!ore);
                bool highlighted = selected != null && selected.Id == facility.Id;
                visual.Frame.color = facility.Id == movingId ? HudPalette.Warn : highlighted ? HudPalette.BorderAccent : HudPalette.Deep;
                if (art != null)
                {
                    // 그림 위에서는 고름 · 옮김 때만 테두리 판을 깔아 바닥을 가리지 않는다.
                    bool framed = highlighted || facility.Id == movingId;
                    if (visual.Frame.enabled != framed) visual.Frame.enabled = framed;
                    SyncFacilityArt(world, visual, facility, regenerating);
                }

                int max = HabitatFacilityRules.MaxStock(world.Settings, facility);
                float amount = regenerating ? 1f - facility.RegenRemaining / world.Settings.BaseRegenSeconds : (float)facility.Stock / max;
                // 그림이 있으면 재고 막대를 쓰지 않는다(2026-12-10 사용자 "체력바 없애자").
                if (art == null) SetFill(visual.Fill, amount, regenerating ? HudPalette.Magic : HudPalette.Gain);
                int regen = HabitatFacilityRules.IsRegenerating(facility) ? Mathf.CeilToInt(HabitatFacilityRules.RegenSecondsLeft(facility, world.RegenSum(facility))) : 0;
                int assigned = HabitatWorkerRules.CountAssigned(world.State.Workers, facility.Id);
                int working = CountWorking(world, facility.Id);
                int power = HabitatDuelRules.FacilityPower(world.Settings, world.State.Workers, facility);
                // 일꾼 줄은 카드 안 맨 아래 한 줄이고, 일꾼이 없으면 숨긴다(2026-12-09 사용자 · 목업 habitat-facility-label "이대로 구현").
                if (visual.Workers.activeSelf != assigned > 0) visual.Workers.SetActive(assigned > 0);
                if (assigned != visual.ShownAssigned || working != visual.ShownWorking || power != visual.ShownPower)
                {
                    visual.ShownAssigned = assigned;
                    visual.ShownWorking = working;
                    visual.ShownPower = power;
                    // 일꾼 수 · 힘은 글자로 적는다. 쉬는 일꾼 수는 따로 적는다.
                    if (assigned == working) visual.WorkerLabel.SetText("일꾼 {0} · 힘 {1}", (float)assigned, (float)power);
                    else visual.WorkerLabel.SetText("일꾼 {0} · 힘 {1} · 쉼 {2}", (float)assigned, (float)power, (float)(assigned - working));
                }

                if (visual.ShownStock == facility.Stock && visual.ShownMax == max && visual.ShownRegen == regen && visual.ShownKind == facility.Kind) continue;

                visual.ShownStock = facility.Stock;
                visual.ShownMax = max;
                visual.ShownRegen = regen;
                visual.ShownKind = facility.Kind;
                string kindName = facility.Kind == HabitatFacilityKind.Ore ? "수정 광맥" : "버섯밭";
                if (regen > 0) visual.Label.SetText(kindName + "\n재생 {0}", regen);
                else visual.Label.SetText(kindName + "\n{0}/{1}", (float)facility.Stock, (float)max);
            }
        }

        // 길 위 시설 머리에 "순서 · 힘"을 띄운다. 용사보다 세면 민트, 같으면 금색, 약하면 빨강.
        private void SyncRouteLabel(HabitatWorld world, FacilityVisual visual, HabitatFacility facility, IReadOnlyList<HabitatFacility> route, int heroStrength, float zoom)
        {
            int order = 0;
            for (int i = 0; i < route.Count; i++)
            {
                if (route[i].Id != facility.Id) continue;
                order = i + 1;
                break;
            }

            int power = order > 0 ? HabitatDuelRules.FacilityPower(world.Settings, world.State.Workers, facility) : 0;
            int key = order * 1024 + power;
            if (key != visual.ShownRouteKey)
            {
                visual.ShownRouteKey = key;
                if (visual.RouteLabel == null) visual.RouteLabel = CreateRouteLabel(visual.Root.transform);
                visual.RouteLabel.enabled = order > 0;
                if (order > 0)
                {
                    visual.RouteLabel.SetText("{0} · 힘 {1}", (float)order, (float)power);
                    visual.RouteLabel.color = power > heroStrength ? HudPalette.HabitatMint : power == heroStrength ? HudPalette.HabitatGold : HudPalette.Loss;
                }
            }

            // 카메라를 당기거나 밀면 바닥 기준 크기 · 높이를 같은 비율로 바꿔 화면에서 같은 크기로 보이게 한다.
            if (order == 0 || visual.RouteLabel == null || Mathf.Approximately(visual.ShownRouteZoom, zoom)) return;

            visual.ShownRouteZoom = zoom;
            visual.RouteLabel.fontSize = facilityLabelSize * RouteLabelScale * zoom;
            visual.RouteLabel.transform.localPosition = new Vector3(0f, RouteLabelY + RouteLabelLift * zoom, 0f);
        }

        private TextMeshPro CreateRouteLabel(Transform root)
        {
            TextMeshPro label = NewLabel("RouteLabel", root, new Vector3(0f, RouteLabelY, 0f), facilityLabelSize, HudPalette.HabitatMint);
            label.outlineWidth = LabelOutlineWidth;
            label.outlineColor = HudPalette.HabitatInk;
            return label;
        }

        // 놓인 장식을 칸마다 하나씩 그린다. 장면이 여럿인 장식(촛불 · 모닥불)은 타오른다. 치우기 모드에서는 누를 장식을 노랗게 짚는다.
        private void SyncDecorations(HabitatWorld world)
        {
            List<HabitatDecoration> decorations = world.State.Decorations;
            if (_placedDecorRoot == null) _placedDecorRoot = NewChild("PlacedDecorations", transform).transform;
            while (_placedDecor.Count < decorations.Count)
            {
                SpriteRenderer created = NewSprite($"PlacedDecor_{_placedDecor.Count}", _placedDecorRoot, Vector3.zero, null, FacilityOrder);
                _placedDecor.Add(created);
            }

            bool clearing = controller.Mode == HabitatPlayMode.ClearDecoration;
            for (int i = 0; i < _placedDecor.Count; i++)
            {
                SpriteRenderer renderer = _placedDecor[i];
                bool active = i < decorations.Count;
                if (renderer.gameObject.activeSelf != active) renderer.gameObject.SetActive(active);
                if (!active) continue;

                HabitatDecoration decoration = decorations[i];
                renderer.transform.localPosition = HabitatFieldMath.CellCenter(decoration.Cell);
                int kind = (int)decoration.Kind;
                Sprite[] frames = kind >= 0 && kind < _placedDecorSprites.Length ? _placedDecorSprites[kind] : null;
                if (frames != null && frames.Length > 0)
                {
                    renderer.sprite = Frame(frames, decoration.Id);
                    renderer.transform.localScale = Vector3.one;
                    renderer.color = clearing && controller.HasHover && controller.HoverCell == decoration.Cell ? HudPalette.Warn : Color.white;
                }
                else
                {
                    // 그림이 없는 에셋이면 작은 판으로 대신한다.
                    renderer.sprite = _square;
                    renderer.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
                    renderer.color = HudPalette.HabitatGold;
                }
            }
        }

        // 강화 단계 · 빈 모습으로 무리를 고르고, 붙은 일꾼 수만큼 슬라임을 보인다.
        private void SyncFacilityArt(HabitatWorld world, FacilityVisual visual, HabitatFacility facility, bool regenerating)
        {
            if (visual.ShownDim != regenerating || visual.ShownKind != facility.Kind || visual.ShownUpgrades != facility.Upgrades || visual.ShownStock < 0)
            {
                visual.ShownDim = regenerating;
                visual.ShownUpgrades = facility.Upgrades;
                // 강화할수록 무리가 늘고, 다 캐서 재생 중이면 무리 대신 돌무더기가 남는다(2026-12-10 사용자 A안).
                SyncClusterLook(visual.OreArt, facility.Upgrades, regenerating);
                SyncClusterLook(visual.PlantArt, facility.Upgrades, regenerating);
            }

            if (visual.Slimes == null) return;

            // 붙은 일꾼 하나에 슬라임 하나. 진화한 일꾼은 푸르게, 쉬는 일꾼은 납작 · 어둡게 멈추고 z를 띄운다(2026-12-10 사용자 A안).
            int shown = 0;
            List<HabitatWorker> workers = world.State.Workers;
            for (int i = 0; i < workers.Count && shown < visual.Slimes.Length; i++)
            {
                HabitatWorker worker = workers[i];
                if (worker.FacilityId != facility.Id) continue;

                SpriteRenderer slime = visual.Slimes[shown];
                bool resting = !HabitatWorkerRules.IsWorking(worker);
                Sprite[] frames = WorkerFrames(worker);
                if (!slime.enabled) slime.enabled = true;
                slime.sprite = resting ? (frames.Length > 0 ? frames[0] : null) : Frame(frames, facility.Id + shown);
                int restState = resting ? 1 : 0;
                if (visual.ShownResting[shown] != restState)
                {
                    visual.ShownResting[shown] = restState;
                    slime.color = resting ? HudPalette.TextDim : Color.white;
                    slime.transform.localScale = resting ? new Vector3(1f, RestingSquash, 1f) : Vector3.one;
                    visual.SlimeZs[shown].enabled = resting;
                }

                shown++;
            }

            for (int i = shown; i < visual.Slimes.Length; i++)
            {
                if (visual.Slimes[i].enabled) visual.Slimes[i].enabled = false;
                if (visual.SlimeZs[i].enabled) visual.SlimeZs[i].enabled = false;
                visual.ShownResting[i] = -1;
            }
        }

        private void SyncGuests(HabitatWorld world)
        {
            List<HabitatGuest> guests = world.State.Guests;
            while (_guests.Count < guests.Count) _guests.Add(CreateGuestVisual(_guests.Count));
            RankWalkers(guests);

            for (int i = 0; i < _guests.Count; i++)
            {
                GuestVisual visual = _guests[i];
                bool active = i < guests.Count;
                bool justShown = active && !visual.Root.activeSelf;
                if (visual.Root.activeSelf != active) visual.Root.SetActive(active);
                if (!active) continue;

                int lead = _lineLead[i];
                SyncGuest(world, visual, guests[i], justShown, 0, lead >= 0 ? guests[lead] : null, _lineBack[i]);
            }

            // 도전자는 일반 손님 목록 밖에 있다(C8). 도전자 그림으로 그리고 글자에 단계를 붙인다.
            HabitatChallenge challenge = world.State.Challenge;
            bool challengerShown = challenge.IsActive && challenge.Guest.Phase != HabitatGuestPhase.Gone;
            if (_challenger == null)
            {
                if (!challengerShown) return;
                _challenger = CreateGuestVisual(ChallengerVisualIndex);
                _challenger.Root.SetActive(false);
            }

            bool challengerJustShown = challengerShown && !_challenger.Root.activeSelf;
            if (_challenger.Root.activeSelf != challengerShown) _challenger.Root.SetActive(challengerShown);
            if (!challengerShown) return;

            SyncGuest(world, _challenger, challenge.Guest, challengerJustShown, challenge.Stage, null, 0);
            // 도전 모험가는 검 · 흰 윤곽선 · 크게(C안), 최종 용사는 더 크게 금빛으로 그린다(2026-12-10 사용자). 발끝 기준으로 키운다.
            if (art != null && _challengerSprites.Length > 0)
            {
                bool final = challenge.Stage == HabitatChallengeRules.FinalStage;
                _challenger.Body.transform.localScale = Vector3.one * (art.ChallengerScale * (final ? FinalChallengerBoost : 1f));
                _challenger.Body.color = final ? HudPalette.HabitatGold : Color.white;
                _challenger.Label.transform.localPosition = new Vector3(0f, final ? FinalChallengerLabelY : GuestLabelY, 0f);
            }
        }

        // challengeStage가 0보다 크면 도전자다. lead가 있으면 그 손님 길의 back칸 뒤에 그린다(줄 그리기).
        private void SyncGuest(HabitatWorld world, GuestVisual visual, HabitatGuest guest, bool justShown, int challengeStage, HabitatGuest lead, int back)
        {
            {
                HabitatGuest owner = lead != null && back > 0 ? lead : guest;
                int step = owner == guest ? guest.PathStep : owner.PathStep - back;
                Vector3 position = step < 0 ? HabitatFieldMath.CellCenter(world.Map.ToCell(owner.Path[0])) : PathPosition(world.Map, owner, step);
                // 사다리를 타는 동안(약 1초, R7)은 그림을 숨긴다.
                bool climbing = step >= 0 && step < owner.Path.Count - 1 && world.IsLadderStep(owner.Path[step], owner.Path[step + 1]);
                // 사다리에서 내려온 첫 박자는 미끄러지지 않고 바로 선다.
                bool reappeared = !climbing && !visual.Body.enabled;
                if (visual.Body.enabled == climbing) visual.Body.enabled = !climbing;
                if (climbing)
                {
                    if (visual.Overlay != null) visual.Overlay.enabled = false;
                    SetLabelShown(visual.Label, false);
                    SetBackShown(visual.GreetBack, false);
                    return;
                }

                // 고전 게임처럼 정해진 박자에만 그림 픽셀 단위로 옮긴다. 그 사이에는 제자리다.
                // 줄 순서가 바뀌어 그릴 자리가 튀면 걸음보다 조금 빠르게 따라간다.
                bool move = _moveNow || justShown;
                if (move && !justShown && !reappeared) position = CatchUp(world, visual, position);
                if (move) visual.LastMoveTime = Time.time;
                position = move ? HabitatFieldMath.SnapToArtPixel(position) : visual.Root.transform.localPosition;
                if (art != null)
                {
                    // 영웅은 발이 칸 아래쪽에 닿게 세우고, 왼쪽으로 걸으면 뒤집는다.
                    float dx = position.x - visual.Root.transform.localPosition.x;
                    if (Mathf.Abs(dx) > 0.001f) visual.Body.flipX = dx < 0f;
                    Sprite overlay = null;
                    visual.Body.sprite = challengeStage > 0 && _challengerSprites.Length > 0 ? Frame(_challengerSprites, guest.Id) : HeroFrame(guest, out overlay);
                    // 걷는 동안은 걸음 박자마다 1픽셀 통통 뛴다(①). 시트에 걷기 동작이 없다.
                    bool hop = guest.Phase == HabitatGuestPhase.Walking && ((Mathf.FloorToInt(Time.time * art.FramesPerSecond * 2f) + guest.Id) & 1) == 1;
                    Vector3 bodyPosition = new Vector3(0f, HeroBodyY + (hop ? 1f / HabitatArtSO.PixelsPerUnit : 0f), 0f);
                    visual.Body.transform.localPosition = bodyPosition;
                    if (visual.Overlay != null)
                    {
                        visual.Overlay.enabled = overlay != null;
                        visual.Overlay.sprite = overlay;
                        visual.Overlay.flipX = visual.Body.flipX;
                        visual.Overlay.transform.localPosition = bodyPosition;
                    }
                }
                else
                {
                    visual.MineTool.SetActive(guest.Purpose == HabitatGuestPurpose.Mine);
                    visual.GatherTool.SetActive(guest.Purpose == HabitatGuestPurpose.Gather);
                    visual.FightTool.SetActive(guest.Purpose == HabitatGuestPurpose.Fight);
                    visual.Body.color = guest.Purpose == HabitatGuestPurpose.Mine ? HudPalette.Info
                        : guest.Purpose == HabitatGuestPurpose.Gather ? HudPalette.Gain : HudPalette.Loss;
                }

                visual.Root.transform.localPosition = position;
                if (guest.Purpose == HabitatGuestPurpose.Fight)
                {
                    SetLabelShown(visual.Label, true);
                    SetBackShown(visual.GreetBack, false);
                    SyncFightLabel(visual, guest, challengeStage, challengeStage > 0 ? world.State.Challenge : null);
                    return;
                }

                // 채굴 · 채집 손님 글자는 기다림과 마우스를 올린 칸에서만 보인다(2026-12-09 사용자 "채집 손님 글자 숨기기" · 목업 "이대로 구현").
                bool hovered = controller.HasHover && HabitatFieldMath.WorldToCell(visual.Root.transform.position) == controller.HoverCell;
                // 단골은 들어온 뒤 몇 초 금빛 인사를 띄우고, 그 뒤에는 다른 손님처럼 숨기되 이름을 앞에 붙인다(2026-12-14 사용자 "나: 들어올 때 한 번 + 소식판").
                bool regular = !string.IsNullOrEmpty(guest.RegularName);
                bool greeting = HabitatRegularRules.IsGreeting(world.Settings, world.State, guest);
                SetLabelShown(visual.Label, greeting || guest.Phase == HabitatGuestPhase.Waiting || hovered);
                SetBackShown(visual.GreetBack, greeting);

                visual.Label.color = greeting ? HudPalette.HabitatGold : HudPalette.Text;
                int shown = greeting ? -2 : guest.Phase == HabitatGuestPhase.Waiting ? Mathf.CeilToInt(guest.WaitRemaining) : 0;
                if (visual.ShownState == shown && visual.ShownGuestId == guest.Id
                    && visual.ShownPhase == guest.Phase && visual.ShownPurpose == guest.Purpose) return;

                visual.ShownState = shown;
                visual.ShownGuestId = guest.Id;
                visual.ShownPhase = guest.Phase;
                visual.ShownPurpose = guest.Purpose;
                if (greeting)
                {
                    visual.Label.SetText(guest.RegularName + " 또 왔어요 · {0}번째", guest.RegularVisits);
                    FitGreetBack(visual);
                    return;
                }

                string head = regular ? guest.RegularName + " · " : string.Empty;
                switch (guest.Phase)
                {
                    case HabitatGuestPhase.Waiting: visual.Label.SetText(head + "기다림 {0}", shown); break;
                    case HabitatGuestPhase.Using: visual.Label.SetText(head + (guest.Purpose == HabitatGuestPurpose.Mine ? "채굴 중" : "채집 중")); break;
                    case HabitatGuestPhase.Staying: visual.Label.SetText(head + "만족"); break;
                    case HabitatGuestPhase.Leaving: visual.Label.SetText(head + "귀환"); break;
                    default: visual.Label.SetText(regular ? guest.RegularName : string.Empty); break;
                }
            }
        }

        private static void SetLabelShown(TextMeshPro label, bool shown)
        {
            if (label.enabled != shown) label.enabled = shown;
        }

        private static void SetBackShown(SpriteRenderer back, bool shown)
        {
            if (back.enabled != shown) back.enabled = shown;
        }

        // 인사 글이 바뀔 때만 띠를 글자 크기에 맞춘다.
        private static void FitGreetBack(GuestVisual visual)
        {
            visual.Label.ForceMeshUpdate();
            Bounds bounds = visual.Label.textBounds;
            Transform back = visual.GreetBack.transform;
            back.localPosition = new Vector3(bounds.center.x, bounds.center.y, 0f);
            back.localScale = new Vector3(bounds.size.x + GreetBackPadding.x, bounds.size.y + GreetBackPadding.y, 1f);
        }

        // 전투 모험가는 힘 · 체력을 늘 보이고(K8-16), 대결 중에는 결과와 두 힘을 보인다.
        private static void SyncFightLabel(GuestVisual visual, HabitatGuest guest, int challengeStage, HabitatChallenge challenge)
        {
            bool dueling = guest.Phase == HabitatGuestPhase.Dueling;
            if (visual.ShownGuestId == guest.Id && visual.ShownPurpose == guest.Purpose
                && visual.ShownPhase == guest.Phase && visual.ShownHealth == guest.Health
                && visual.ShownStrength == guest.Strength && visual.ShownDuelPower == guest.LastDuelPower
                && visual.ShownWon == guest.LastDuelWorkersWon) return;

            visual.ShownGuestId = guest.Id;
            visual.ShownPurpose = guest.Purpose;
            visual.ShownPhase = guest.Phase;
            visual.ShownHealth = guest.Health;
            visual.ShownStrength = guest.Strength;
            visual.ShownDuelPower = guest.LastDuelPower;
            visual.ShownWon = guest.LastDuelWorkersWon;
            visual.Label.color = dueling ? guest.LastDuelWorkersWon ? HudPalette.Gain : HudPalette.Loss : HudPalette.Text;
            if (challengeStage > 0)
            {
                // 도전자는 한 시설과 한 번만 싸우므로 체력은 보이지 않는다(C10).
                bool final = challengeStage == HabitatChallengeRules.FinalStage;
                int lap = challenge != null ? challenge.Lap : 1;
                // 용사 n회차는 지금 몇 번째 시설인지 붙인다(2026-12-10 사용자 "용사 뒤 끝없는 도전").
                string hero = lap > 1 ? $"용사 {lap}회차 {System.Math.Min(challenge.Cleared + 1, lap)}/{lap}" : "용사";
                if (guest.Phase == HabitatGuestPhase.Leaving)
                {
                    if (final) visual.Label.SetText(lap > 1 ? $"용사 {lap}회차 · 귀환" : "용사 · 귀환");
                    else visual.Label.SetText("도전 {0}단계 · 귀환", (float)challengeStage);
                }
                else if (!dueling)
                {
                    if (final) visual.Label.SetText($"{hero} · 힘 {guest.Strength}");
                    else visual.Label.SetText("도전 {0}단계 · 힘 {1}", (float)challengeStage, (float)guest.Strength);
                }
                else if (guest.LastDuelWorkersWon) visual.Label.SetText("일꾼 승리 {0} 대 {1}", (float)guest.LastDuelPower, (float)guest.Strength);
                else visual.Label.SetText("도전자 승리 {0} 대 {1}", (float)guest.Strength, (float)guest.LastDuelPower);
                return;
            }

            if (guest.Phase == HabitatGuestPhase.Leaving) visual.Label.SetText("귀환 · 힘 {0} · 체력 {1}", (float)guest.Strength, (float)guest.Health);
            else if (!dueling) visual.Label.SetText("힘 {0} · 체력 {1}", (float)guest.Strength, (float)guest.Health);
            // 결투 결과는 시설 위 떠오르는 글자가 보여 주므로, 시설 글자를 덮지 않게 머리 글자를 비운다(2026-12-11 사용자).
            else visual.Label.SetText(string.Empty);
        }

        private void SyncPlacement(HabitatWorld world)
        {
            HabitatPlayMode mode = controller.Mode;
            bool placing = controller.IsPlacing;
            bool slime = mode == HabitatPlayMode.HireSlime || mode == HabitatPlayMode.MoveWorker;
            bool decorating = controller.IsDecorating;
            bool showGhost = (placing || slime || decorating) && controller.HasHover;
            if (_ghost.enabled != showGhost) _ghost.enabled = showGhost;
            if (showGhost)
            {
                // 놓기는 2×2 미리보기, 슬라임은 누른 칸 한 칸이다.
                _ghost.transform.localScale = placing ? new Vector3(2f, 2f, 1f) : Vector3.one;
                _ghost.transform.localPosition = placing ? HabitatFieldMath.FacilityCenter(controller.HoverOrigin) : HabitatFieldMath.CellCenter(controller.HoverCell);
                bool valid = placing || decorating ? controller.HoverValid : controller.IsGridCellOpen(controller.HoverCell);
                _ghost.color = valid ? HudPalette.HabitatGhostValid : HudPalette.HabitatGhostInvalid;
            }

            bool grid = controller.ShowsGrid;
            if (_grid.enabled != grid) _grid.enabled = grid;

            int outline = grid || controller.Window == HabitatSideWindow.Install || controller.Window == HabitatSideWindow.Camp || controller.PopupNode >= 0 ? controller.SelectedNode : -1;
            if (outline != _shownOutline)
            {
                _shownOutline = outline;
                for (int i = 0; i < _outlines.Length; i++) _outlines[i].SetActive(i == outline);
            }

            int stamp = HabitatLayoutStamp.Compute(world.State.Facilities, world.State.Decorations);
            if (stamp != _decorStamp)
            {
                _decorStamp = stamp;
                HideCoveredDecor(world);
            }

            int key = TintKey(world, stamp);
            if (key == _tintKey) return;
            _tintKey = key;
            PaintNodes(world, grid);
        }

        // 노드 열림 · 모드 · 배치 · 붙은 일꾼이 바뀔 때만 색을 다시 칠한다.
        private int TintKey(HabitatWorld world, int stamp)
        {
            unchecked
            {
                int key = 17;
                List<int> open = world.State.OpenNodes;
                for (int i = 0; i < open.Count; i++) key = key * 31 + open[i] + 1;
                key = key * 31 + (int)controller.Mode;
                if (controller.Mode == HabitatPlayMode.None) return key;
                key = key * 31 + (int)controller.PlaceKind;
                key = key * 31 + controller.MovingFacilityId;
                key = key * 31 + controller.MovingWorkerId;
                key = key * 31 + stamp;
                List<HabitatWorker> workers = world.State.Workers;
                for (int i = 0; i < workers.Count; i++) key = key * 31 + workers[i].FacilityId + 2;
                return key;
            }
        }

        // 잠긴 노드는 어둡게(R6), 칸 그리드에서는 다른 구역 노드를 어둡게 하고 누를 수 있는 칸은 밝게 · 없는 칸은 더 어둡게 한다(R9 · R10).
        private void PaintNodes(HabitatWorld world, bool grid)
        {
            HabitatMap map = world.Map;
            Color shade = HudPalette.HabitatInk;
            int nodeCount = map.NodeCount;
            bool[] relevant = new bool[nodeCount];
            for (int node = 0; node < nodeCount; node++) relevant[node] = grid && controller.IsGridNodeRelevant(node);

            for (int i = 0; i < _nodeArt.Count; i++)
            {
                int node = _nodeArtNode[i];
                int cell = _nodeArtCell[i];
                Color color = _nodeArtBase[i];
                if (!map.IsNodeOpen(node)) color = Color.Lerp(color, shade, LockedShade);
                else if (grid && !relevant[node]) color = Color.Lerp(color, shade, OtherRoleShade);
                else if (grid && cell >= 0)
                {
                    Vector2Int at = map.ToCell(cell);
                    color = !map.IsWater(at.x, at.y) && controller.IsGridCellOpen(at)
                        ? Color.Lerp(color, HudPalette.Gain, OpenTint)
                        : Color.Lerp(color, shade, BlockedShade);
                }

                color.a = _nodeArtBase[i].a;
                _nodeArt[i].color = color;
            }
        }

        private void HideCoveredDecor(HabitatWorld world)
        {
            List<HabitatFacility> facilities = world.State.Facilities;
            List<HabitatDecoration> decorations = world.State.Decorations;
            for (int i = 0; i < _decor.Count; i++)
            {
                bool covered = false;
                for (int f = 0; f < facilities.Count && !covered; f++) covered = HabitatGridRules.Covers(facilities[f].Cell, _decorCell[i].x, _decorCell[i].y);
                // 놓인 장식 아래의 바닥 장식도 숨긴다.
                for (int d = 0; d < decorations.Count && !covered; d++) covered = decorations[d].Cell == _decorCell[i];
                if (_decor[i].enabled == covered) _decor[i].enabled = !covered;
            }
        }

        // step은 guest 길의 칸 번호다. 진행도는 guest의 것을 쓴다(뒤 손님도 앞 손님과 같은 박자로 걷는다).
        private static Vector3 PathPosition(HabitatMap map, HabitatGuest guest, int step)
        {
            if (guest.Path.Count == 0) return HabitatFieldMath.CellCenter(map.Entry);

            step = Mathf.Clamp(step, 0, guest.Path.Count - 1);
            Vector3 from = HabitatFieldMath.CellCenter(map.ToCell(guest.Path[step]));
            if (step >= guest.Path.Count - 1) return from;

            Vector3 to = HabitatFieldMath.CellCenter(map.ToCell(guest.Path[step + 1]));
            return Vector3.Lerp(from, to, guest.StepProgress);
        }

        // 같은 칸에서 같은 다음 칸으로 걷는 손님은 한 줄로 세운다(2026-12-15 사용자 "앞 파티원 전에 있었던 칸으로 이동").
        // 가장 앞선 손님이 제자리, 나머지는 그 손님이 지나온 칸에 하나씩 뒤로 그린다. 규칙 위치 · 도착 시간은 그대로다.
        private void RankWalkers(List<HabitatGuest> guests)
        {
            while (_lineLead.Count < guests.Count)
            {
                _lineLead.Add(-1);
                _lineBack.Add(0);
            }

            for (int i = 0; i < guests.Count; i++)
            {
                _lineLead[i] = -1;
                _lineBack[i] = 0;
                HabitatGuest guest = guests[i];
                if (!Walks(guest)) continue;

                int lead = i;
                int back = 0;
                for (int j = 0; j < guests.Count; j++)
                {
                    HabitatGuest other = guests[j];
                    if (j == i || !Walks(other) || !SameStep(guest, other)) continue;
                    if (Ahead(other, guest)) back++;
                    if (Ahead(other, guests[lead])) lead = j;
                }

                _lineLead[i] = lead;
                _lineBack[i] = back;
            }
        }

        private static bool Walks(HabitatGuest guest) =>
            (guest.Phase == HabitatGuestPhase.Walking || guest.Phase == HabitatGuestPhase.Leaving) && guest.PathStep >= 0 && guest.PathStep < guest.Path.Count - 1;

        private static bool SameStep(HabitatGuest a, HabitatGuest b) =>
            a.Path[a.PathStep] == b.Path[b.PathStep] && a.Path[a.PathStep + 1] == b.Path[b.PathStep + 1];

        private static bool Ahead(HabitatGuest a, HabitatGuest b) => a.StepProgress > b.StepProgress || (a.StepProgress == b.StepProgress && a.Id < b.Id);

        // 걸음의 1.6배로 따라간다. 세 칸 넘게 벌어지면(새로 들어옴 등) 바로 옮긴다.
        private static Vector3 CatchUp(HabitatWorld world, GuestVisual visual, Vector3 target)
        {
            Vector3 current = visual.Root.transform.localPosition;
            float gap = Vector3.Distance(current, target);
            float reach = world.Settings.WalkTilesPerSecond * CatchUpRate * Mathf.Max(0f, Time.time - visual.LastMoveTime);
            return gap <= reach || gap > CatchUpSnapTiles ? target : Vector3.MoveTowards(current, target, reach);
        }

        private FacilityVisual CreateFacilityVisual(int index)
        {
            GameObject root = NewChild($"Facility_{index}", transform);
            SpriteRenderer frame = NewSquare("Frame", root.transform, Vector3.zero, new Vector2(FacilityFrameSize, FacilityFrameSize), HudPalette.Deep, FacilityOrder);
            Vector3 bodyPosition = art != null ? new Vector3(0f, ArtPlateY, 0f) : Vector3.zero;
            Vector2 bodySize = art != null ? new Vector2(FacilityBodySize, ArtPlateHeight) : new Vector2(FacilityBodySize, FacilityBodySize);
            SpriteRenderer body = NewSquare("Body", root.transform, bodyPosition, bodySize, HudPalette.HabitatOre, FacilityOrder + 1);
            // 그림이 있으면 아래 어두운 판을 그리지 않는다. 판만 남으면 빈칸처럼 보인다(2026-12-10 사용자).
            if (art != null) body.enabled = false;
            GameObject ore = art != null ? CreateCluster(root.transform, "Crystals", _crystalSprites, _crystalBonusSprite) : CreateFacilityArt(root.transform, true);
            GameObject plant = art != null ? CreateCluster(root.transform, "Mushrooms", _mushroomSprites, _mushroomBonusSprite) : CreateFacilityArt(root.transform, false);
            ore.transform.localPosition = new Vector3(0f, ArtLift, 0f);
            plant.transform.localPosition = new Vector3(0f, ArtLift, 0f);
            SpriteRenderer slime = null;
            if (art != null)
            {
                slime = NewSprite("Slime", root.transform, new Vector3(SlimeOffset.x, SlimeOffset.y, 0f), null, FacilityOrder + SlimeOrders[0]);
                slime.enabled = false;
            }
            SpriteRenderer track = NewSquare("StockTrack", root.transform, new Vector3(0f, StockBarY, 0f), new Vector2(1.45f, 0.13f), HudPalette.Deep, FacilityOrder + 3);
            SpriteRenderer fill = NewSquare("StockFill", root.transform, new Vector3(0f, StockBarY, 0f), new Vector2(1.4f, 0.08f), HudPalette.Gain, FacilityOrder + 4);
            // 광물 · 식물 그림에는 재고 막대를 그리지 않는다. 남은 양은 이름표 숫자로 본다(2026-12-10 사용자 "체력바 없애자").
            if (art != null)
            {
                track.enabled = false;
                fill.enabled = false;
            }
            TextMeshPro label = NewLabel("Label", root.transform, new Vector3(0f, art != null ? ArtLabelY : FacilityLabelY, 0f), facilityLabelSize, HudPalette.Text);
            if (art != null)
            {
                label.outlineWidth = LabelOutlineWidth;
                label.outlineColor = HudPalette.HabitatInk;
            }
            // 일꾼 줄은 카드(몸통 1.7) 안 맨 아래에 두어, 시설을 붙여 놓아도 아래 시설을 덮지 않는다.
            SpriteRenderer workers = NewSquare("Workers", root.transform, new Vector3(0f, WorkerLineY, 0f), new Vector2(FacilityBodySize, 0.26f), HudPalette.Deep, FacilityOrder + 2);
            TextMeshPro workerLabel = NewLabel("WorkerLabel", workers.transform.parent, new Vector3(0f, WorkerLineY, 0f), guestLabelSize, HudPalette.AccentSoft);
            workerLabel.rectTransform.sizeDelta = new Vector2(FacilityBodySize - 0.1f, 0.26f);
            workerLabel.enableAutoSizing = true;
            workerLabel.fontSizeMin = 1f;
            workerLabel.fontSizeMax = guestLabelSize;
            workerLabel.transform.SetParent(workers.transform, true);
            workers.gameObject.SetActive(false);
            FacilityVisual created = new FacilityVisual(root, frame, body, label, workers.gameObject, workerLabel, ore, plant, fill, slime);
            if (slime != null) CreateSlimes(created, root.transform, slime);
            return created;
        }

        // 첫째 슬라임은 효과 연출이 쓰는 기존 칸이다. 나머지 둘과 쉬는 표시 z를 더 만든다.
        private void CreateSlimes(FacilityVisual visual, Transform root, SpriteRenderer first)
        {
            int count = SlimeOffsets.Length;
            visual.Slimes = new SpriteRenderer[count];
            visual.SlimeZs = new TextMeshPro[count];
            visual.ShownResting = new int[count];
            for (int i = 0; i < count; i++)
            {
                Vector3 position = new Vector3(SlimeOffsets[i].x, SlimeOffsets[i].y, 0f);
                SpriteRenderer slime = i == 0 ? first : NewSprite("Slime" + i, root, position, null, FacilityOrder + SlimeOrders[i]);
                slime.enabled = false;
                visual.Slimes[i] = slime;
                TextMeshPro z = NewLabel("SlimeZ" + i, root, position + SlimeZOffset, guestLabelSize, HudPalette.HabitatCream);
                z.SetText("z");
                z.enabled = false;
                visual.SlimeZs[i] = z;
                visual.ShownResting[i] = -1;
            }
        }

        // 자식 순서: 왼쪽 · 가운데(뒤) · 오른쪽 · 앞줄 · 돌무더기 둘. 자리와 보임은 SyncClusterLook이 강화 단계로 정한다.
        private GameObject CreateCluster(Transform parent, string name, Sprite[] sprites, Sprite bonus)
        {
            GameObject root = NewChild(name, parent);
            for (int i = 0; i < ClusterOffsets.Length; i++)
            {
                Sprite sprite = sprites.Length == 0 ? null : sprites[i % sprites.Length];
                // 가운데 하나를 뒤에 두어 세 개가 겹쳐 한 무리로 보이게 한다.
                NewSprite(name + i, root.transform, new Vector3(ClusterOffsets[i].x, ClusterOffsets[i].y, 0f), sprite, FacilityOrder + (i == 1 ? 1 : 2));
            }

            NewSprite(name + "Front", root.transform, new Vector3(FrontOffset.x, FrontOffset.y, 0f), bonus, FacilityOrder + 3);
            for (int i = 0; i < RubbleOffsets.Length; i++)
            {
                Sprite rubble = _rubbleSprites.Length == 0 ? null : _rubbleSprites[i % _rubbleSprites.Length];
                NewSprite(name + "Rubble" + i, root.transform, new Vector3(RubbleOffsets[i].x, RubbleOffsets[i].y, 0f), rubble, FacilityOrder + 2);
            }

            return root;
        }

        private static void SyncClusterLook(SpriteRenderer[] parts, int upgrades, bool empty)
        {
            if (parts.Length < ClusterRubble + RubbleOffsets.Length) return;

            bool pair = upgrades <= 0;
            parts[ClusterLeft].enabled = !empty;
            parts[ClusterRight].enabled = !empty;
            parts[ClusterCenter].enabled = !empty && !pair;
            parts[ClusterFront].enabled = !empty && upgrades >= 2;
            Vector2 left = pair ? PairOffsets[0] : ClusterOffsets[ClusterLeft];
            Vector2 right = pair ? PairOffsets[1] : ClusterOffsets[ClusterRight];
            parts[ClusterLeft].transform.localPosition = new Vector3(left.x, left.y, 0f);
            parts[ClusterRight].transform.localPosition = new Vector3(right.x, right.y, 0f);
            for (int i = 0; i < RubbleOffsets.Length; i++) parts[ClusterRubble + i].enabled = empty;
        }

        private GuestVisual CreateGuestVisual(int index)
        {
            GameObject root = NewChild($"Guest_{index}", transform);
            if (art != null)
            {
                SpriteRenderer hero = NewSprite("Body", root.transform, new Vector3(0f, HeroBodyY, 0f), null, GuestOrder);
                TextMeshPro heroLabel = NewLabel("Label", root.transform, new Vector3(0f, GuestLabelY, 0f), guestLabelSize, HudPalette.Text);
                GuestVisual heroVisual = new GuestVisual(root, hero, heroLabel, null, null, null, CreateGreetBack(heroLabel));
                heroVisual.Overlay = NewSprite("Overlay", root.transform, new Vector3(0f, HeroBodyY, 0f), null, GuestOrder + 1);
                heroVisual.Overlay.enabled = false;
                return heroVisual;
            }

            SpriteRenderer body = NewSquare("Body", root.transform, Vector3.zero, new Vector2(GuestWidth, GuestHeight), HudPalette.Info, GuestOrder);
            NewSquare("Head", root.transform, new Vector3(0f, 0.35f, 0f), new Vector2(0.32f, 0.27f), HudPalette.TextBody, GuestOrder + 1);
            GameObject mine = CreateTool(root.transform, HabitatGuestPurpose.Mine);
            GameObject gather = CreateTool(root.transform, HabitatGuestPurpose.Gather);
            GameObject fight = CreateTool(root.transform, HabitatGuestPurpose.Fight);
            TextMeshPro label = NewLabel("Label", root.transform, new Vector3(0f, GuestLabelY, 0f), guestLabelSize, HudPalette.Text);
            return new GuestVisual(root, body, label, mine, gather, fight, CreateGreetBack(label));
        }

        private SpriteRenderer CreateGreetBack(TextMeshPro label)
        {
            Color color = HudPalette.HabitatInk;
            color.a = GreetBackAlpha;
            SpriteRenderer back = NewSquare("GreetBack", label.transform, Vector3.zero, Vector2.one, color, LabelOrder - 1);
            back.enabled = false;
            return back;
        }

        private GameObject CreateFacilityArt(Transform parent, bool ore)
        {
            GameObject root = NewChild(ore ? "OreShape" : "PlantShape", parent);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 0.36f;
                float y = i == 1 ? 0.39f : 0.22f;
                if (ore)
                {
                    SpriteRenderer crystal = NewSquare("Crystal", root.transform, new Vector3(x, y, 0f), new Vector2(0.34f, 0.48f), HudPalette.Magic, FacilityOrder + 2);
                    crystal.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
                }
                else
                {
                    NewSquare("Stem", root.transform, new Vector3(x, y - 0.1f, 0f), new Vector2(0.06f, 0.35f), HudPalette.HabitatGrassDetail, FacilityOrder + 2);
                    NewSquare("Leaf", root.transform, new Vector3(x - 0.06f, y, 0f), new Vector2(0.3f, 0.2f), HudPalette.HabitatPlant, FacilityOrder + 2);
                    NewSquare("Leaf", root.transform, new Vector3(x + 0.08f, y + 0.12f, 0f), new Vector2(0.23f, 0.18f), HudPalette.Gain, FacilityOrder + 2);
                }
            }
            return root;
        }

        private GameObject CreateTool(Transform parent, HabitatGuestPurpose purpose)
        {
            GameObject root = NewChild(purpose + "Tool", parent);
            NewSquare("Handle", root.transform, new Vector3(0.29f, 0.05f, 0f), new Vector2(0.05f, 0.4f), HudPalette.TextDim, GuestOrder + 1);
            Vector2 size = purpose == HabitatGuestPurpose.Fight ? new Vector2(0.09f, 0.27f)
                : purpose == HabitatGuestPurpose.Gather ? new Vector2(0.2f, 0.19f) : new Vector2(0.27f, 0.08f);
            Color color = purpose == HabitatGuestPurpose.Gather ? HudPalette.HabitatPlant : HudPalette.TextBody;
            SpriteRenderer tip = NewSquare("Tip", root.transform, new Vector3(0.29f, 0.27f, 0f), size, color, GuestOrder + 1);
            if (purpose == HabitatGuestPurpose.Gather) tip.transform.localRotation = Quaternion.Euler(0f, 0f, 35f);
            if (purpose == HabitatGuestPurpose.Fight) NewSquare("Guard", root.transform, new Vector3(0.29f, 0.14f, 0f), new Vector2(0.23f, 0.05f), HudPalette.TextBody, GuestOrder + 1);
            return root;
        }

        private static void SetFill(SpriteRenderer fill, float amount, Color color)
        {
            float ratio = Mathf.Clamp01(amount);
            fill.transform.localScale = new Vector3(1.4f * ratio, 0.08f, 1f);
            fill.transform.localPosition = new Vector3(-0.7f + 0.7f * ratio, StockBarY, 0f);
            fill.enabled = ratio > 0f;
            fill.color = color;
        }

        private SpriteRenderer NewSquare(string name, Transform parent, Vector3 position, Vector2 size, Color color, int order)
        {
            GameObject go = NewChild(name, parent);
            go.transform.localPosition = position;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = _square;
            renderer.color = color;
            renderer.sortingOrder = order;
            if (spriteMaterial != null) renderer.sharedMaterial = spriteMaterial;
            return renderer;
        }

        private TextMeshPro NewLabel(string name, Transform parent, Vector3 position, float size, Color color)
        {
            GameObject go = NewChild(name, parent);
            go.transform.localPosition = position;
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(4f, 1.5f);
            text.sortingOrder = LabelOrder;
            return text;
        }

        private static int CountWorking(HabitatWorld world, int facilityId)
        {
            int count = 0;
            List<HabitatWorker> workers = world.State.Workers;
            for (int i = 0; i < workers.Count; i++)
            {
                if (workers[i].FacilityId == facilityId && HabitatWorkerRules.IsWorking(workers[i])) count++;
            }

            return count;
        }

        private static GameObject NewChild(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Color TileColor(HabitatTile tile)
        {
            switch (tile)
            {
                case HabitatTile.Grass:
                    return HudPalette.HabitatGrass;
                case HabitatTile.Stone:
                    return HudPalette.HabitatStone;
                case HabitatTile.Water:
                    return HudPalette.HabitatWaterShallow;
                default:
                    return HudPalette.HabitatDirt;
            }
        }

        private sealed class FacilityVisual
        {
            public FacilityVisual(GameObject root, SpriteRenderer frame, SpriteRenderer body, TextMeshPro label, GameObject workers, TextMeshPro workerLabel, GameObject ore, GameObject plant, SpriteRenderer fill, SpriteRenderer slime)
            {
                Slime = slime;
                OreArt = ore.GetComponentsInChildren<SpriteRenderer>(true);
                PlantArt = plant.GetComponentsInChildren<SpriteRenderer>(true);
                Ore = ore;
                Plant = plant;
                Fill = fill;
                Workers = workers;
                WorkerLabel = workerLabel;
                Root = root;
                Frame = frame;
                Body = body;
                Label = label;
            }

            public GameObject Root { get; }
            public SpriteRenderer Frame { get; }
            public SpriteRenderer Body { get; }
            public TextMeshPro Label { get; }
            public GameObject Ore { get; }
            public GameObject Plant { get; }
            public SpriteRenderer Fill { get; }
            public GameObject Workers { get; }
            public TextMeshPro WorkerLabel { get; }
            public SpriteRenderer Slime { get; }
            public SpriteRenderer[] Slimes { get; set; }
            public TextMeshPro[] SlimeZs { get; set; }
            public int[] ShownResting { get; set; }
            public SpriteRenderer[] OreArt { get; }
            public SpriteRenderer[] PlantArt { get; }
            public bool ShownDim { get; set; }
            public int ShownUpgrades { get; set; } = -1;
            public int ShownAssigned { get; set; } = -1;
            public int ShownWorking { get; set; } = -1;
            public int ShownPower { get; set; } = -1;
            public TextMeshPro RouteLabel { get; set; }
            public int ShownRouteKey { get; set; }
            public float ShownRouteZoom { get; set; }
            public int ShownStock { get; set; } = -1;
            public int ShownMax { get; set; } = -1;
            public int ShownRegen { get; set; } = -1;
            public HabitatFacilityKind ShownKind { get; set; }
        }

        private sealed class GuestVisual
        {
            public GuestVisual(GameObject root, SpriteRenderer body, TextMeshPro label, GameObject mine, GameObject gather, GameObject fight, SpriteRenderer greetBack)
            {
                GreetBack = greetBack;
                Root = root;
                Body = body;
                Label = label;
                MineTool = mine;
                GatherTool = gather;
                FightTool = fight;
            }

            public GameObject Root { get; }
            public SpriteRenderer Body { get; }
            public TextMeshPro Label { get; }
            public SpriteRenderer GreetBack { get; }
            public GameObject MineTool { get; }
            public GameObject GatherTool { get; }
            public GameObject FightTool { get; }
            public SpriteRenderer Overlay { get; set; }
            public int ShownHealth { get; set; } = -1;
            public int ShownStrength { get; set; } = -1;
            public int ShownDuelPower { get; set; } = -1;
            public bool ShownWon { get; set; }
            public int ShownGuestId { get; set; } = -1;
            public HabitatGuestPhase ShownPhase { get; set; }
            public HabitatGuestPurpose ShownPurpose { get; set; }
            public int ShownState { get; set; } = int.MinValue;
            public float LastMoveTime { get; set; }
        }
    }
}
