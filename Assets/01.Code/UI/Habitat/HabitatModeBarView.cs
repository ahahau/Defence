using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 칸 그리드 모드 중 위 가운데 안내 막대(목업 habitat-mockup6-grid): 무엇을 하는지 · 값, 누르는 법 · 취소. 모드가 없으면 숨긴다.
    /// ESC는 모드를 접는다.
    /// </summary>
    public sealed class HabitatModeBarView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private UnityEngine.UI.Image icon;
        [SerializeField] private Sprite plantIcon;
        [SerializeField] private Sprite oreIcon;
        [SerializeField] private Sprite slimeIcon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private UiFrameButton cancelButton;

        private HabitatPlayMode _shownMode = (HabitatPlayMode)(-1);
        private HabitatFacilityKind _shownKind;
        private int _shownWorker = int.MinValue;
        private int _shownHireCost = int.MinValue;

        public bool IsOpen => controller != null && controller.Mode != HabitatPlayMode.None;

        public void Close() => controller.CancelMode();

        private void OnEnable()
        {
            cancelButton.Button.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            if (cancelButton != null) cancelButton.Button.onClick.RemoveListener(Close);
        }

        private void Update()
        {
            HabitatPlayMode mode = controller.SettingsOpen ? HabitatPlayMode.None : controller.Mode;
            bool open = mode != HabitatPlayMode.None;
            if (root.activeSelf != open) root.SetActive(open);
            if (!open)
            {
                _shownMode = HabitatPlayMode.None;
                return;
            }

            HabitatWorld world = controller.World;
            int hireCost = HabitatWorkerRules.HireCost(world.Settings, world.State.HiredCount);
            int worker = controller.MovingWorkerId;
            if (mode == _shownMode && controller.PlaceKind == _shownKind && worker == _shownWorker && hireCost == _shownHireCost) return;
            _shownMode = mode;
            _shownKind = controller.PlaceKind;
            _shownWorker = worker;
            _shownHireCost = hireCost;

            string facility = HabitatNodeNames.FacilityName(controller.PlaceKind);
            switch (mode)
            {
                case HabitatPlayMode.Place:
                    icon.sprite = controller.PlaceKind == HabitatFacilityKind.Ore ? oreIcon : plantIcon;
                    title.SetText(facility + " 놓기 · {0}", world.Settings.FacilityCost);
                    hint.SetText("밝은 칸을 누르면 놓습니다 · 오른쪽 클릭 / ESC 취소");
                    break;
                case HabitatPlayMode.Move:
                    icon.sprite = controller.PlaceKind == HabitatFacilityKind.Ore ? oreIcon : plantIcon;
                    title.SetText(facility + " 옮기기");
                    hint.SetText("밝은 칸을 누르면 옮깁니다 · 오른쪽 클릭 / ESC 취소");
                    break;
                case HabitatPlayMode.HireSlime:
                    icon.sprite = slimeIcon;
                    title.SetText("슬라임 들이기 · {0}", hireCost);
                    hint.SetText("굴 안 밝은 칸을 누르면 가장 가까운 시설에 붙습니다 · 오른쪽 클릭 / ESC 취소");
                    break;
                default:
                    icon.sprite = slimeIcon;
                    HabitatWorker moving = world.FindWorker(worker);
                    title.SetText("일꾼 {0} 옮기기", moving == null ? 0 : moving.Number);
                    hint.SetText("굴 안 밝은 칸을 누르면 가장 가까운 시설로 옮깁니다(10초 쉼) · ESC 취소");
                    break;
            }
        }
    }
}
