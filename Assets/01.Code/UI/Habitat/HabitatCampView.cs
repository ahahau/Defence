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
        [SerializeField, Tooltip("오는 손님 구성 막대의 세 칸(채굴 · 채집 · 전투). 가로 앵커로 너비를 정한다.")]
        private RectTransform[] mixParts;
        [SerializeField] private TMP_Text mixText;
        [SerializeField, Tooltip("손님 유치 방침 단추. 순서는 일반 · 채집 유치 · 대련 유치(HabitatGuestPolicy 값 순서).")]
        private UiFrameButton[] policyButtons;

        private readonly List<HabitatWorkerRowView> _rows = new List<HabitatWorkerRowView>();
        private int _shownMixKey = int.MinValue;
        private int _shownPolicy = int.MinValue;
        private UnityEngine.Events.UnityAction[] _policyActions;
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
            EnsurePolicyActions();
            for (int i = 0; i < PolicyCount; i++) policyButtons[i].Button.onClick.AddListener(_policyActions[i]);
            _shownPolicy = int.MinValue;
        }

        private void OnDisable()
        {
            if (closeButton != null) closeButton.Button.onClick.RemoveListener(Close);
            if (callButton != null) callButton.Button.onClick.RemoveListener(CallGuests);
            if (_policyActions != null)
                for (int i = 0; i < PolicyCount; i++) if (policyButtons[i] != null) policyButtons[i].Button.onClick.RemoveListener(_policyActions[i]);
        }

        private void Update()
        {
            bool open = IsOpen && !controller.SettingsOpen;
            if (root.activeSelf != open) root.SetActive(open);
            if (!open) return;

            HabitatWorld world = controller.World;
            RefreshGuests(world);
            RefreshMix(world);
            RefreshPolicy(world);
            RefreshCall(world);

            List<HabitatWorker> workers = world.State.Workers;
            while (_rows.Count < workers.Count) _rows.Add(CreateRow());
            for (int i = 0; i < _rows.Count; i++)
            {
                bool active = i < workers.Count;
                if (_rows[i].gameObject.activeSelf != active) _rows[i].gameObject.SetActive(active);
                if (active) _rows[i].Bind(world, workers[i]);
            }

            int owner = HabitatOwnerRules.Level(world.Settings, world.State);
            int countKey = workers.Count * 64 + owner;
            if (countKey == _shownCount) return;
            _shownCount = countKey;
            // 주인 레벨은 일꾼 제목에만 보인다(2026-12-15 사용자 목업 "안 나").
            count.SetText("일꾼 {0}명 · 최대 레벨 {1} (주인 {2})", workers.Count, HabitatOwnerRules.WorkerCap(world.Settings, owner), owner);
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

        // 추첨표 그대로의 비율이다. 다음 손님을 정하는 값이 아니므로 확률만 쓴다(개선 기획 5장 표현 경계).
        private void RefreshMix(HabitatWorld world)
        {
            if (mixText == null || mixParts == null || mixParts.Length < 3) return;
            HabitatGuestMix mix = HabitatGuestMix.Of(world.Settings, world.State);
            if (mix.Key == _shownMixKey) return;
            _shownMixKey = mix.Key;
            mix.Percents(out int ore, out int plant, out int fight);
            float start = 0f;
            start = SetPart(mixParts[0], start, ore);
            start = SetPart(mixParts[1], start, plant);
            SetPart(mixParts[2], start, fight);
            mixText.SetText("채굴 {0}% · 채집 {1}% · 전투 {2}%", (float)ore, (float)plant, (float)fight);
        }

        private static float SetPart(RectTransform part, float start, int percent)
        {
            float end = start + percent / 100f;
            part.anchorMin = new Vector2(start, 0f);
            part.anchorMax = new Vector2(end, 1f);
            part.offsetMin = Vector2.zero;
            part.offsetMax = Vector2.zero;
            return end;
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

        private int PolicyCount => policyButtons == null ? 0 : Mathf.Min(policyButtons.Length, 3);

        // 단추마다 같은 대리자 인스턴스로 구독 · 해제한다.
        private void EnsurePolicyActions()
        {
            if (_policyActions != null) return;
            _policyActions = new UnityEngine.Events.UnityAction[3];
            for (int i = 0; i < _policyActions.Length; i++)
            {
                HabitatGuestPolicy policy = (HabitatGuestPolicy)i;
                _policyActions[i] = () => controller.SetGuestPolicy(policy);
            }
        }

        private void RefreshPolicy(HabitatWorld world)
        {
            int policy = (int)world.State.GuestPolicy;
            if (policy == _shownPolicy) return;
            _shownPolicy = policy;
            for (int i = 0; i < PolicyCount; i++) policyButtons[i].SetSelected(i == policy);
        }

        private HabitatWorkerRowView CreateRow()
        {
            HabitatWorkerRowView row = Instantiate(rowTemplate, content);
            row.name = $"Worker_{_rows.Count}";
            row.Initialize(controller);
            return row;
        }
    }
}
