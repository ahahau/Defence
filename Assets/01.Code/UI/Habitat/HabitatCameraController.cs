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
        [SerializeField] private float maxSize = 14f;
        [SerializeField] private float zoomStep = 1.2f;
        [SerializeField, Tooltip("이만큼 넘게 움직여야 끌기로 본다(픽셀).")] private float dragThresholdPixels = 6f;
        [SerializeField, Tooltip("맞춤 때 땅 둘레 여백(칸).")] private float fitMargin = 1.5f;

        private Rect _land;
        private bool _hasLand;
        private bool _pressed;
        private bool _dragging;
        private Vector2 _pressScreen;
        private Vector3 _pressCameraPosition;

        /// <summary>지금 누름이 끌기였는가. 다음에 누를 때까지 남아, 놓는 순간의 클릭을 막는 데 쓴다.</summary>
        public bool DraggedThisPress => _dragging;

        /// <summary>설정 창이 열려 있는 동안 필드 조작을 막는다.</summary>
        public bool InputBlocked { get; set; }

        public void FitToLand()
        {
            if (fieldCamera == null) return;
            EnsureLand();

            Vector2 center = _land.center;
            fieldCamera.transform.position = new Vector3(center.x, center.y, fieldCamera.transform.position.z);
            float halfHeight = _land.height / 2f + fitMargin;
            float halfWidth = (_land.width / 2f + fitMargin) / Mathf.Max(0.1f, fieldCamera.aspect);
            fieldCamera.orthographicSize = Mathf.Clamp(Mathf.Max(halfHeight, halfWidth), minSize, maxSize);
        }

        public void ZoomIn() => SetSize(fieldCamera.orthographicSize / zoomStep);

        public void ZoomOut() => SetSize(fieldCamera.orthographicSize * zoomStep);

        private void Start()
        {
            FitToLand();
        }

        private void Update()
        {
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
            if (!overUi && Mathf.Abs(scroll) > 0.01f) ZoomAt(screen, scroll > 0f ? 1f / zoomStep : zoomStep);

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
            fieldCamera.orthographicSize = Mathf.Clamp(size, minSize, maxSize);
            fieldCamera.transform.position = ClampToLand(fieldCamera.transform.position);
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

            HabitatMap map = director.World.Map;
            int minX = map.Width;
            int minY = map.Height;
            int maxX = -1;
            int maxY = -1;
            for (int y = 0; y < map.Height; y++)
            {
                for (int x = 0; x < map.Width; x++)
                {
                    if (!map.IsGround(x, y)) continue;
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < 0) return;

            // 지도 y는 아래로 늘어나므로 월드에서는 −y 쪽이 아래다.
            _land = Rect.MinMaxRect(minX, -(maxY + 1), maxX + 1, -minY);
            _hasLand = true;
        }
    }
}
