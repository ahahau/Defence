using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 위 막대: 마력, 등급 이름표와 다음 등급까지 남은 점수(T2), 손님 수 / 동시 상한(K10), 배속 1 · 2 · 3배와 설정.
    /// 값이 바뀔 때만 글자를 다시 쓴다.
    /// </summary>
    public sealed class HabitatHudView : MonoBehaviour
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private TMP_Text mana;
        [SerializeField] private TMP_Text grade;
        [SerializeField] private TMP_Text gradeNext;
        [SerializeField] private TMP_Text guests;
        [SerializeField] private UiFrameButton[] speedButtons;
        [SerializeField] private UiFrameButton settingsButton;

        private int _shownMana = int.MinValue;
        private int _shownGrade = int.MinValue;
        private int _shownNext = int.MinValue;
        private int _shownGuests = int.MinValue;
        private int _shownCap = int.MinValue;
        private int _shownSpeed = int.MinValue;

        private void OnEnable()
        {
            for (int i = 0; i < speedButtons.Length; i++)
            {
                int speed = i + 1;
                speedButtons[i].Button.onClick.AddListener(() => controller.SetSpeed(speed));
            }

            settingsButton.Button.onClick.AddListener(controller.OpenSettings);
        }

        private void OnDisable()
        {
            for (int i = 0; i < speedButtons.Length; i++)
            {
                if (speedButtons[i] != null) speedButtons[i].Button.onClick.RemoveAllListeners();
            }

            if (settingsButton != null) settingsButton.Button.onClick.RemoveListener(controller.OpenSettings);
        }

        private void Update()
        {
            HabitatWorld world = controller.World;
            HabitatWorldState state = world.State;

            int manaValue = (int)System.Math.Floor(state.Mana);
            if (manaValue != _shownMana)
            {
                _shownMana = manaValue;
                mana.SetText("마력 {0}", manaValue);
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
                _shownNext = next;
                gradeNext.SetText("다음 등급까지 {0}점", next);
            }

            int count = state.Guests.Count;
            int cap = world.GuestCap;
            if (count != _shownGuests || cap != _shownCap)
            {
                _shownGuests = count;
                _shownCap = cap;
                guests.SetText("손님 {0} / {1}", (float)count, (float)cap);
            }

            int speed = controller.Director.Speed;
            if (speed == _shownSpeed) return;

            _shownSpeed = speed;
            for (int i = 0; i < speedButtons.Length; i++) speedButtons[i].SetSelected(i + 1 == speed);
        }
    }
}
