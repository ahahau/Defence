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
        private const int FacilityOrder = 5;
        private const int GuestOrder = 10;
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
        private const float ArtLabelY = -0.22f;
        private static readonly Vector2[] ClusterOffsets = { new Vector2(-0.5f, -0.05f), new Vector2(0f, 0.12f), new Vector2(0.5f, -0.05f) };
        private static readonly Vector2 SlimeOffset = new Vector2(0.55f, -0.12f);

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
        private Sprite[] _decorSprites;
        private Sprite[] _crystalSprites;
        private Sprite[] _mushroomSprites;
        private Sprite[] _slimeSprites;
        private Sprite[] _slimeEvolvedSprites;
        private Sprite[][][] _heroSprites;
        private readonly List<GuestVisual> _guests = new List<GuestVisual>();
        private Sprite _square;
        private Sprite _terrainSprite;
        private Texture2D _terrainTexture;
        private SpriteRenderer[] _tiles;
        private Color[] _tileColors;
        private SpriteRenderer _ghost;
        private bool _built;
        private int _overlayStamp;
        private HabitatPlayMode _overlayMode;
        private bool _overlayPlacing;
        private HabitatFacilityKind _overlayKind;
        private int _overlayMovingId;

        private void Start()
        {
            Build();
        }

        private void LateUpdate()
        {
            if (!_built) return;

            HabitatWorld world = controller.World;
            SyncFacilities(world);
            SyncGuests(world);
            SyncPlacement(world);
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
                        _tileColors[index] = Color.white;
                        _tiles[index] = NewSprite($"Tile_{x}_{y}", tileRoot, HabitatFieldMath.CellCenter(x, y), Pick(_floorSprites[(int)tile - 1], x, y), TileOrder);
                        continue;
                    }

                    // 같은 바닥이 이어져도 칸이 읽히게 체크 무늬로 조금씩 어둡게 한다.
                    Color color = TileColor(tile) * ((x + y) % 2 == 0 ? 1f : 0.93f);
                    color.a = 1f;
                    _tileColors[index] = color;
                    _tiles[index] = NewSquare($"Tile_{x}_{y}", tileRoot, HabitatFieldMath.CellCenter(x, y), Vector2.one, color, TileOrder);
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
            BuildPortal("Entry", "입구", map.Entry);
            BuildPortal("Exit", "귀환", map.Exit);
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

        private void PrepareArt()
        {
            _sprites = new HabitatArtSprites();
            Vector2 center = new Vector2(0.5f, 0.5f);
            Vector2 foot = new Vector2(0.5f, 0f);
            _floorSprites = new[] { _sprites.MakeAll(art.MossFloor, center), _sprites.MakeAll(art.DirtFloor, center), _sprites.MakeAll(art.StoneFloor, center) };
            _waterSprites = _sprites.MakeAll(art.Water, center);
            _decorSprites = _sprites.MakeAll(art.OuterDecor, foot);
            _crystalSprites = _sprites.MakeAll(art.Crystals, foot);
            _mushroomSprites = _sprites.MakeAll(art.Mushrooms, foot);
            _slimeSprites = _sprites.MakeAll(art.Slime, foot);
            _slimeEvolvedSprites = _sprites.MakeAll(art.SlimeEvolved, foot);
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
        }

        // 바깥은 어둠 한 장을 반복해 깔고, 장식 물과 바닥 가까운 바깥 칸의 종유석 · 바위를 놓는다.
        private void BuildCave(HabitatMap map, Transform tileRoot)
        {
            Sprite outer = _sprites.Make(art.Outer, new Vector2(0.5f, 0.5f));
            SpriteRenderer dark = NewSprite("CaveDark", transform, new Vector3(map.Width / 2f, -map.Height / 2f, 0f), outer, TileOrder - 1);
            dark.drawMode = SpriteDrawMode.Tiled;
            // 화면을 넓게 빼도 끝이 보이지 않게 지도보다 넉넉히 깐다.
            dark.size = new Vector2(map.Width + CaveMargin, map.Height + CaveMargin);

            Transform decorRoot = NewChild("CaveDecor", transform).transform;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map.IsGround(x, y)) continue;
                    if (HabitatFieldMath.IsDecorativeWater(map, x, y))
                    {
                        NewSprite($"Water_{x}_{y}", tileRoot, HabitatFieldMath.CellCenter(x, y), Pick(_waterSprites, x, y), TileOrder);
                        continue;
                    }

                    int near = NearestLandDistance(map, x, y);
                    int roll = Variant(x, y);
                    if (_decorSprites.Length == 0 || near > 3 || (near >= 2 ? roll % 3 != 0 : roll % 5 != 0)) continue;
                    Vector3 cell = HabitatFieldMath.CellCenter(x, y);
                    NewSprite($"Decor_{x}_{y}", decorRoot, cell + new Vector3(0f, -0.5f, 0f), Pick(_decorSprites, y, x), TileOrder + 1);
                }
            }
        }

        private static int NearestLandDistance(HabitatMap map, int x, int y)
        {
            int best = int.MaxValue;
            for (int dy = -3; dy <= 3; dy++)
            {
                for (int dx = -3; dx <= 3; dx++)
                {
                    int cx = x + dx;
                    int cy = y + dy;
                    if (!map.Contains(cx, cy)) continue;
                    if (!map.IsGround(cx, cy) && !HabitatFieldMath.IsDecorativeWater(map, cx, cy)) continue;
                    best = Mathf.Min(best, Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)));
                }
            }

            return best;
        }

        private static int Variant(int x, int y) => (int)(((uint)x * 73856093u ^ (uint)y * 19349663u) % 17u);

        private static Sprite Pick(Sprite[] sprites, int x, int y) => sprites == null || sprites.Length == 0 ? null : sprites[Variant(x, y) % sprites.Length];

        private Sprite HeroFrame(HabitatGuest guest)
        {
            int purpose = guest.Purpose == HabitatGuestPurpose.Mine ? 0 : guest.Purpose == HabitatGuestPurpose.Gather ? 1 : 2;
            Sprite[][] colors = _heroSprites[purpose];
            Sprite[] frames = colors[guest.Id % colors.Length];
            return Frame(frames, guest.Id);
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
            for (int i = 0; i < _facilities.Count; i++)
            {
                FacilityVisual visual = _facilities[i];
                bool active = i < facilities.Count;
                if (visual.Root.activeSelf != active) visual.Root.SetActive(active);
                if (!active) continue;

                HabitatFacility facility = facilities[i];
                visual.Root.transform.localPosition = HabitatFieldMath.FacilityCenter(facility.Cell);
                bool regenerating = HabitatFacilityRules.IsRegenerating(facility);
                Color kindColor = facility.Kind == HabitatFacilityKind.Ore ? HudPalette.HabitatOre : HudPalette.HabitatPlant;
                visual.Body.color = art != null ? HudPalette.Deep : Color.Lerp(kindColor, HudPalette.HabitatPortal, regenerating ? 0.75f : 0.55f);
                bool ore = facility.Kind == HabitatFacilityKind.Ore;
                if (visual.Ore.activeSelf != ore) visual.Ore.SetActive(ore);
                if (visual.Plant.activeSelf == ore) visual.Plant.SetActive(!ore);
                bool highlighted = selected != null && selected.Id == facility.Id;
                bool assigning = controller.Mode == HabitatPlayMode.Assign;
                visual.Frame.color = assigning
                    ? controller.CanAssignTo(facility.Id) ? HudPalette.Gain : HudPalette.Loss
                    : facility.Id == movingId ? HudPalette.Warn : highlighted ? HudPalette.BorderAccent : HudPalette.Deep;
                if (art != null)
                {
                    // 그림 위에서는 고름 · 옮김 · 붙이기 때만 테두리 판을 깔아 바닥을 가리지 않는다.
                    bool framed = assigning || highlighted || facility.Id == movingId;
                    if (visual.Frame.enabled != framed) visual.Frame.enabled = framed;
                    SyncFacilityArt(world, visual, facility, regenerating);
                }

                int max = HabitatFacilityRules.MaxStock(world.Settings, facility);
                float amount = regenerating ? 1f - facility.RegenRemaining / world.Settings.BaseRegenSeconds : (float)facility.Stock / max;
                SetFill(visual.Fill, amount, regenerating ? HudPalette.Magic : HudPalette.Gain);
                int regen = HabitatFacilityRules.IsRegenerating(facility) ? Mathf.CeilToInt(HabitatFacilityRules.RegenSecondsLeft(facility, world.RegenSum(facility))) : 0;
                int assigned = HabitatWorkerRules.CountAssigned(world.State.Workers, facility.Id);
                int working = CountWorking(world, facility.Id);
                int power = HabitatDuelRules.FacilityPower(world.Settings, world.State.Workers, facility.Id);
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

        // 다 캐서 재생 중이면 무리를 어둡게, 붙은 일꾼이 있으면 슬라임 하나로 보인다(진화한 일꾼이 있으면 푸른 슬라임, 모두 쉬면 어둡게).
        private void SyncFacilityArt(HabitatWorld world, FacilityVisual visual, HabitatFacility facility, bool regenerating)
        {
            if (visual.ShownDim != regenerating || visual.ShownKind != facility.Kind || visual.ShownStock < 0)
            {
                visual.ShownDim = regenerating;
                Color tint = regenerating ? HudPalette.TextDim : Color.white;
                for (int i = 0; i < visual.OreArt.Length; i++) visual.OreArt[i].color = facility.Kind == HabitatFacilityKind.Ore ? tint : Color.white;
                for (int i = 0; i < visual.PlantArt.Length; i++) visual.PlantArt[i].color = facility.Kind == HabitatFacilityKind.Plant ? tint : Color.white;
            }

            bool anyAssigned = false;
            bool anyEvolved = false;
            bool anyWorking = false;
            List<HabitatWorker> workers = world.State.Workers;
            for (int i = 0; i < workers.Count; i++)
            {
                HabitatWorker worker = workers[i];
                if (worker.FacilityId != facility.Id) continue;
                anyAssigned = true;
                anyEvolved |= worker.Evolved;
                anyWorking |= HabitatWorkerRules.IsWorking(worker);
            }

            if (visual.Slime.enabled != anyAssigned) visual.Slime.enabled = anyAssigned;
            if (!anyAssigned) return;
            visual.Slime.sprite = Frame(anyEvolved ? _slimeEvolvedSprites : _slimeSprites, facility.Id);
            visual.Slime.color = anyWorking ? Color.white : HudPalette.TextDim;
        }

        private void SyncGuests(HabitatWorld world)
        {
            List<HabitatGuest> guests = world.State.Guests;
            while (_guests.Count < guests.Count) _guests.Add(CreateGuestVisual(_guests.Count));

            for (int i = 0; i < _guests.Count; i++)
            {
                GuestVisual visual = _guests[i];
                bool active = i < guests.Count;
                if (visual.Root.activeSelf != active) visual.Root.SetActive(active);
                if (!active) continue;

                HabitatGuest guest = guests[i];
                Vector3 position = GuestPosition(world.Map, guest);
                if (art != null)
                {
                    // 영웅은 발이 칸 아래쪽에 닿게 세우고, 왼쪽으로 걸으면 뒤집는다.
                    float dx = position.x - visual.Root.transform.localPosition.x;
                    if (Mathf.Abs(dx) > 0.001f) visual.Body.flipX = dx < 0f;
                    visual.Body.sprite = HeroFrame(guest);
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
                    SyncFightLabel(visual, guest);
                    continue;
                }

                // 채굴 · 채집 손님 글자는 기다림과 마우스를 올린 칸에서만 보인다(2026-12-09 사용자 "채집 손님 글자 숨기기" · 목업 "이대로 구현").
                bool hovered = controller.HasHover && HabitatFieldMath.WorldToCell(visual.Root.transform.position) == controller.HoverCell;
                SetLabelShown(visual.Label, guest.Phase == HabitatGuestPhase.Waiting || hovered);


                visual.Label.color = HudPalette.Text;
                int shown = guest.Phase == HabitatGuestPhase.Waiting ? Mathf.CeilToInt(guest.WaitRemaining) : 0;
                if (visual.ShownState == shown && visual.ShownGuestId == guest.Id
                    && visual.ShownPhase == guest.Phase && visual.ShownPurpose == guest.Purpose) continue;

                visual.ShownState = shown;
                visual.ShownGuestId = guest.Id;
                visual.ShownPhase = guest.Phase;
                visual.ShownPurpose = guest.Purpose;
                switch (guest.Phase)
                {
                    case HabitatGuestPhase.Waiting: visual.Label.SetText("기다림 {0}", shown); break;
                    case HabitatGuestPhase.Using: visual.Label.SetText(guest.Purpose == HabitatGuestPurpose.Mine ? "채굴 중" : "채집 중"); break;
                    case HabitatGuestPhase.Staying: visual.Label.SetText("만족"); break;
                    case HabitatGuestPhase.Leaving: visual.Label.SetText("귀환"); break;
                    default: visual.Label.SetText(string.Empty); break;
                }
            }
        }

        private static void SetLabelShown(TextMeshPro label, bool shown)
        {
            if (label.enabled != shown) label.enabled = shown;
        }

        // 전투 모험가는 힘 · 체력을 늘 보이고(K8-16), 대결 중에는 결과와 두 힘을 보인다.
        private static void SyncFightLabel(GuestVisual visual, HabitatGuest guest)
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
            if (guest.Phase == HabitatGuestPhase.Leaving) visual.Label.SetText("귀환 · 힘 {0} · 체력 {1}", (float)guest.Strength, (float)guest.Health);
            else if (!dueling) visual.Label.SetText("힘 {0} · 체력 {1}", (float)guest.Strength, (float)guest.Health);
            else if (guest.LastDuelWorkersWon) visual.Label.SetText("일꾼 승리 {0} 대 {1}\n힘 {1} · 체력 {2}", (float)guest.LastDuelPower, (float)guest.Strength, (float)guest.Health);
            else visual.Label.SetText("모험가 승리 {0} 대 {1}\n힘 {0} · 체력 {2}", (float)guest.Strength, (float)guest.LastDuelPower, (float)guest.Health);
        }

        private void SyncPlacement(HabitatWorld world)
        {
            HabitatPlayMode mode = controller.Mode;
            bool placing = controller.IsPlacing;
            bool showGhost = placing && controller.HasHover;
            if (_ghost.enabled != showGhost) _ghost.enabled = showGhost;
            if (showGhost)
            {
                _ghost.transform.localPosition = HabitatFieldMath.FacilityCenter(controller.HoverOrigin);
                _ghost.color = controller.HoverValid ? HudPalette.HabitatGhostValid : HudPalette.HabitatGhostInvalid;
            }

            int stamp = HabitatLayoutStamp.Compute(world.State.Facilities);
            int movingId = controller.MovingFacilityId;
            if (stamp == _overlayStamp && placing == _overlayPlacing && mode == _overlayMode && controller.PlaceKind == _overlayKind && movingId == _overlayMovingId) return;

            _overlayStamp = stamp;
            _overlayMode = mode;
            _overlayPlacing = placing;
            _overlayKind = controller.PlaceKind;
            _overlayMovingId = movingId;
            PaintBlockedCells(world, placing, movingId);
        }

        // 놓기 · 옮기기 중에는 왼쪽 위로 삼아 놓을 수 없는 칸을 붉게 칠한다. 이유 문장은 띄우지 않는다(K3).
        private void PaintBlockedCells(HabitatWorld world, bool placing, int movingId)
        {
            HabitatMap map = world.Map;
            for (int index = 0; index < _tiles.Length; index++)
            {
                SpriteRenderer tile = _tiles[index];
                if (tile == null) continue;

                Color color = _tileColors[index];
                if (placing && !HabitatGridRules.CanPlace(map, world.State.Facilities, _overlayKind, map.ToCell(index), movingId))
                {
                    Color blocked = HudPalette.HabitatBlocked;
                    color = Color.Lerp(color, new Color(blocked.r, blocked.g, blocked.b, 1f), blocked.a);
                }

                tile.color = color;
            }
        }

        private Vector3 GuestPosition(HabitatMap map, HabitatGuest guest)
        {
            if (guest.Path.Count == 0) return HabitatFieldMath.CellCenter(map.Entry);

            int step = Mathf.Clamp(guest.PathStep, 0, guest.Path.Count - 1);
            Vector3 from = HabitatFieldMath.CellCenter(map.ToCell(guest.Path[step]));
            if (step >= guest.Path.Count - 1) return from;

            Vector3 to = HabitatFieldMath.CellCenter(map.ToCell(guest.Path[step + 1]));
            return Vector3.Lerp(from, to, guest.StepProgress);
        }

        private FacilityVisual CreateFacilityVisual(int index)
        {
            GameObject root = NewChild($"Facility_{index}", transform);
            SpriteRenderer frame = NewSquare("Frame", root.transform, Vector3.zero, new Vector2(FacilityFrameSize, FacilityFrameSize), HudPalette.Deep, FacilityOrder);
            Vector3 bodyPosition = art != null ? new Vector3(0f, ArtPlateY, 0f) : Vector3.zero;
            Vector2 bodySize = art != null ? new Vector2(FacilityBodySize, ArtPlateHeight) : new Vector2(FacilityBodySize, FacilityBodySize);
            SpriteRenderer body = NewSquare("Body", root.transform, bodyPosition, bodySize, HudPalette.HabitatOre, FacilityOrder + 1);
            GameObject ore = art != null ? CreateCluster(root.transform, "Crystals", _crystalSprites) : CreateFacilityArt(root.transform, true);
            GameObject plant = art != null ? CreateCluster(root.transform, "Mushrooms", _mushroomSprites) : CreateFacilityArt(root.transform, false);
            ore.transform.localPosition = new Vector3(0f, ArtLift, 0f);
            plant.transform.localPosition = new Vector3(0f, ArtLift, 0f);
            SpriteRenderer slime = null;
            if (art != null)
            {
                slime = NewSprite("Slime", root.transform, new Vector3(SlimeOffset.x, SlimeOffset.y, 0f), null, FacilityOrder + 3);
                slime.enabled = false;
            }
            NewSquare("StockTrack", root.transform, new Vector3(0f, StockBarY, 0f), new Vector2(1.45f, 0.13f), HudPalette.Deep, FacilityOrder + 3);
            SpriteRenderer fill = NewSquare("StockFill", root.transform, new Vector3(0f, StockBarY, 0f), new Vector2(1.4f, 0.08f), HudPalette.Gain, FacilityOrder + 4);
            TextMeshPro label = NewLabel("Label", root.transform, new Vector3(0f, art != null ? ArtLabelY : FacilityLabelY, 0f), facilityLabelSize, HudPalette.Text);
            // 일꾼 줄은 카드(몸통 1.7) 안 맨 아래에 두어, 시설을 붙여 놓아도 아래 시설을 덮지 않는다.
            SpriteRenderer workers = NewSquare("Workers", root.transform, new Vector3(0f, WorkerLineY, 0f), new Vector2(FacilityBodySize, 0.26f), HudPalette.Deep, FacilityOrder + 2);
            TextMeshPro workerLabel = NewLabel("WorkerLabel", workers.transform.parent, new Vector3(0f, WorkerLineY, 0f), guestLabelSize, HudPalette.AccentSoft);
            workerLabel.rectTransform.sizeDelta = new Vector2(FacilityBodySize - 0.1f, 0.26f);
            workerLabel.enableAutoSizing = true;
            workerLabel.fontSizeMin = 1f;
            workerLabel.fontSizeMax = guestLabelSize;
            workerLabel.transform.SetParent(workers.transform, true);
            workers.gameObject.SetActive(false);
            return new FacilityVisual(root, frame, body, label, workers.gameObject, workerLabel, ore, plant, fill, slime);
        }

        private GameObject CreateCluster(Transform parent, string name, Sprite[] sprites)
        {
            GameObject root = NewChild(name, parent);
            for (int i = 0; i < ClusterOffsets.Length; i++)
            {
                Sprite sprite = sprites.Length == 0 ? null : sprites[i % sprites.Length];
                // 가운데 하나를 뒤에 두어 세 개가 겹쳐 한 무리로 보이게 한다.
                NewSprite(name + i, root.transform, new Vector3(ClusterOffsets[i].x, ClusterOffsets[i].y, 0f), sprite, FacilityOrder + (i == 1 ? 1 : 2));
            }

            return root;
        }

        private GuestVisual CreateGuestVisual(int index)
        {
            GameObject root = NewChild($"Guest_{index}", transform);
            if (art != null)
            {
                SpriteRenderer hero = NewSprite("Body", root.transform, new Vector3(0f, -0.5f, 0f), null, GuestOrder);
                TextMeshPro heroLabel = NewLabel("Label", root.transform, new Vector3(0f, 0.85f, 0f), guestLabelSize, HudPalette.Text);
                return new GuestVisual(root, hero, heroLabel, null, null, null);
            }

            SpriteRenderer body = NewSquare("Body", root.transform, Vector3.zero, new Vector2(GuestWidth, GuestHeight), HudPalette.Info, GuestOrder);
            NewSquare("Head", root.transform, new Vector3(0f, 0.35f, 0f), new Vector2(0.32f, 0.27f), HudPalette.TextBody, GuestOrder + 1);
            GameObject mine = CreateTool(root.transform, HabitatGuestPurpose.Mine);
            GameObject gather = CreateTool(root.transform, HabitatGuestPurpose.Gather);
            GameObject fight = CreateTool(root.transform, HabitatGuestPurpose.Fight);
            TextMeshPro label = NewLabel("Label", root.transform, new Vector3(0f, 0.85f, 0f), guestLabelSize, HudPalette.Text);
            return new GuestVisual(root, body, label, mine, gather, fight);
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
            public SpriteRenderer[] OreArt { get; }
            public SpriteRenderer[] PlantArt { get; }
            public bool ShownDim { get; set; }
            public int ShownAssigned { get; set; } = -1;
            public int ShownWorking { get; set; } = -1;
            public int ShownPower { get; set; } = -1;
            public int ShownStock { get; set; } = -1;
            public int ShownMax { get; set; } = -1;
            public int ShownRegen { get; set; } = -1;
            public HabitatFacilityKind ShownKind { get; set; }
        }

        private sealed class GuestVisual
        {
            public GuestVisual(GameObject root, SpriteRenderer body, TextMeshPro label, GameObject mine, GameObject gather, GameObject fight)
            {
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
            public GameObject MineTool { get; }
            public GameObject GatherTool { get; }
            public GameObject FightTool { get; }
            public int ShownHealth { get; set; } = -1;
            public int ShownStrength { get; set; } = -1;
            public int ShownDuelPower { get; set; } = -1;
            public bool ShownWon { get; set; }
            public int ShownGuestId { get; set; } = -1;
            public HabitatGuestPhase ShownPhase { get; set; }
            public HabitatGuestPurpose ShownPurpose { get; set; }
            public int ShownState { get; set; } = int.MinValue;
        }
    }
}
