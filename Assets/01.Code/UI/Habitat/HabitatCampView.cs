using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 야영지 패널(R9, 목업 habitat-mockup6-camp): 손님 수 · 다음 손님까지, 손님 부르기(단계 값 · 빠르기 · 상한), 일꾼 목록(옮기기 · 레벨).
    /// 줄은 생성기가 만든 틀을 복제해 늘리고 지우지 않는다. 열려 있어도 시간은 흐른다(K2-1).
    /// </summary>
    public sealed class HabitatCampView : MonoBehaviour, IEscapeClosable
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text guests;
        [SerializeField] private UiFrameButton callButton;
        [SerializeField] private TMP_Text count;
        [SerializeField] private RectTransform content;
        [SerializeField] private HabitatWorkerRowView rowTemplate;
        [SerializeField] private TMP_Text empty;
        [SerializeField] private UiFrameButton closeButton;

        private readonly List<HabitatWorkerRowView> _rows = new List<HabitatWorkerRowView>();
        private int _shownCount = int.MinValue;
        private int _shownGuestsKey = int.MinValue;
        private int _shownCallLevel = int.MinValue;
        private int _shownCallAffordable = int.MinValue;

        public bool IsOpen => controller != null && controller.Window == HabitatSideWindow.Camp;

        public void Close() => controller.ClearNode();

        /// <summary>야영지 안내에서 실행할 수 있는 첫 조작.</summary>
        public RectTransform TutorialTarget(int step)
        {
            if (!IsOpen) return null;
            if (step == 9) return callButton.Button.interactable ? (RectTransform)callButton.transform : null;
            if (step == 4 || step == 7)
            {
                foreach (HabitatWorkerRowView row in _rows)
                    if (row.gameObject.activeInHierarchy && row.TutorialTarget(step) != null) return row.TutorialTarget(step);
            }
            return null;
        }

        private void OnEnable()
        {
            closeButton.Button.onClick.AddListener(Close);
            callButton.Button.onClick.AddListener(CallGuests);
        }

        private void OnDisable()
        {
            if (closeButton != null) closeButton.Button.onClick.RemoveListener(Close);
            if (callButton != null) callButton.Button.onClick.RemoveListener(CallGuests);
        }

        private void Update()
        {
            bool open = IsOpen && !controller.SettingsOpen;
            if (root.activeSelf != open) root.SetActive(open);
            if (!open) return;

            HabitatWorld world = controller.World;
            RefreshGuests(world);
            RefreshCall(world);

            List<HabitatWorker> workers = world.State.Workers;
            while (_rows.Count < workers.Count) _rows.Add(CreateRow());
            for (int i = 0; i < _rows.Count; i++)
            {
                bool active = i < workers.Count;
                if (_rows[i].gameObject.activeSelf != active) _rows[i].gameObject.SetActive(active);
                if (active) _rows[i].Bind(world, workers[i]);
            }

            if (workers.Count == _shownCount) return;
            _shownCount = workers.Count;
            count.SetText("일꾼 {0}명", workers.Count);
            bool none = workers.Count == 0;
            if (empty.gameObject.activeSelf != none) empty.gameObject.SetActive(none);
        }

        private void RefreshGuests(HabitatWorld world)
        {
            int next = Mathf.Max(0, Mathf.CeilToInt((float)(world.State.NextGuestAt - world.State.Time)));
            int key = (world.State.Guests.Count * 1000 + world.GuestCap) * 1000 + next;
            if (key == _shownGuestsKey) return;
            _shownGuestsKey = key;
            // 상한이 차 있으면 다음 손님 초는 적지 않는다.
            if (world.State.Guests.Count >= world.GuestCap) guests.SetText("손님 {0} / {1}", (float)world.State.Guests.Count, (float)world.GuestCap);
            else guests.SetText("손님 {0} / {1} · {2}초 뒤 손님", (float)world.State.Guests.Count, (float)world.GuestCap, (float)next);
        }

        private void RefreshCall(HabitatWorld world)
        {
            int level = world.State.CallLevel;
            int cost = HabitatGradeRules.CallCost(world.Settings, level);
            int affordable = controller.CanAfford(cost) ? 1 : 0;
            if (level == _shownCallLevel && affordable == _shownCallAffordable) return;
            if (level != _shownCallLevel)
            {
                int speed = Mathf.RoundToInt(world.Settings.CallSpeedPerLevel * 100f);
                callButton.SetLabel($"손님 부르기 · {FormatCost(cost)}  (빠르기 +{speed}% · 상한 +{world.Settings.CallCapPerLevel})");
            }

            _shownCallLevel = level;
            _shownCallAffordable = affordable;
            callButton.SetInteractable(affordable == 1);
        }

        // 값이 단계마다 커져 칸을 넘지 않게 만 · 억 단위로 줄인다.
        private static string FormatCost(int cost)
        {
            if (cost >= 100000000) return $"{cost / 100000000f:0.#}억";
            if (cost >= 10000) return $"{cost / 10000f:0.#}만";
            return cost.ToString("N0");
        }

        private void CallGuests() => controller.CallGuests();

        private HabitatWorkerRowView CreateRow()
        {
            HabitatWorkerRowView row = Instantiate(rowTemplate, content);
            row.name = $"Worker_{_rows.Count}";
            row.Initialize(controller);
            return row;
        }
    }
}
