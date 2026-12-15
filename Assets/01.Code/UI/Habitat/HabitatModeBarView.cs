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
        [SerializeField, Tooltip("일꾼 종류 아이콘. 슬라임 · 골렘 · 꽃눈 순서(HabitatWorkerKind).")] private Sprite[] workerIcons;
        [SerializeField, Tooltip("장식 아이콘. 촛불 · 항아리 · 책장 · 모닥불 · 보물상자 순서(HabitatDecorationKind).")] private Sprite[] decorationIcons;
        [SerializeField, Tooltip("장식 치우기 아이콘.")] private Sprite clearIcon;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text hint;
        [SerializeField] private UiFrameButton cancelButton;

        private HabitatPlayMode _shownMode = (HabitatPlayMode)(-1);
        private HabitatFacilityKind _shownKind;
        private int _shownWorker = int.MinValue;
        private int _shownHireCost = int.MinValue;
        private HabitatWorkerKind _shownHireKind;
        private HabitatDecorationKind _shownDecoration;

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
            if (mode == _shownMode && controller.PlaceKind == _shownKind && worker == _shownWorker && hireCost == _shownHireCost && controller.HireKind == _shownHireKind
                && controller.DecorationKind == _shownDecoration) return;
            _shownMode = mode;
            _shownDecoration = controller.DecorationKind;
            _shownHireKind = controller.HireKind;
            _shownKind = controller.PlaceKind;
            _shownWorker = worker;
            _shownHireCost = hireCost;

            string facility = HabitatNodeNames.FacilityName(controller.PlaceKind);
            switch (mode)
            {
                case HabitatPlayMode.Place:
                    icon.sprite = controller.PlaceKind == HabitatFacilityKind.Ore ? oreIcon : plantIcon;
                    title.SetText(facility + " 놓기 · " + HabitatNumberText.Group(world.Settings.FacilityCost));
                    hint.SetText("밝은 칸을 누르면 놓습니다 · 오른쪽 클릭 / ESC 취소");
                    break;
                case HabitatPlayMode.Move:
                    icon.sprite = controller.PlaceKind == HabitatFacilityKind.Ore ? oreIcon : plantIcon;
                    title.SetText(facility + " 옮기기");
                    hint.SetText("밝은 칸을 누르면 옮깁니다 · 오른쪽 클릭 / ESC 취소");
                    break;
                case HabitatPlayMode.HireSlime:
                    icon.sprite = WorkerIcon(controller.HireKind);
                    title.SetText(HabitatNodeNames.WorkerName(controller.HireKind) + " 들이기 · " + HabitatNumberText.Group(hireCost));
                    hint.SetText("밝은 칸을 누르면 가까운 시설에 붙습니다 · ESC 취소");
                    break;
                case HabitatPlayMode.PlaceDecoration:
                    int index = (int)controller.DecorationKind;
                    icon.sprite = decorationIcons != null && index < decorationIcons.Length ? decorationIcons[index] : null;
                    title.SetText(HabitatNodeNames.DecorationName(controller.DecorationKind) + " 놓기 · " + HabitatNumberText.Group(HabitatCommands.DecorationCost(world.Settings, controller.DecorationKind)));
                    hint.SetText("밝은 칸을 누르면 놓습니다 · 오른쪽 클릭 / ESC 취소");
                    break;
                case HabitatPlayMode.ClearDecoration:
                    icon.sprite = clearIcon;
                    title.SetText("장식 치우기 · 환불 없음");
                    hint.SetText("치울 장식을 누르세요 · 오른쪽 클릭 / ESC 취소");
                    break;
                default:
                    HabitatWorker moving = world.FindWorker(worker);
                    icon.sprite = WorkerIcon(moving == null ? HabitatWorkerKind.Slime : moving.Kind);
                    title.SetText("일꾼 {0} 옮기기", moving == null ? 0 : moving.Number);
                    hint.SetText("밝은 칸을 누르면 옮깁니다 · 10초 쉼 · ESC 취소");
                    break;
            }
        }

        private Sprite WorkerIcon(HabitatWorkerKind kind)
        {
            int index = (int)kind;
            return workerIcons != null && index < workerIcons.Length ? workerIcons[index] : null;
        }
    }
}
