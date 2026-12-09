using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 아래 막대: 수정 · 버섯 놓기(35), 영입 · 일꾼 창 열기, 손님 부르기(단계 · 다음 값), 놓기 · 옮기기 · 붙이기 중 안내 · 취소. 마력이 모자라면 놓기 버튼을 끈다.
    /// </summary>
    public sealed class HabitatToolbarView : MonoBehaviour
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private UiFrameButton oreButton;
        [SerializeField] private UiFrameButton plantButton;
        [SerializeField] private UiFrameButton hireButton;
        [SerializeField] private UiFrameButton workersButton;
        [SerializeField] private UiFrameButton callButton;
        [SerializeField] private UiFrameButton cancelButton;
        [SerializeField] private TMP_Text hint;

        private HabitatPlayMode _shownMode = (HabitatPlayMode)(-1);
        private HabitatFacilityKind _shownKind;
        private int _shownAffordable = -1;
        private int _shownAssigning = -1;
        private HabitatSideWindow _shownWindow = (HabitatSideWindow)(-1);
        private int _shownCallLevel = -1;
        private int _shownCallAffordable = -1;

        private void OnEnable()
        {
            oreButton.Button.onClick.AddListener(BeginOre);
            plantButton.Button.onClick.AddListener(BeginPlant);
            cancelButton.Button.onClick.AddListener(controller.CancelMode);
            hireButton.Button.onClick.AddListener(ToggleHire);
            workersButton.Button.onClick.AddListener(ToggleWorkers);
            callButton.Button.onClick.AddListener(CallGuests);
        }

        private void OnDisable()
        {
            if (oreButton != null) oreButton.Button.onClick.RemoveListener(BeginOre);
            if (plantButton != null) plantButton.Button.onClick.RemoveListener(BeginPlant);
            if (hireButton != null) hireButton.Button.onClick.RemoveListener(ToggleHire);
            if (workersButton != null) workersButton.Button.onClick.RemoveListener(ToggleWorkers);
            if (callButton != null) callButton.Button.onClick.RemoveListener(CallGuests);
            if (cancelButton != null && controller != null) cancelButton.Button.onClick.RemoveListener(controller.CancelMode);
        }

        private void Update()
        {
            int affordable = controller.CanAfford(controller.World.Settings.FacilityCost) ? 1 : 0;
            if (affordable != _shownAffordable)
            {
                _shownAffordable = affordable;
                oreButton.SetInteractable(affordable == 1);
                plantButton.SetInteractable(affordable == 1);
            }

            RefreshCall();

            HabitatSideWindow window = controller.Window;
            if (window != _shownWindow)
            {
                _shownWindow = window;
                hireButton.SetSelected(window == HabitatSideWindow.Hire);
                workersButton.SetSelected(window == HabitatSideWindow.Workers);
            }

            HabitatPlayMode mode = controller.Mode;
            HabitatFacilityKind kind = controller.PlaceKind;
            int assigning = controller.AssigningWorkerId;
            if (mode == _shownMode && kind == _shownKind && assigning == _shownAssigning) return;
            _shownAssigning = assigning;

            _shownMode = mode;
            _shownKind = kind;
            oreButton.SetSelected(mode == HabitatPlayMode.Place && kind == HabitatFacilityKind.Ore);
            plantButton.SetSelected(mode == HabitatPlayMode.Place && kind == HabitatFacilityKind.Plant);
            cancelButton.SetVisible(mode != HabitatPlayMode.None);
            switch (mode)
            {
                case HabitatPlayMode.Place:
                    hint.SetText("놓을 자리를 누르세요 · 오른쪽 클릭으로 취소");
                    break;
                case HabitatPlayMode.Move:
                    hint.SetText("옮길 자리를 누르세요 · 오른쪽 클릭으로 취소");
                    break;
                case HabitatPlayMode.Assign:
                    HabitatWorker worker = controller.World.FindWorker(assigning);
                    hint.SetText("일꾼 {0} · 붙일 시설을 누르세요 · 오른쪽 클릭 취소", worker == null ? 0 : worker.Number);
                    break;
                default:
                    hint.SetText(string.Empty);
                    break;
            }
        }

        private void BeginOre() => controller.BeginPlace(HabitatFacilityKind.Ore);

        private void BeginPlant() => controller.BeginPlace(HabitatFacilityKind.Plant);

        private void ToggleHire() => controller.ToggleWindow(HabitatSideWindow.Hire);

        private void ToggleWorkers() => controller.ToggleWindow(HabitatSideWindow.Workers);

        private void CallGuests() => controller.CallGuests();

        private void RefreshCall()
        {
            HabitatWorld world = controller.World;
            int level = world.State.CallLevel;
            int cost = HabitatGradeRules.CallCost(world.Settings, level);
            int affordable = controller.CanAfford(cost) ? 1 : 0;
            if (level == _shownCallLevel && affordable == _shownCallAffordable) return;

            if (level != _shownCallLevel) callButton.SetLabel($"부르기 {level}단계 · {FormatCost(cost)}");
            _shownCallLevel = level;
            _shownCallAffordable = affordable;
            callButton.SetInteractable(affordable == 1);
        }

        // 값이 단계마다 커져 칸을 넘지 않게 만 · 억 단위로 줄인다. 가장 큰 값(int 최대)도 "21.5억"이다.
        private static string FormatCost(int cost)
        {
            if (cost >= 100000000) return $"{cost / 100000000f:0.#}억";
            if (cost >= 10000) return $"{cost / 10000f:0.#}만";
            return cost.ToString("N0");
        }
    }
}
