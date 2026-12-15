using Code.Habitat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 필드 확대 · 이동(목업과 같음: 휠 확대, 끌어서 이동, −/맞춤/+ 버튼). 끌기는 몇 픽셀 넘게 움직였을 때만 시작해
    /// 그냥 누른 클릭은 시설 고르기 · 놓기로 남긴다.
    /// </summary>
    public sealed class HabitatCameraController : MonoBehaviour
    {
        [SerializeField] private Camera fieldCamera;
        [SerializeField] private HabitatDirector director;
        [SerializeField] private float minSize = 3f;
        [SerializeField, Tooltip("노드 열한 개가 한 화면에 들어가는 크기까지 뺀다(R2, 2026-12-11 노드 4개 추가로 26 → 30).")] private float maxSize = 30f;
        [SerializeField] private float zoomStep = 1.2f;
        [SerializeField, Tooltip("이만큼 넘게 움직여야 끌기로 본다(픽셀).")] private float dragThresholdPixels = 6f;
        [SerializeField, Tooltip("맞춤 때 땅 둘레 여백(칸).")] private float fitMargin = 1.5f;
        [SerializeField, Range(0f, 0.4f), Tooltip("맞춤 때 비워 두는 화면 왼쪽 몫(간판 · 값 판 자리).")] private float fitLeftReserve = 0.27f;
        [SerializeField, Range(0f, 0.2f), Tooltip("맞춤 때 비워 두는 화면 오른쪽 몫(둥근 버튼 자리).")] private float fitRightReserve = 0.09f;

        private Rect _land;
        private bool _hasLand;
        private bool _pressed;
        private bool _dragging;
        private Vector2 _pressScreen;
        private Vector3 _pressCameraPosition;
        private bool _intro;
        private int _introNode = -1;
        private float _revealAge = -1f;
        private Vector3 _revealFrom;
        private Vector3 _revealTo;
        private float _revealFromSize;
        private float _revealToSize;

        /// <summary>첫 방 기본 안내를 마친 뒤 주변을 소개했는가.</summary>
        public bool ExpansionIntroduced { get; private set; }

        /// <summary>새 판에서 가까이 보여 주는 첫 방.</summary>
        public int IntroNode => _introNode;

        /// <summary>기본 조작 뒤 확대 도구를 소개한다. 수동 휠 조작은 항상 가능하다.</summary>
        public bool ShowZoomControls => director == null || !HabitatTutorialRules.IsVisible(director.World.State) || director.World.State.TutorialStep >= 4;

        /// <summary>지금 누름이 끌기였는가. 다음에 누를 때까지 남아, 놓는 순간의 클릭을 막는 데 쓴다.</summary>
        public bool DraggedThisPress => _dragging;

        /// <summary>설정 창이 열려 있는 동안 필드 조작을 막는다.</summary>
        public bool InputBlocked { get; set; }

        public void FitToLand()
        {
            if (fieldCamera == null) return;
            EnsureLand();
            _revealAge = -1f;
            FitBounds(_land);
        }

        private void FitBounds(Rect bounds)
        {

            // 왼쪽 위 간판 · 값 판과 오른쪽 둥근 버튼이 덮지 않게 그 사이 화면에 땅을 맞추고 가운데에 둔다(목업 6).
            Vector2 center = bounds.center;
            float aspect = Mathf.Max(0.1f, fieldCamera.aspect);
            float usable = Mathf.Max(0.2f, 1f - fitLeftReserve - fitRightReserve);
            float halfHeight = bounds.height / 2f + fitMargin;
            float halfWidth = (bounds.width / 2f + fitMargin) / (aspect * usable);
            float size = Mathf.Clamp(Mathf.Max(halfHeight, halfWidth), minSize, maxSize);
            fieldCamera.orthographicSize = size;
            float centerFraction = fitLeftReserve + usable / 2f;
            float shift = (centerFraction - 0.5f) * 2f * size * aspect;
            fieldCamera.transform.position = new Vector3(center.x - shift, center.y, fieldCamera.transform.position.z);
        }

        public void ZoomIn() => SetSize(fieldCamera.orthographicSize / zoomStep);

        public void ZoomOut() => SetSize(fieldCamera.orthographicSize * zoomStep);

        private void Start()
        {
            HabitatWorld world = director.World;
            _intro = HabitatTutorialRules.IsVisible(world.State) && world.State.TutorialStep < 4;
            if (_intro)
            {
                for (int node = 0; node < world.Map.NodeCount; node++)
                {
                    if (!world.Map.IsNodeOpen(node) || world.Map.NodeTile(node) != HabitatTile.Grass) continue;
                    _introNode = node;
                    FitBounds(HabitatFieldMath.NodeBounds(world.Map, node));
                    return;
                }
            }
            FitToLand();
        }

        private void Update()
        {
            UpdateIntroduction();
            Mouse mouse = Mouse.current;
            if (mouse == null || fieldCamera == null) return;

            if (InputBlocked)
            {
                _pressed = false;
                return;
            }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Vector2 screen = mouse.position.ReadValue();

            float scroll = mouse.scroll.ReadValue().y;
            if (!overUi && Mathf.Abs(scroll) > 0.01f)
            {
                _revealAge = -1f;
                ZoomAt(screen, scroll > 0f ? 1f / zoomStep : zoomStep);
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                _dragging = false;
                _pressed = !overUi;
                _pressScreen = screen;
                _pressCameraPosition = fieldCamera.transform.position;
            }

            if (_pressed && mouse.leftButton.isPressed)
            {
                Vector2 delta = screen - _pressScreen;
                if (!_dragging && delta.magnitude > dragThresholdPixels) _dragging = true;
                if (_dragging)
                {
                    _revealAge = -1f;
                    float unitsPerPixel = fieldCamera.orthographicSize * 2f / Mathf.Max(1, Screen.height);
                    Vector3 offset = new Vector3(delta.x * unitsPerPixel, delta.y * unitsPerPixel, 0f);
                    fieldCamera.transform.position = ClampToLand(_pressCameraPosition - offset);
                }
            }

            if (mouse.leftButton.wasReleasedThisFrame) _pressed = false;
        }

        private void ZoomAt(Vector2 screen, float factor)
        {
            Vector3 before = fieldCamera.ScreenToWorldPoint(screen);
            SetSize(fieldCamera.orthographicSize * factor);
            Vector3 after = fieldCamera.ScreenToWorldPoint(screen);
            fieldCamera.transform.position = ClampToLand(fieldCamera.transform.position + (before - after));
        }

        private void SetSize(float size)
        {
            if (fieldCamera == null) return;
            _revealAge = -1f;
            fieldCamera.orthographicSize = Mathf.Clamp(size, minSize, maxSize);
            fieldCamera.transform.position = ClampToLand(fieldCamera.transform.position);
        }

        private void UpdateIntroduction()
        {
            if (InputBlocked || !_intro || fieldCamera == null) return;
            HabitatWorld world = director.World;
            if (!ExpansionIntroduced && (world.State.TutorialStep >= 4 || !HabitatTutorialRules.IsVisible(world.State)))
            {
                ExpansionIntroduced = true;
                Rect bounds = HabitatFieldMath.NodeBounds(world.Map, _introNode);
                int nearby = -1;
                float distance = float.MaxValue;
                for (int node = 0; node < world.Map.NodeCount; node++)
                {
                    Rect next = HabitatFieldMath.NodeBounds(world.Map, node);
                    if (world.Map.IsNodeOpen(node))
                    {
                        bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, next.xMin), Mathf.Min(bounds.yMin, next.yMin), Mathf.Max(bounds.xMax, next.xMax), Mathf.Max(bounds.yMax, next.yMax));
                    }
                    else if (world.Map.CanOpenNode(node))
                    {
                        float candidate = (next.center - HabitatFieldMath.NodeBounds(world.Map, _introNode).center).sqrMagnitude;
                        if (candidate < distance) { distance = candidate; nearby = node; }
                    }
                }
                if (nearby >= 0)
                {
                    Rect next = HabitatFieldMath.NodeBounds(world.Map, nearby);
                    bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, next.xMin), Mathf.Min(bounds.yMin, next.yMin), Mathf.Max(bounds.xMax, next.xMax), Mathf.Max(bounds.yMax, next.yMax));
                }
                _revealFrom = fieldCamera.transform.position;
                _revealFromSize = fieldCamera.orthographicSize;
                FitBounds(bounds);
                _revealTo = fieldCamera.transform.position;
                _revealToSize = fieldCamera.orthographicSize;
                _revealAge = 0f;
            }
            if (_revealAge < 0f) return;
            _revealAge += Time.unscaledDeltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_revealAge / 0.8f));
            fieldCamera.transform.position = Vector3.Lerp(_revealFrom, _revealTo, t);
            fieldCamera.orthographicSize = Mathf.Lerp(_revealFromSize, _revealToSize, t);
            if (t >= 1f) _revealAge = -1f;
        }

        // 땅이 화면 밖으로 다 빠져나가지 않게 카메라 가운데를 땅 둘레 안에 둔다.
        private Vector3 ClampToLand(Vector3 position)
        {
            EnsureLand();
            float x = Mathf.Clamp(position.x, _land.xMin, _land.xMax);
            float y = Mathf.Clamp(position.y, _land.yMin, _land.yMax);
            return new Vector3(x, y, position.z);
        }

        private void EnsureLand()
        {
            if (_hasLand || director == null) return;

            // 맞춤/끌기 경계만 넓힌다. 지도 통행과 시설 배치 경계는 그대로다.
            _land = HabitatFieldMath.VisualBounds(director.World.Map);
            _hasLand = true;
        }
    }
}
