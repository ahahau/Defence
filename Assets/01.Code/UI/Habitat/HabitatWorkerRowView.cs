using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>야영지 일꾼 목록의 한 줄: 이름 · 레벨 · 진화, 있는 곳(노드 · 시설) · 쉼, 힘 · 재생 · 경험치 · 승리, 옮기기 · 레벨 올리기 버튼. 값이 바뀔 때만 다시 쓴다.</summary>
    public sealed class HabitatWorkerRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField, Tooltip("줄 왼쪽 일꾼 아이콘(돌벽 스킨). 비어 있으면 쓰지 않는다.")] private UnityEngine.UI.Image icon;
        [SerializeField, Tooltip("종류별 아이콘. 슬라임 · 골렘 · 꽃눈 순서(HabitatWorkerKind).")] private Sprite[] kindIcons;
        [SerializeField, Tooltip("종류별 진화 아이콘. kindIcons와 같은 순서.")] private Sprite[] evolvedIcons;
        [SerializeField] private TMP_Text stats;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text progress;
        [SerializeField, Tooltip("노드 칸을 눌러 다른 시설로 옮긴다(2026-12-10 사용자).")] private UiFrameButton moveButton;
        [SerializeField] private UiFrameButton levelButton;

        private HabitatPlayController _controller;
        private int _workerId = -1;
        private int _shownKey = int.MinValue;
        private int _shownStatusKey = int.MinValue;
        private int _shownAffordable = int.MinValue;

        public int WorkerId => _workerId;

        /// <summary>목록에서 안내할 조작. 잠긴 버튼은 반환하지 않는다.</summary>
        public RectTransform TutorialTarget(int step)
        {
            UiFrameButton button = step == 4 ? moveButton : levelButton;
            return button.Button.interactable ? (RectTransform)button.transform : null;
        }

        /// <summary>목록이 줄을 만들 때 한 번 부른다.</summary>
        public void Initialize(HabitatPlayController controller)
        {
            _controller = controller;
            moveButton.Button.onClick.AddListener(BeginMove);
            levelButton.Button.onClick.AddListener(LevelUp);
        }

        public void Bind(HabitatWorld world, HabitatWorker worker)
        {
            if (worker.Id != _workerId)
            {
                _workerId = worker.Id;
                _shownKey = _shownStatusKey = _shownAffordable = int.MinValue;
            }

            HabitatSettings settings = world.Settings;
            HabitatFacility facility = world.FindFacility(worker.FacilityId);
            // 붙은 시설이 바뀌면 궁합 값이 바뀐다. 시설 없음은 0, 있으면 종류 + 1.
            int facilityKey = facility == null ? 0 : (int)facility.Kind + 1;
            int cap = HabitatOwnerRules.WorkerCap(settings, world.State);
            int key = ((((worker.Level * 100 + worker.Experience) * 1000 + worker.Wins) * 2 + (worker.Evolved ? 1 : 0)) * 3 + facilityKey) * 16 + cap;
            if (key != _shownKey)
            {
                _shownKey = key;
                if (icon != null) icon.sprite = KindIcon(worker);
                string name = HabitatNodeNames.WorkerName(worker.Kind);
                // 진화 표시는 아랫줄(승리 수 앞)에 쓴다. 이름 줄에 붙이면 옮기기 단추 밑으로 넘친다(2026-12-14 사용자 "진화 아래로").
                title.SetText(name + " {0} · 레벨 {1}", (float)worker.Number, (float)worker.Level);
                // 붙은 시설의 궁합을 반영한 값(2026-12-10 사용자). 시설이 없으면 기본값.
                int strength = facility == null ? HabitatWorkerRules.Strength(settings, worker) : HabitatWorkerRules.Strength(settings, worker, facility.Kind);
                float regen = facility == null ? HabitatWorkerRules.RegenEffect(settings, worker) : HabitatWorkerRules.RegenEffect(settings, worker, facility.Kind);
                int percent = Mathf.RoundToInt(regen * 100f);
                // 경험치는 다음 레벨까지의 진척(E12), 승리는 진화까지 센다. 레벨 5면 경험치는 적지 않는다(E8).
                stats.SetText("힘 {0} · 재생 +{1}%", (float)strength, (float)percent);
                bool ownerCapped = HabitatWorkerRules.IsOwnerCapped(settings, world.State, worker);
                int ownerNeeded = HabitatOwnerRules.LevelFor(settings, worker.Level + 1);
                // 주인 레벨에 막혀 경험이 꽉 차면 언제 오르는지를 쓴다(2026-12-15 사용자 목업 "안 가").
                if (ownerCapped && worker.Experience >= settings.ExperiencePerLevel)
                    // 숫자 읽기의 끝소리로 조사를 고른다(2 · 4 · 5 · 9는 "가").
                    progress.SetText("경험 {0}/{0} · 주인 {1}" + (OwnerParticle(ownerNeeded)) + " 되면 레벨 {2}", (float)settings.ExperiencePerLevel, (float)ownerNeeded, (float)(worker.Level + 1));
                else if (worker.Evolved) progress.SetText("진화 · 승리 {0}", worker.Wins);
                else if (worker.Level < HabitatWorkerRules.MaxLevel(settings))
                    progress.SetText("경험 {0}/{1} · 진화까지 승리 {2}/{3}", worker.Experience, settings.ExperiencePerLevel, worker.Wins, settings.EvolveWins);
                else progress.SetText("진화까지 승리 {0}/{1}", (float)worker.Wins, (float)settings.EvolveWins);
                if (HabitatWorkerRules.CanLevelUp(settings, world.State, worker)) levelButton.Label.SetText("레벨 · {0}", HabitatWorkerRules.LevelUpCost(settings, worker));
                else if (ownerCapped) levelButton.Label.SetText("주인 {0} 필요", ownerNeeded);
                else levelButton.Label.SetText("최고");
            }

            int rest = HabitatWorkerRules.IsResting(worker) ? Mathf.CeilToInt(worker.RestRemaining) : 0;
            int statusKey = (facility == null ? 0 : facility.Id + 1) * 1000 + rest;
            if (statusKey != _shownStatusKey)
            {
                _shownStatusKey = statusKey;
                // 쉬는 동안은 붙어 있어도 일하지 않는다(K1-4). 있는 곳은 시설 이름만 적는다. 굴 이름은 시설 종류와 겹치고
                // 쉼이 붙으면 글 칸을 넘었다(2026-12-14 사용자 "굴 이름 빼기", 목업 6의 "버섯 굴 버섯밭"에서 바꿈).
                string place = facility == null ? "시설 없음" : HabitatNodeNames.FacilityName(facility.Kind);
                if (rest > 0) status.SetText(place + " · 쉼 {0}초", rest);
                else status.SetText(facility == null ? place + " · 일하지 않음" : place);
            }

            bool canLevel = HabitatWorkerRules.CanLevelUp(settings, world.State, worker) && _controller.CanAfford(HabitatWorkerRules.LevelUpCost(settings, worker));
            int affordable = canLevel ? 1 : 0;
            if (affordable == _shownAffordable) return;

            _shownAffordable = affordable;
            levelButton.SetInteractable(canLevel);
        }

        private void OnDestroy()
        {
            if (moveButton != null) moveButton.Button.onClick.RemoveListener(BeginMove);
            if (levelButton != null) levelButton.Button.onClick.RemoveListener(LevelUp);
        }

        private static string OwnerParticle(int level)
        {
            int last = level % 10;
            return last == 2 || last == 4 || last == 5 || last == 9 ? "가" : "이";
        }

        private Sprite KindIcon(HabitatWorker worker)
        {
            Sprite[] icons = worker.Evolved ? evolvedIcons : kindIcons;
            int index = (int)worker.Kind;
            return icons != null && index < icons.Length ? icons[index] : null;
        }

        private void BeginMove() => _controller.BeginMoveWorker(_workerId);

        private void LevelUp() => _controller.LevelUp(_workerId);
    }
}
