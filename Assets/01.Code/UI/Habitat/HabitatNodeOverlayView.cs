using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 필드 위에 노드를 따라다니는 화면 글자(R6 · R9, 목업 habitat-mockup6-node-select): 잠긴 노드 가운데 "열기 · 값" 버튼(앞 노드가 안 열린 노드는 글자 없이 어둡게만 둔다,
    /// 2026-12-15 사용자 "띠 없이 어둡게만", 케주얼 전환 19장), 고른 노드 옆 설치 쪽지(이름 · 시설 · 일꾼 · 놓을 수 있는 칸, 설치 버튼). 위치만 카메라를 따라 매 프레임 옮긴다.
    /// </summary>
    public sealed class HabitatNodeOverlayView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField, Tooltip("슬롯 · 쪽지가 놓이는 화면 영역(캔버스 전체).")] private RectTransform area;
        [SerializeField, Tooltip("잠긴 노드 열기 버튼. 노드 번호 순서로 쓴다.")] private UiFrameButton[] openButtons;
        [SerializeField, Tooltip("앞 노드를 먼저 열어야 하는 노드 글자. openButtons와 같은 순서. 2026-12-15부터 늘 숨긴다(케주얼 전환 19장 \"띠 없이 어둡게만\").")] private RectTransform[] lockedNotes;
        [SerializeField] private RectTransform popup;
        [SerializeField] private TMP_Text popupTitle;
        [SerializeField] private TMP_Text popupBody;
        [SerializeField] private UiFrameButton installButton;
        [SerializeField, Tooltip("쪽지를 노드 오른쪽 끝에서 띄우는 거리(화면 픽셀).")] private float popupGap = 12f;

        private Rect[] _bounds;
        private int[] _shownState;
        private int _shownCost = int.MinValue;
        private int _shownPopupKey = int.MinValue;
        private HabitatMap _map;

        public bool IsOpen => controller != null && controller.PopupNode >= 0;

        /// <summary>현재 열린 노드 쪽지의 설치 버튼.</summary>
        public RectTransform TutorialTarget => IsOpen && installButton.Button.interactable ? (RectTransform)installButton.transform : null;

        public void Close() => controller.ClearNode();

        private void OnEnable()
        {
            for (int i = 0; i < openButtons.Length; i++)
            {
                int node = i;
                openButtons[i].Button.onClick.AddListener(() => controller.OpenNode(node));
            }

            installButton.Button.onClick.AddListener(controller.OpenInstall);
        }

        private void OnDisable()
        {
            if (openButtons != null)
            {
                for (int i = 0; i < openButtons.Length; i++)
                {
                    if (openButtons[i] != null) openButtons[i].Button.onClick.RemoveAllListeners();
                }
            }

            if (installButton != null && controller != null) installButton.Button.onClick.RemoveListener(controller.OpenInstall);
        }

        private void LateUpdate()
        {
            HabitatWorld world = controller.World;
            Camera camera = controller.FieldCamera;
            if (camera == null) return;
            EnsureBounds(world.Map);

            int cost = controller.NodeOpenCost;
            bool hidden = controller.SettingsOpen;
            for (int i = 0; i < openButtons.Length; i++)
            {
                // 0 숨김 · 1 열기 버튼. 앞 노드가 안 열린 노드는 글자를 띄우지 않는다(지도에서 어둡게만 보인다).
                int state = hidden || i >= world.Map.NodeCount || world.Map.IsNodeOpen(i) || !world.Map.CanOpenNode(i) ? 0 : 1;
                if (state != _shownState[i])
                {
                    _shownState[i] = state;
                    openButtons[i].SetVisible(state == 1);
                    lockedNotes[i].gameObject.SetActive(false);
                }

                if (state == 0) continue;
                ((RectTransform)openButtons[i].transform).anchoredPosition = ToArea(camera, _bounds[i].center);
            }

            if (cost != _shownCost)
            {
                _shownCost = cost;
                for (int i = 0; i < openButtons.Length; i++) openButtons[i].SetLabel($"열기 · {HabitatNumberText.Group(cost)}");
            }

            for (int i = 0; i < openButtons.Length; i++)
            {
                if (_shownState[i] == 1) openButtons[i].SetInteractable(controller.CanAfford(cost));
            }

            RefreshPopup(world, camera);
        }

        private void RefreshPopup(HabitatWorld world, Camera camera)
        {
            int node = controller.PopupNode;
            bool open = node >= 0;
            if (popup.gameObject.activeSelf != open) popup.gameObject.SetActive(open);
            if (!open)
            {
                _shownPopupKey = int.MinValue;
                return;
            }

            Rect bounds = _bounds[node];
            Vector2 right = ToArea(camera, new Vector2(bounds.xMax, bounds.center.y));
            Vector2 size = popup.rect.size;
            Vector2 half = area.rect.size / 2f;
            // 노드 오른쪽에 붙이고, 화면 밖으로 나가면 안쪽으로 당긴다.
            float x = Mathf.Clamp(right.x + popupGap + size.x / 2f, -half.x + size.x / 2f, half.x - size.x / 2f);
            float y = Mathf.Clamp(right.y, -half.y + size.y / 2f, half.y - size.y / 2f);
            popup.anchoredPosition = new Vector2(x, y);

            int key = node * 100000 + HabitatLayoutStamp.Compute(world.State.Facilities, world.State.Decorations) % 100000 + world.State.Workers.Count * 7;
            if (key == _shownPopupKey) return;
            _shownPopupKey = key;
            popupTitle.SetText(HabitatNodeNames.Name(world.Map, node));
            CountNode(world, node, out int facilities, out int workers, out int placeable);
            string facilityName = world.Map.NodeTile(node) == HabitatTile.Stone ? "수정 광맥" : "버섯밭";
            popupBody.SetText(facilityName + " {0} · 일꾼 {1}\n놓을 수 있는 칸 {2}", facilities, workers, placeable);
        }

        // 놓을 수 있는 칸은 그 구역 시설을 왼쪽 위로 놓을 수 있는 칸 수다(칸 그리드의 밝은 칸).
        private static void CountNode(HabitatWorld world, int node, out int facilities, out int workers, out int placeable)
        {
            facilities = 0;
            workers = 0;
            placeable = 0;
            HabitatMap map = world.Map;
            foreach (HabitatFacility facility in world.State.Facilities)
            {
                if (map.NodeOf(facility.Cell) != node) continue;
                facilities++;
                workers += HabitatWorkerRules.CountAssigned(world.State.Workers, facility.Id);
            }

            HabitatTile zone = map.NodeTile(node);
            if (zone != HabitatTile.Grass && zone != HabitatTile.Stone) return;
            HabitatFacilityKind kind = zone == HabitatTile.Stone ? HabitatFacilityKind.Ore : HabitatFacilityKind.Plant;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (map.NodeOf(x, y) != node || !map.IsGround(x, y)) continue;
                    if (HabitatGridRules.CanPlace(map, world.State.Facilities, world.State.Decorations, kind, new Vector2Int(x, y))) placeable++;
                }
            }
        }

        private Vector2 ToArea(Camera camera, Vector2 world)
        {
            Vector3 screen = camera.WorldToScreenPoint(new Vector3(world.x, world.y, 0f));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screen, null, out Vector2 local);
            return local;
        }

        private void EnsureBounds(HabitatMap map)
        {
            if (_map == map && _bounds != null) return;
            _map = map;
            _bounds = new Rect[map.NodeCount];
            for (int i = 0; i < _bounds.Length; i++) _bounds[i] = HabitatFieldMath.NodeBounds(map, i);
            _shownState = new int[openButtons.Length];
            for (int i = 0; i < _shownState.Length; i++) _shownState[i] = -1;
        }
    }
}
