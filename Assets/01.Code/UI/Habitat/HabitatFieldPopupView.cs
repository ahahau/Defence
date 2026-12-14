using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 시설 위로 떠올랐다 사라지는 작은 글자(만족 점수 · 대결 결과). 2026-12-09 사용자 "조용하게":
    /// 흔들기 · 소리 없이 글자만 천천히 오르고 흐려진다. 글자는 미리 만든 묶음을 돌려 쓴다.
    /// </summary>
    public sealed class HabitatFieldPopupView : MonoBehaviour
    {
        private const int PoolSize = 16;
        private const int SortingOrder = 30;
        private const float FadeSteps = 3f;
        // 같은 자리에서 이만큼 안에 뜬 글자가 있으면 한 줄 위에서 시작한다(2026-12-11 사용자).
        private const float StackSeconds = 0.5f;
        private const float StackRadius = 0.35f;
        private const float LineHeight = 0.7f;
        // 한 자리에 쌓는 줄 수. 넘치면 가장 오래된 글자를 끄고 그 줄에 띄운다(2026-12-11 사용자 "가").
        private const int MaxLines = 3;

        [SerializeField] private HabitatPlayController controller;
        [SerializeField, Tooltip("비우면 TMP 기본 글꼴.")] private TMP_FontAsset font;
        [SerializeField] private float fontSize = 3f;
        [SerializeField] private float lifeSeconds = 1.4f;
        [SerializeField] private float riseDistance = 1.1f;
        [SerializeField, Tooltip("시설 가운데에서 위로 띄우는 거리.")] private float startHeight = 1.3f;

        private readonly List<Popup> _pool = new List<Popup>(PoolSize);
        private int _seenVersion = -1;
        private int _next;
        private int _started;

        /// <summary>일꾼 레벨 올리기 글자(효과 뷰가 부른다). 다른 시설 글자와 같은 자리에서 세 줄 규칙으로 쌓는다(2026-12-11 사용자 "가").</summary>
        public void ShowLevel(Vector2Int facilityCell, int level)
        {
            if (_pool.Count == 0) return;

            Popup popup = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            Vector3 origin = HabitatFieldMath.FacilityCenter(facilityCell) + new Vector3(0f, startHeight, 0f);
            popup.Text.SetText("레벨 {0}", level);
            popup.Start(FreeOrigin(origin), HudPalette.Text);
            popup.Started = ++_started;
        }

        private void Start()
        {
            for (int i = 0; i < PoolSize; i++) _pool.Add(CreatePopup(i));
        }

        private void LateUpdate()
        {
            if (_pool.Count == 0) return;

            HabitatWorld world = controller.World;
            if (world.EventsVersion != _seenVersion)
            {
                _seenVersion = world.EventsVersion;
                IReadOnlyList<HabitatEvent> events = world.Events;
                for (int i = 0; i < events.Count; i++) Show(events[i]);
            }

            float dt = Time.unscaledDeltaTime;
            for (int i = 0; i < _pool.Count; i++) _pool[i].Advance(dt, lifeSeconds, riseDistance);
        }

        private void Show(HabitatEvent e)
        {
            Popup popup = _pool[_next];
            Vector3 origin = HabitatFieldMath.FacilityCenter(e.FacilityCell) + new Vector3(0f, startHeight, 0f);
            switch (e.Kind)
            {
                case HabitatEventKind.Satisfied:
                    popup.Text.SetText("+{0}점", e.Value);
                    popup.Start(FreeOrigin(origin), HudPalette.Grade);
                    break;
                case HabitatEventKind.DuelWon:
                    popup.Text.SetText("승리 +{0}점", e.Value);
                    popup.Start(FreeOrigin(origin), HudPalette.Gain);
                    break;
                case HabitatEventKind.DuelLost:
                    popup.Text.SetText("패배 · 일꾼 휴식");
                    popup.Start(FreeOrigin(origin), HudPalette.Loss);
                    break;
                case HabitatEventKind.ChallengeWon:
                    popup.Text.SetText("도전 {0}단계 승리", e.Value);
                    popup.Start(FreeOrigin(origin), HudPalette.Gain);
                    break;
                case HabitatEventKind.ChallengeStepWon:
                    popup.Text.SetText("{0}곳째 승리", e.Value);
                    popup.Start(FreeOrigin(origin), HudPalette.Gain);
                    break;
                case HabitatEventKind.ChallengeLost:
                    popup.Text.SetText("도전 패배");
                    popup.Start(FreeOrigin(origin), HudPalette.Loss);
                    break;
                case HabitatEventKind.Evolved:
                    popup.Text.SetText("일꾼 {0} 진화", e.Value);
                    // 같은 대결의 승리 글자와 겹치지 않게 한 줄 위에서 시작한다.
                    popup.Start(FreeOrigin(origin + new Vector3(0f, LineHeight, 0f)), HudPalette.Accent);
                    break;
                default:
                    // 지도에 글자를 띄우지 않는 사건(단골 도착 · 도전 중단)은 글자 칸을 쓰지 않는다.
                    return;
            }

            _next = (_next + 1) % _pool.Count;
            popup.Started = ++_started;
        }

        // 막 뜬 글자가 차지한 자리면 빈 줄이 나올 때까지 한 줄씩 올린다. 세 줄이 다 차면 그중 가장 오래된 글자를 끄고 그 줄을 쓴다.
        private Vector3 FreeOrigin(Vector3 origin)
        {
            Popup oldest = null;
            for (int line = 0; line < MaxLines; line++)
            {
                Popup taken = null;
                for (int i = 0; i < _pool.Count && taken == null; i++)
                {
                    if (_pool[i].Occupies(origin, StackSeconds, StackRadius)) taken = _pool[i];
                }

                if (taken == null) return origin;
                if (oldest == null || taken.Started < oldest.Started) oldest = taken;
                origin.y += LineHeight;
            }

            oldest.Hide();
            return oldest.Origin;
        }

        private Popup CreatePopup(int index)
        {
            GameObject go = new GameObject($"Popup_{index}");
            go.transform.SetParent(transform, false);
            TextMeshPro text = go.AddComponent<TextMeshPro>();
            if (font != null) text.font = font;
            text.fontSize = fontSize;
            // 픽셀 글꼴은 가짜 굵게가 번진다.
            text.fontStyle = FontStyles.Normal;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta = new Vector2(6f, 1.5f);
            text.sortingOrder = SortingOrder;
            text.outlineWidth = 0.2f;
            text.outlineColor = HudPalette.Deep;
            go.SetActive(false);
            return new Popup(text);
        }

        private sealed class Popup
        {
            private Vector3 _origin;
            private Color _color;
            private float _age;

            public Popup(TextMeshPro text) => Text = text;

            public TextMeshPro Text { get; }

            // 띄운 차례. 같은 프레임에 뜬 글자도 먼저 뜬 쪽을 오래된 것으로 본다.
            public int Started { get; set; }

            public Vector3 Origin => _origin;

            public void Hide() => Text.gameObject.SetActive(false);

            public bool Occupies(Vector3 origin, float seconds, float radius) =>
                Text.gameObject.activeSelf && _age < seconds && (_origin - origin).sqrMagnitude < radius * radius;

            public void Start(Vector3 origin, Color color)
            {
                _origin = origin;
                _color = color;
                _age = 0f;
                Text.transform.localPosition = origin;
                Text.color = color;
                Text.gameObject.SetActive(true);
            }

            public void Advance(float dt, float life, float rise)
            {
                if (!Text.gameObject.activeSelf) return;

                _age += dt;
                if (_age >= life)
                {
                    Text.gameObject.SetActive(false);
                    return;
                }

                // 고전 게임처럼 박자마다 그림 픽셀 단위로 뚝뚝 오르고, 흐림도 단계로 줄인다.
                float stepped = HabitatFieldMath.ChunkyTick(_age) / HabitatFieldMath.ChunkyStepsPerSecond;
                float t = Mathf.Clamp01(stepped / life);
                Text.transform.localPosition = HabitatFieldMath.SnapToArtPixel(_origin + new Vector3(0f, rise * (1f - (1f - t) * (1f - t)), 0f));
                Color color = _color;
                color.a = t < 0.5f ? 1f : Mathf.Ceil((1f - (t - 0.5f) * 2f) * FadeSteps) / FadeSteps;
                Text.color = color;
            }
        }
    }
}
