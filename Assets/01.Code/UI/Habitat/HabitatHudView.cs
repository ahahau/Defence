using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 왼쪽 위 간판과 값 판(R9, 목업 habitat-mockup6): 간판에 등급 이름표 · 등급, 판에 마력 · 손님 수 / 동시 상한(K10) · 다음 등급까지 남은 점수와 막대(T2).
    /// 오른쪽 위 둥근 버튼: 배속(누를 때마다 1 → 2 → 3배) · 설정. 값이 바뀔 때만 글자를 다시 쓴다.
    /// </summary>
    public sealed class HabitatHudView : MonoBehaviour
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private TMP_Text mana;
        [SerializeField] private TMP_Text grade;
        [SerializeField] private TMP_Text gradeNext;
        [SerializeField] private TMP_Text guests;
        [SerializeField, Tooltip("다음 등급까지 막대(채움 이미지).")] private UnityEngine.UI.Image gradeBar;
        [SerializeField, Tooltip("등급 간판. 등급이 오르면 위 가운데(사슬)를 축으로 흔들린다.")] private RectTransform sign;
        [SerializeField, Tooltip("다음 등급 막대 위 번쩍임 칸.")] private UnityEngine.UI.Image gradeBarFlash;
        [SerializeField, Tooltip("등급이 오를 때 간판 둘레에 뜨는 반짝이.")] private UnityEngine.UI.Image[] sparkles;
        [SerializeField] private UiFrameButton speedButton;
        [SerializeField] private UiFrameButton settingsButton;

        private const float PunchSeconds = 0.25f;
        private const float PunchScale = 0.15f;

        private int _shownMana = int.MinValue;
        private int _shownGrade = int.MinValue;
        private int _shownNext = int.MinValue;
        private int _shownGuests = int.MinValue;
        private int _shownCap = int.MinValue;
        private int _shownWaiting = int.MinValue;
        private int _shownSpeed = int.MinValue;
        private float _punchLeft;

        // 등급 오름(2026-12-10 사용자 C안, 목업 habitat-grade-up-hud-20261210): 간판 흔들림 · 막대 번쩍임 · 반짝이.
        // 글자는 나무 간판 위 금빛 대비가 낮아 크림색 그대로 둔다(사용자 "글자는 크림색 유지").
        private const float GradeUpSeconds = 0.8f;
        private const float CreamUntil = 0.15f;
        private const float GoldUntil = 0.4f;
        private const float SwingDegrees = 4f;
        private const float SwingDamping = 3.2f;
        private const float SwingCyclesPerSecond = 1.6f;
        private const float StepsPerSecond = 20f;
        private const float SmallSparkleScale = 0.6f;

        private float _gradeUpAge = -1f;
        private float _gradeFill;
        private Vector2 _signPosition;
        private Vector2 _swingAxis;

        private void Awake()
        {
            if (sign == null) return;

            // 흔들림 축: 간판 피벗에서 위 가운데까지(로컬 단위).
            _signPosition = sign.anchoredPosition;
            Rect rect = sign.rect;
            _swingAxis = new Vector2(rect.center.x, rect.yMax);
            ShowGradeUp(false);
        }

        private void OnEnable()
        {
            speedButton.Button.onClick.AddListener(controller.CycleSpeed);
            settingsButton.Button.onClick.AddListener(controller.OpenSettings);
        }

        private void OnDisable()
        {
            if (controller == null) return;
            if (speedButton != null) speedButton.Button.onClick.RemoveListener(controller.CycleSpeed);
            if (settingsButton != null) settingsButton.Button.onClick.RemoveListener(controller.OpenSettings);
        }

        private void Update()
        {
            UpdatePunch();
            UpdateGradeUp();
            HabitatWorld world = controller.World;
            HabitatWorldState state = world.State;

            int manaValue = (int)System.Math.Floor(state.Mana);
            if (manaValue != _shownMana)
            {
                _shownMana = manaValue;
                mana.SetText(HabitatNumberText.Group(manaValue));
            }

            int gradeValue = world.Grade;
            int next = HabitatGradeRules.PointsToReach(world.Settings, gradeValue + 1) - state.GradePoints;
            if (gradeValue != _shownGrade)
            {
                // 불러온 직후(처음 표시)에는 띄우지 않는다.
                if (_shownGrade != int.MinValue && gradeValue > _shownGrade) StartGradeUp();
                _shownGrade = gradeValue;
                grade.SetText(HabitatGradeRules.Label(gradeValue) + " · 등급 {0}", gradeValue);
            }

            if (next != _shownNext)
            {
                // 점수를 얻으면(남은 점수가 줄면) 글자를 살짝 튀긴다(2026-12-09 사용자 "조용하게").
                if (_shownNext != int.MinValue && next < _shownNext) _punchLeft = PunchSeconds;
                _shownNext = next;
                gradeNext.SetText("다음 등급까지 " + HabitatNumberText.Group(next) + "점");
                int from = HabitatGradeRules.PointsToReach(world.Settings, gradeValue);
                int to = HabitatGradeRules.PointsToReach(world.Settings, gradeValue + 1);
                _gradeFill = to > from ? Mathf.Clamp01((float)(state.GradePoints - from) / (to - from)) : 1f;
                if (gradeBar != null && _gradeUpAge < 0f) gradeBar.fillAmount = _gradeFill;
            }

            int count = state.Guests.Count;
            int cap = world.GuestCap;
            int waiting = CountWaiting(state);
            if (count != _shownGuests || cap != _shownCap || waiting != _shownWaiting)
            {
                _shownGuests = count;
                _shownCap = cap;
                _shownWaiting = waiting;
                // 시설을 기다리는 손님이 있을 때만 붙인다(2026-12-15 사용자 W2 "HUD 손님 칸에", 케주얼 전환 20장).
                if (waiting > 0) guests.SetText("{0} / {1} · 기다림 {2}", count, cap, waiting);
                else guests.SetText("{0} / {1}", (float)count, (float)cap);
            }

            int speed = controller.Director.Speed;
            if (speed == _shownSpeed) return;

            _shownSpeed = speed;
            speedButton.SetLabel($"{speed}배");
        }

        private void StartGradeUp()
        {
            _gradeUpAge = 0f;
            ShowGradeUp(true);
        }

        private void UpdateGradeUp()
        {
            if (_gradeUpAge < 0f) return;

            _gradeUpAge += Time.unscaledDeltaTime;
            if (_gradeUpAge >= GradeUpSeconds)
            {
                _gradeUpAge = -1f;
                ShowGradeUp(false);
                return;
            }

            // 필드처럼 초당 20번 끊어 움직인다.
            float t = Mathf.Floor(_gradeUpAge * StepsPerSecond) / StepsPerSecond;
            float angle = SwingDegrees * Mathf.Exp(-SwingDamping * t) * Mathf.Cos(2f * Mathf.PI * SwingCyclesPerSecond * t);
            SetSwing(angle);

            bool cream = t < CreamUntil;
            bool flashing = t < GoldUntil;
            if (gradeBar != null) gradeBar.fillAmount = flashing ? 1f : _gradeFill;
            if (gradeBarFlash != null)
            {
                gradeBarFlash.enabled = flashing;
                gradeBarFlash.color = cream ? HudPalette.HabitatCream : HudPalette.HabitatGold;
            }

            if (sparkles == null) return;
            foreach (UnityEngine.UI.Image sparkle in sparkles)
            {
                if (sparkle == null) continue;
                sparkle.enabled = flashing;
                sparkle.color = cream ? HudPalette.HabitatCream : HudPalette.HabitatGold;
                sparkle.rectTransform.localScale = Vector3.one * (cream ? 1f : SmallSparkleScale);
            }
        }

        private void ShowGradeUp(bool shown)
        {
            if (!shown)
            {
                SetSwing(0f);
                if (gradeBar != null) gradeBar.fillAmount = _gradeFill;
            }

            if (gradeBarFlash != null) gradeBarFlash.enabled = false;
            if (sparkles == null) return;
            foreach (UnityEngine.UI.Image sparkle in sparkles)
                if (sparkle != null) sparkle.enabled = false;
        }

        // 위 가운데 축이 제자리에 있도록 돌리면서 위치를 되돌린다.
        private void SetSwing(float degrees)
        {
            if (sign == null) return;

            Quaternion rotation = Quaternion.Euler(0f, 0f, degrees);
            Vector2 turned = rotation * _swingAxis;
            sign.localRotation = rotation;
            sign.anchoredPosition = _signPosition + _swingAxis - turned;
        }

        private static int CountWaiting(HabitatWorldState state)
        {
            int waiting = 0;
            for (int i = 0; i < state.Guests.Count; i++)
            {
                if (state.Guests[i].Phase == HabitatGuestPhase.Waiting) waiting++;
            }

            return waiting;
        }

        private void UpdatePunch()
        {
            if (_punchLeft <= 0f) return;

            _punchLeft -= Time.unscaledDeltaTime;
            float t = _punchLeft <= 0f ? 0f : Mathf.Sin(_punchLeft / PunchSeconds * Mathf.PI);
            gradeNext.rectTransform.localScale = Vector3.one * (1f + PunchScale * t);
        }
    }
}
