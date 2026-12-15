using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 고른 시설 창: 종류, 남은 회분 / 최대, 상태(재생 · 쓰는 중 · 오는 중 · 빔), 강화(35, 단계) · 옮기기 · 치우기(돌려받는 마력),
    /// 붙은 일꾼(최대 3, 재생 효과 합, 한 명씩 옮기기 · 빼기, 2026-12-10 사용자).
    /// 손님이 쓰는 중이면 세 버튼을 모두 끈다(T3). 창이 열려 있어도 시간은 흐른다(K2-1).
    /// </summary>
    public sealed class HabitatFacilityPanelView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text title;
        [SerializeField, Tooltip("제목 옆 종류 아이콘(돌벽 스킨). 비어 있으면 쓰지 않는다.")] private UnityEngine.UI.Image titleIcon;
        [SerializeField] private Sprite oreIcon;
        [SerializeField] private Sprite plantIcon;
        [SerializeField] private TMP_Text stock;
        [SerializeField] private TMP_Text status;
        [SerializeField] private UiFrameButton upgradeButton;
        [SerializeField] private UiFrameButton moveButton;
        [SerializeField] private UiFrameButton removeButton;
        [SerializeField, Tooltip("버튼 아래 한 줄. 마지막 시설이면 치울 수 없는 이유를 보인다(F3).")] private TMP_Text note;
        [SerializeField] private UiFrameButton closeButton;
        [SerializeField] private TMP_Text workersHeader;
        [SerializeField] private TMP_Text[] workerNames;
        [SerializeField] private UiFrameButton[] unassignButtons;
        [SerializeField, Tooltip("노드 칸을 눌러 다른 시설로 옮긴다. unassignButtons와 같은 순서.")] private UiFrameButton[] moveWorkerButtons;

        private int[] _slotWorkerIds;
        private int[] _shownSlotKeys;
        private int _shownWorkersKey = int.MinValue;

        private int _shownId = int.MinValue;
        private int _shownStock = int.MinValue;
        private int _shownMax = int.MinValue;
        private int _shownStatus = int.MinValue;
        private int _shownUpgrades = int.MinValue;
        private int _shownRefundTenths = int.MinValue;
        private int _shownButtons = int.MinValue;

        /// <summary>ESC는 놓기 · 옮기기를 먼저 접고, 그다음 고른 시설을 놓는다.</summary>
        /// <summary>현재 안내에 맞고 실행 가능한 시설 조작.</summary>
        public RectTransform TutorialTarget(int step)
        {
            if (!IsOpen) return null;
            if (step == 2) return upgradeButton.Button.interactable ? (RectTransform)upgradeButton.transform : null;
            if (step == 4)
            {
                foreach (UiFrameButton button in moveWorkerButtons)
                    if (button.gameObject.activeInHierarchy && button.Button.interactable) return (RectTransform)button.transform;
            }
            return null;
        }

        public bool IsOpen => controller != null && (controller.Mode != HabitatPlayMode.None || controller.SelectedFacility != null);

        public void Close()
        {
            if (controller.Mode != HabitatPlayMode.None) controller.CancelMode();
            else controller.ClearSelection();
        }

        private void OnEnable()
        {
            upgradeButton.Button.onClick.AddListener(Upgrade);
            moveButton.Button.onClick.AddListener(controller.BeginMoveSelected);
            removeButton.Button.onClick.AddListener(Remove);
            closeButton.Button.onClick.AddListener(controller.ClearSelection);
            EnsureRuntimeState();
            for (int i = 0; i < unassignButtons.Length; i++)
            {
                int slot = i;
                unassignButtons[i].Button.onClick.AddListener(() => Unassign(slot));
                moveWorkerButtons[i].Button.onClick.AddListener(() => MoveWorker(slot));
            }
        }

        private void OnDisable()
        {
            if (unassignButtons != null)
            {
                for (int i = 0; i < unassignButtons.Length; i++)
                {
                    if (unassignButtons[i] != null) unassignButtons[i].Button.onClick.RemoveAllListeners();
                }
            }

            if (moveWorkerButtons != null)
            {
                for (int i = 0; i < moveWorkerButtons.Length; i++)
                {
                    if (moveWorkerButtons[i] != null) moveWorkerButtons[i].Button.onClick.RemoveAllListeners();
                }
            }

            if (upgradeButton != null) upgradeButton.Button.onClick.RemoveListener(Upgrade);
            if (removeButton != null) removeButton.Button.onClick.RemoveListener(Remove);
            if (controller == null) return;
            if (moveButton != null) moveButton.Button.onClick.RemoveListener(controller.BeginMoveSelected);
            if (closeButton != null) closeButton.Button.onClick.RemoveListener(controller.ClearSelection);
        }

        private void Update()
        {
            HabitatFacility facility = controller.SettingsOpen ? null : controller.SelectedFacility;
            bool visible = facility != null && controller.Mode == HabitatPlayMode.None;
            if (root.activeSelf != visible) root.SetActive(visible);
            if (!visible)
            {
                _shownId = int.MinValue;
                return;
            }

            HabitatWorld world = controller.World;
            HabitatSettings settings = world.Settings;
            bool inUse = world.IsInUse(facility);
            if (facility.Id != _shownId)
            {
                _shownId = facility.Id;
                _shownStock = _shownMax = _shownStatus = _shownUpgrades = _shownRefundTenths = _shownButtons = _shownWorkersKey = int.MinValue;
                for (int i = 0; i < _shownSlotKeys.Length; i++) _shownSlotKeys[i] = int.MinValue;
                title.SetText(facility.Kind == HabitatFacilityKind.Ore ? "수정 광맥" : "버섯밭");
                if (titleIcon != null) titleIcon.sprite = facility.Kind == HabitatFacilityKind.Ore ? oreIcon : plantIcon;
            }

            int max = HabitatFacilityRules.MaxStock(settings, facility);
            if (facility.Stock != _shownStock || max != _shownMax)
            {
                _shownStock = facility.Stock;
                _shownMax = max;
                stock.SetText("남은 회분 {0} / {1}", (float)facility.Stock, (float)max);
            }

            RefreshStatus(world, facility, inUse);
            RefreshWorkers(world, facility);
            RefreshButtons(world, facility, inUse);
        }

        // 상태 칸: 양수는 재생 남은 초, 음수는 그 밖의 상태다.
        private void RefreshStatus(HabitatWorld world, HabitatFacility facility, bool inUse)
        {
            int code;
            if (HabitatFacilityRules.IsRegenerating(facility)) code = Mathf.CeilToInt(HabitatFacilityRules.RegenSecondsLeft(facility, world.RegenSum(facility)));
            else if (inUse) code = -1;
            else if (facility.HolderGuestId >= 0) code = -2;
            else code = -3;
            if (code == _shownStatus) return;

            _shownStatus = code;
            if (code > 0) status.SetText("다시 차는 중 · {0}초", code);
            else if (code == -1) status.SetText("손님이 쓰는 중");
            else if (code == -2) status.SetText("손님이 오는 중");
            else status.SetText("비어 있음");
        }

        private void RefreshButtons(HabitatWorld world, HabitatFacility facility, bool inUse)
        {
            HabitatSettings settings = world.Settings;
            bool canUpgrade = HabitatFacilityRules.CanUpgrade(settings, facility);
            if (facility.Upgrades != _shownUpgrades)
            {
                _shownUpgrades = facility.Upgrades;
                // 강화로 늘어나는 회분을 전후로 보인다(2026-12-15 사용자 "강화 단추에 회분 전후").
                int stockNow = HabitatFacilityRules.MaxStock(settings, facility);
                if (canUpgrade) upgradeButton.Label.SetText("강화 · {0} · 회분 {1} → {2}", (float)settings.UpgradeCost, (float)stockNow, (float)(stockNow + settings.StockPerUpgrade));
                else upgradeButton.Label.SetText("강화 끝  ({0}/{1})", (float)facility.Upgrades, (float)settings.MaxUpgrades);
            }

            int refundTenths = Mathf.RoundToInt((float)HabitatFacilityRules.RemoveRefund(settings, facility) * 10f);
            if (refundTenths != _shownRefundTenths)
            {
                _shownRefundTenths = refundTenths;
                removeButton.Label.SetText("치우기 · +{0:1}", refundTenths / 10f);
            }

            bool affordable = controller.CanAfford(settings.UpgradeCost);
            bool last = HabitatFacilityRules.IsLastFacility(world.State.Facilities);
            // 도전이 잡힌 시설은 결과 표시가 끝날 때까지 옮기기 · 치우기를 막는다. 강화는 그대로 된다(C3 · C9).
            bool locked = world.IsChallengeLocked(facility.Id);
            int buttons = (inUse ? 1 : 0) | (canUpgrade ? 2 : 0) | (affordable ? 4 : 0) | (last ? 8 : 0) | (locked ? 16 : 0);
            if (buttons == _shownButtons) return;

            _shownButtons = buttons;
            upgradeButton.SetInteractable(!inUse && canUpgrade && affordable);
            moveButton.SetInteractable(!inUse && !locked);
            removeButton.SetInteractable(!inUse && !last && !locked);
            // 도전 중 그 시설 일꾼을 빼면 거의 늘 진다(2026-12-11 시뮬레이션 104/104). 빼기는 막지 않고 알린다(2026-12-11 사용자).
            if (note != null) note.SetText(locked ? "도전 중 · 일꾼을 빼면 질 수 있음" : last ? "마지막 시설은 치울 수 없습니다" : "손님이 쓰는 동안 바꿀 수 없음");
        }

        // 붙은 일꾼을 들인 순서로 세 칸에 둔다. 칸마다 이름 · 레벨 · 쉼이 바뀔 때만 다시 쓴다.
        private void RefreshWorkers(HabitatWorld world, HabitatFacility facility)
        {
            HabitatSettings settings = world.Settings;
            List<HabitatWorker> workers = world.State.Workers;
            int filled = 0;
            for (int i = 0; i < workers.Count && filled < _slotWorkerIds.Length; i++)
            {
                if (workers[i].FacilityId == facility.Id) _slotWorkerIds[filled++] = workers[i].Id;
            }

            for (int i = filled; i < _slotWorkerIds.Length; i++) _slotWorkerIds[i] = -1;

            int percent = Mathf.RoundToInt(world.RegenSum(facility) * 100f);
            int power = HabitatDuelRules.FacilityPower(settings, workers, facility);
            int headerKey = (filled * 1000 + percent) * 1000 + power;
            if (headerKey != _shownWorkersKey)
            {
                _shownWorkersKey = headerKey;
                workersHeader.SetText("일꾼 {0} / {1} · 힘 {2} · 재생 +{3}%", filled, settings.WorkersPerFacility, power, percent);
            }

            for (int i = 0; i < _slotWorkerIds.Length; i++)
            {
                HabitatWorker worker = world.FindWorker(_slotWorkerIds[i]);
                int rest = worker != null && HabitatWorkerRules.IsResting(worker) ? Mathf.CeilToInt(worker.RestRemaining) : 0;
                int key = worker == null ? -1 : worker.Id * 10000 + worker.Level * 100 + rest;
                if (key == _shownSlotKeys[i]) continue;

                _shownSlotKeys[i] = key;
                unassignButtons[i].SetVisible(worker != null);
                moveWorkerButtons[i].SetVisible(worker != null);
                if (worker == null) workerNames[i].SetText("빈 자리");
                // 쉼은 아랫줄에 쓴다. 한 줄이면 글 칸(188)을 넘는다(2026-12-14 사용자 "쉼을 아랫줄로").
                else if (rest > 0) workerNames[i].SetText(HabitatNodeNames.WorkerName(worker.Kind) + " {0} · 레벨 {1}\n쉼 {2}초", worker.Number, worker.Level, rest);
                else workerNames[i].SetText(HabitatNodeNames.WorkerName(worker.Kind) + " {0} · 레벨 {1}", (float)worker.Number, (float)worker.Level);
            }
        }

        private void Unassign(int slot)
        {
            if (_slotWorkerIds != null && _slotWorkerIds[slot] >= 0) controller.Unassign(_slotWorkerIds[slot]);
        }

        private void MoveWorker(int slot)
        {
            if (_slotWorkerIds != null && _slotWorkerIds[slot] >= 0) controller.BeginMoveWorker(_slotWorkerIds[slot]);
        }

        private void EnsureRuntimeState()
        {
            if (_slotWorkerIds == null || _slotWorkerIds.Length != workerNames.Length) _slotWorkerIds = new int[workerNames.Length];
            if (_shownSlotKeys == null || _shownSlotKeys.Length != workerNames.Length) _shownSlotKeys = new int[workerNames.Length];
        }

        private void Upgrade() => controller.UpgradeSelected();

        private void Remove() => controller.RemoveSelected();
    }
}
