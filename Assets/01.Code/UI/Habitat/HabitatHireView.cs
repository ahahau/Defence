using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>첫 버전 영입 창: 레벨 1 일꾼 단일 영입, 50부터 한 명마다 +10. 종류 차이는 후속 기획이다.</summary>
    public sealed class HabitatHireView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        // 기존 프리팹의 직렬화 이름/참조를 유지하며 첫 칸만 사용한다.
        [SerializeField] private TMP_Text[] candidateNames;
        [SerializeField] private TMP_Text[] candidateStats;
        [SerializeField] private UiFrameButton[] hireButtons;
        [SerializeField, HideInInspector] private UiFrameButton rerollButton;
        [SerializeField] private UiFrameButton closeButton;

        private bool _detailsBound;
        private int _shownHireCost = int.MinValue;
        private int _shownAffordable = int.MinValue;

        public bool IsOpen => controller != null && controller.Window == HabitatSideWindow.Hire;

        public void Close() => controller.CloseWindow();

        private void OnEnable()
        {
            PrepareSingleOffer();
            _detailsBound = false;
            _shownHireCost = _shownAffordable = int.MinValue;
            if (hireButtons != null && hireButtons.Length > 0 && hireButtons[0] != null)
                hireButtons[0].Button.onClick.AddListener(Hire);
            if (closeButton != null && controller != null) closeButton.Button.onClick.AddListener(controller.CloseWindow);
        }

        private void OnDisable()
        {
            if (hireButtons != null && hireButtons.Length > 0 && hireButtons[0] != null)
                hireButtons[0].Button.onClick.RemoveListener(Hire);
            if (closeButton != null && controller != null) closeButton.Button.onClick.RemoveListener(controller.CloseWindow);
        }

        private void Update()
        {
            bool open = IsOpen && !controller.SettingsOpen;
            if (root.activeSelf != open) root.SetActive(open);
            if (!open) return;

            HabitatSettings settings = controller.World.Settings;
            if (!_detailsBound)
            {
                _detailsBound = true;
                candidateNames[0].SetText("일꾼");
                candidateStats[0].SetText("레벨 1 · 힘 {0} · 재생 +{1}%", (float)settings.StrengthByLevel[0], (float)Mathf.RoundToInt(settings.RegenEffectByLevel[0] * 100f));
            }
            int cost = HabitatWorkerRules.HireCost(settings, controller.World.State.HiredCount);
            if (_shownHireCost != cost)
            {
                _shownHireCost = cost;
                hireButtons[0].Label.SetText("영입 · {0}", cost);
            }
            int affordable = controller.CanAfford(cost) ? 1 : 0;
            if (_shownAffordable == affordable) return;
            _shownAffordable = affordable;
            hireButtons[0].SetInteractable(affordable == 1);
        }

        // 이전 씬/프리팹도 잘못된 추가 선택지나 결제 버튼을 노출하지 않는다.
        private void PrepareSingleOffer()
        {
            if (root != null && root.transform is RectTransform rect)
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, 230f);
            if (rerollButton != null) rerollButton.gameObject.SetActive(false);
            if (candidateNames == null) return;
            for (int i = 1; i < candidateNames.Length; i++)
            {
                if (candidateNames[i] != null) candidateNames[i].transform.parent.gameObject.SetActive(false);
            }
        }

        private void Hire() => controller.Hire();
    }
}
