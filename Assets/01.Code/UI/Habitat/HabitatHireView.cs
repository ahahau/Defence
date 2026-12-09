using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 영입 창: 후보 셋(T4)과 들이기 값(50 · 60 · 70 …), 다시 뽑기 값(10 · 20 …). 들이면 후보가 새로 나온다.
    /// 일꾼 종류 · 이름 · 모습은 새 에셋 뒤라 지금 후보는 모두 레벨 1 일꾼이다. 창이 열려 있어도 시간은 흐른다(K2-1).
    /// </summary>
    public sealed class HabitatHireView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text[] candidateNames;
        [SerializeField] private TMP_Text[] candidateStats;
        [SerializeField] private UiFrameButton[] hireButtons;
        [SerializeField] private UiFrameButton rerollButton;
        [SerializeField] private UiFrameButton closeButton;

        private int _shownRound = int.MinValue;
        private int _shownHireCost = int.MinValue;
        private int _shownRerollCost = int.MinValue;
        private int _shownAffordable = int.MinValue;

        public bool IsOpen => controller != null && controller.Window == HabitatSideWindow.Hire;

        public void Close() => controller.CloseWindow();

        private void OnEnable()
        {
            for (int i = 0; i < hireButtons.Length; i++)
            {
                int index = i;
                hireButtons[i].Button.onClick.AddListener(() => controller.Hire(index));
            }

            rerollButton.Button.onClick.AddListener(Reroll);
            closeButton.Button.onClick.AddListener(controller.CloseWindow);
        }

        private void OnDisable()
        {
            if (hireButtons != null)
            {
                for (int i = 0; i < hireButtons.Length; i++)
                {
                    if (hireButtons[i] != null) hireButtons[i].Button.onClick.RemoveAllListeners();
                }
            }

            if (rerollButton != null) rerollButton.Button.onClick.RemoveListener(Reroll);
            if (closeButton != null && controller != null) closeButton.Button.onClick.RemoveListener(controller.CloseWindow);
        }

        private void Update()
        {
            bool open = IsOpen && !controller.SettingsOpen;
            if (root.activeSelf != open) root.SetActive(open);
            if (!open) return;

            HabitatWorld world = controller.World;
            HabitatSettings settings = world.Settings;
            HabitatWorldState state = world.State;
            int hireCost = HabitatWorkerRules.HireCost(settings, state.HiredCount);
            int rerollCost = HabitatWorkerRules.RerollCost(settings, state.RerollsSinceHire);

            if (state.CandidateRound != _shownRound)
            {
                _shownRound = state.CandidateRound;
                RefreshCandidates(settings);
            }

            if (hireCost != _shownHireCost)
            {
                _shownHireCost = hireCost;
                for (int i = 0; i < hireButtons.Length; i++) hireButtons[i].Label.SetText("들이기 · {0}", hireCost);
            }

            if (rerollCost != _shownRerollCost)
            {
                _shownRerollCost = rerollCost;
                rerollButton.Label.SetText("다시 뽑기 · {0}", rerollCost);
            }

            int affordable = (controller.CanAfford(hireCost) ? 1 : 0) | (controller.CanAfford(rerollCost) ? 2 : 0);
            if (affordable == _shownAffordable) return;

            _shownAffordable = affordable;
            for (int i = 0; i < hireButtons.Length; i++) hireButtons[i].SetInteractable((affordable & 1) != 0);
            rerollButton.SetInteractable((affordable & 2) != 0);
        }

        // 후보 차이는 새 에셋 뒤라 지금은 모두 같은 레벨 1 일꾼이다.
        private void RefreshCandidates(HabitatSettings settings)
        {
            int strength = settings.StrengthByLevel[0];
            int percent = Mathf.RoundToInt(settings.RegenEffectByLevel[0] * 100f);
            for (int i = 0; i < candidateNames.Length; i++)
            {
                candidateNames[i].SetText("일꾼 후보 {0}", i + 1);
                candidateStats[i].SetText("레벨 1 · 힘 {0} · 재생 +{1}%", (float)strength, (float)percent);
            }
        }

        private void Reroll() => controller.Reroll();
    }
}
