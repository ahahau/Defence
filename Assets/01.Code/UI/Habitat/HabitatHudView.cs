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
        [SerializeField] private UiFrameButton speedButton;
        [SerializeField] private UiFrameButton settingsButton;

        private const float PunchSeconds = 0.25f;
        private const float PunchScale = 0.15f;

        private int _shownMana = int.MinValue;
        private int _shownGrade = int.MinValue;
        private int _shownNext = int.MinValue;
        private int _shownGuests = int.MinValue;
        private int _shownCap = int.MinValue;
        private int _shownSpeed = int.MinValue;
        private float _punchLeft;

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
            HabitatWorld world = controller.World;
            HabitatWorldState state = world.State;

            int manaValue = (int)System.Math.Floor(state.Mana);
            if (manaValue != _shownMana)
            {
                _shownMana = manaValue;
                mana.SetText("{0}", manaValue);
            }

            int gradeValue = world.Grade;
            int next = HabitatGradeRules.PointsToReach(world.Settings, gradeValue + 1) - state.GradePoints;
            if (gradeValue != _shownGrade)
            {
                _shownGrade = gradeValue;
                grade.SetText(HabitatGradeRules.Label(gradeValue) + " · 등급 {0}", gradeValue);
            }

            if (next != _shownNext)
            {
                // 점수를 얻으면(남은 점수가 줄면) 글자를 살짝 튀긴다(2026-12-09 사용자 "조용하게").
                if (_shownNext != int.MinValue && next < _shownNext) _punchLeft = PunchSeconds;
                _shownNext = next;
                gradeNext.SetText("다음 등급까지 {0}점", next);
                int from = HabitatGradeRules.PointsToReach(world.Settings, gradeValue);
                int to = HabitatGradeRules.PointsToReach(world.Settings, gradeValue + 1);
                if (gradeBar != null) gradeBar.fillAmount = to > from ? Mathf.Clamp01((float)(state.GradePoints - from) / (to - from)) : 1f;
            }

            int count = state.Guests.Count;
            int cap = world.GuestCap;
            if (count != _shownGuests || cap != _shownCap)
            {
                _shownGuests = count;
                _shownCap = cap;
                guests.SetText("{0} / {1}", (float)count, (float)cap);
            }

            int speed = controller.Director.Speed;
            if (speed == _shownSpeed) return;

            _shownSpeed = speed;
            speedButton.SetLabel($"{speed}배");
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
