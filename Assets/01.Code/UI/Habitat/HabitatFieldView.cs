using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 필드를 그린다: 바닥 칸, 입구 · 귀환 칸, 시설(남은 회분 · 재생), 손님(목적 색 · 기다림 초), 놓기 미리보기와 못 놓는 칸(K3, 색으로만).
    /// 새 에셋 전이라 색 칸과 글자로만 그린다. 상태는 읽기만 하고 계산하지 않는다.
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

        [SerializeField] private HabitatPlayController controller;
        [SerializeField, Tooltip("2D 조명 없이 색 그대로 그리는 재질(Sprite-Unlit-Default).")] private Material spriteMaterial;
        [SerializeField, Tooltip("비우면 TMP 기본 글꼴.")] private TMP_FontAsset font;
        [SerializeField] private float facilityLabelSize = 3f;
        [SerializeField] private float guestLabelSize = 2.4f;

        private readonly List<FacilityVisual> _facilities = new List<FacilityVisual>();
        private readonly List<GuestVisual> _guests = new List<GuestVisual>();
        private Sprite _square;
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
                    // 같은 바닥이 이어져도 칸이 읽히게 체크 무늬로 조금씩 어둡게 한다.
                    Color color = TileColor(tile) * ((x + y) % 2 == 0 ? 1f : 0.93f);
                    color.a = 1f;
                    _tileColors[index] = color;
                    _tiles[index] = NewSquare($"Tile_{x}_{y}", tileRoot, HabitatFieldMath.CellCenter(x, y), Vector2.one, color, TileOrder);
                }
            }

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
                visual.Body.color = facility.Kind == HabitatFacilityKind.Ore ? HudPalette.HabitatOre : HudPalette.HabitatPlant;
                bool highlighted = selected != null && selected.Id == facility.Id;
                visual.Frame.color = facility.Id == movingId ? HudPalette.Warn : highlighted ? HudPalette.BorderAccent : HudPalette.Deep;

                int max = HabitatFacilityRules.MaxStock(world.Settings, facility);
                int regen = HabitatFacilityRules.IsRegenerating(facility) ? Mathf.CeilToInt(HabitatFacilityRules.RegenSecondsLeft(facility, world.RegenSum(facility))) : 0;
                int assigned = HabitatWorkerRules.CountAssigned(world.State.Workers, facility.Id);
                int working = CountWorking(world, facility.Id);
                if (visual.Workers.activeSelf != assigned > 0) visual.Workers.SetActive(assigned > 0);
                if (assigned != visual.ShownAssigned || working != visual.ShownWorking)
                {
                    visual.ShownAssigned = assigned;
                    visual.ShownWorking = working;
                    // 일꾼 그림은 새 에셋 뒤라 글자 표식으로 둔다. 쉬는 일꾼 수는 따로 적는다.
                    if (assigned == working) visual.WorkerLabel.SetText("일꾼 {0}", assigned);
                    else visual.WorkerLabel.SetText("일꾼 {0} · 쉼 {1}", assigned, (float)(assigned - working));
                }

                if (visual.ShownStock == facility.Stock && visual.ShownMax == max && visual.ShownRegen == regen && visual.ShownKind == facility.Kind) continue;

                visual.ShownStock = facility.Stock;
                visual.ShownMax = max;
                visual.ShownRegen = regen;
                visual.ShownKind = facility.Kind;
                string kindName = facility.Kind == HabitatFacilityKind.Ore ? "광맥" : "식물";
                if (regen > 0) visual.Label.SetText(kindName + "\n재생 {0}", regen);
                else visual.Label.SetText(kindName + "\n{0}/{1}", (float)facility.Stock, (float)max);
            }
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
                visual.Root.transform.localPosition = GuestPosition(world.Map, guest);
                visual.Body.color = guest.Purpose == HabitatGuestPurpose.Mine ? HudPalette.Info
                    : guest.Purpose == HabitatGuestPurpose.Gather ? HudPalette.Gain : HudPalette.Loss;
                if (guest.Purpose == HabitatGuestPurpose.Fight)
                {
                    SyncFightLabel(visual, guest);
                    continue;
                }


                // 기다리는 손님은 남은 초, 만족해 머무는 손님은 "만족"만 띄운다.
                int shown = guest.Phase == HabitatGuestPhase.Waiting ? Mathf.CeilToInt(guest.WaitRemaining)
                    : guest.Phase == HabitatGuestPhase.Staying ? -1 : -2;
                if (visual.ShownState == shown) continue;

                visual.ShownState = shown;
                if (shown >= 0) visual.Label.SetText("기다림 {0}", shown);
                else if (shown == -1) visual.Label.SetText("만족");
                else visual.Label.SetText(string.Empty);
            }
        }

        // 전투 모험가는 힘 · 체력을 늘 보이고(K8-16), 대결 중에는 결과와 두 힘을 보인다.
        private static void SyncFightLabel(GuestVisual visual, HabitatGuest guest)
        {
            bool dueling = guest.Phase == HabitatGuestPhase.Dueling;
            int shown = (guest.Id * 2 + (dueling ? 1 : 0)) * 10000 + guest.Health * 100 + (guest.LastDuelWorkersWon ? 1 : 0);
            if (visual.ShownState == shown) return;

            visual.ShownState = shown;
            if (!dueling) visual.Label.SetText("힘 {0} · 체력 {1}", (float)guest.Strength, (float)guest.Health);
            else if (guest.LastDuelWorkersWon) visual.Label.SetText("일꾼 승리 {0} 대 {1}", (float)guest.LastDuelPower, (float)guest.Strength);
            else visual.Label.SetText("모험가 승리 {0} 대 {1}", (float)guest.Strength, (float)guest.LastDuelPower);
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
            SpriteRenderer body = NewSquare("Body", root.transform, Vector3.zero, new Vector2(FacilityBodySize, FacilityBodySize), HudPalette.HabitatOre, FacilityOrder + 1);
            TextMeshPro label = NewLabel("Label", root.transform, Vector3.zero, facilityLabelSize, HudPalette.Deep);
            SpriteRenderer workers = NewSquare("Workers", root.transform, new Vector3(0f, -1.25f, 0f), new Vector2(1.9f, 0.5f), HudPalette.Deep, FacilityOrder + 2);
            TextMeshPro workerLabel = NewLabel("WorkerLabel", workers.transform.parent, new Vector3(0f, -1.25f, 0f), guestLabelSize, HudPalette.AccentSoft);
            workerLabel.transform.SetParent(workers.transform, true);
            workers.gameObject.SetActive(false);
            return new FacilityVisual(root, frame, body, label, workers.gameObject, workerLabel);
        }

        private GuestVisual CreateGuestVisual(int index)
        {
            GameObject root = NewChild($"Guest_{index}", transform);
            SpriteRenderer body = NewSquare("Body", root.transform, Vector3.zero, new Vector2(GuestWidth, GuestHeight), HudPalette.Info, GuestOrder);
            TextMeshPro label = NewLabel("Label", root.transform, new Vector3(0f, 0.6f, 0f), guestLabelSize, HudPalette.Text);
            return new GuestVisual(root, body, label);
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
            public FacilityVisual(GameObject root, SpriteRenderer frame, SpriteRenderer body, TextMeshPro label, GameObject workers, TextMeshPro workerLabel)
            {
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
            public GameObject Workers { get; }
            public TextMeshPro WorkerLabel { get; }
            public int ShownAssigned { get; set; } = -1;
            public int ShownWorking { get; set; } = -1;
            public int ShownStock { get; set; } = -1;
            public int ShownMax { get; set; } = -1;
            public int ShownRegen { get; set; } = -1;
            public HabitatFacilityKind ShownKind { get; set; }
        }

        private sealed class GuestVisual
        {
            public GuestVisual(GameObject root, SpriteRenderer body, TextMeshPro label)
            {
                Root = root;
                Body = body;
                Label = label;
            }

            public GameObject Root { get; }
            public SpriteRenderer Body { get; }
            public TextMeshPro Label { get; }
            public int ShownState { get; set; } = int.MinValue;
        }
    }
}
