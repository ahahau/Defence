using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>야영지 일꾼 목록의 한 줄: 이름 · 레벨 · 진화, 있는 곳(노드 · 시설) · 쉼, 힘 · 재생 · 경험치 · 승리, 옮기기 · 레벨 올리기 버튼. 값이 바뀔 때만 다시 쓴다.</summary>
    public sealed class HabitatWorkerRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField, Tooltip("줄 왼쪽 슬라임 아이콘(돌벽 스킨). 진화하면 푸른 슬라임. 비어 있으면 쓰지 않는다.")] private UnityEngine.UI.Image icon;
        [SerializeField] private Sprite normalIcon;
        [SerializeField] private Sprite evolvedIcon;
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
            int key = ((worker.Level * 100 + worker.Experience) * 1000 + worker.Wins) * 2 + (worker.Evolved ? 1 : 0);
            if (key != _shownKey)
            {
                _shownKey = key;
                if (icon != null) icon.sprite = worker.Evolved ? evolvedIcon : normalIcon;
                if (worker.Evolved) title.SetText("일꾼 {0} · 레벨 {1} · 진화", (float)worker.Number, (float)worker.Level);
                else title.SetText("일꾼 {0} · 레벨 {1}", (float)worker.Number, (float)worker.Level);
                int strength = HabitatWorkerRules.Strength(settings, worker);
                int percent = Mathf.RoundToInt(HabitatWorkerRules.RegenEffect(settings, worker) * 100f);
                // 경험치는 다음 레벨까지의 진척(E12), 승리는 진화까지 센다. 레벨 5면 경험치는 적지 않는다(E8).
                stats.SetText("힘 {0} · 재생 +{1}%", (float)strength, (float)percent);
                if (worker.Evolved) progress.SetText("승리 {0}", worker.Wins);
                else if (HabitatWorkerRules.CanLevelUp(settings, worker))
                    progress.SetText("경험 {0}/{1} · 진화까지 승리 {2}/{3}", worker.Experience, settings.ExperiencePerLevel, worker.Wins, settings.EvolveWins);
                else progress.SetText("진화까지 승리 {0}/{1}", (float)worker.Wins, (float)settings.EvolveWins);
                if (HabitatWorkerRules.CanLevelUp(settings, worker)) levelButton.Label.SetText("레벨 · {0}", HabitatWorkerRules.LevelUpCost(settings, worker));
                else levelButton.Label.SetText("최고");
            }

            HabitatFacility facility = world.FindFacility(worker.FacilityId);
            int rest = HabitatWorkerRules.IsResting(worker) ? Mathf.CeilToInt(worker.RestRemaining) : 0;
            int statusKey = (facility == null ? 0 : facility.Id + 1) * 1000 + rest;
            if (statusKey != _shownStatusKey)
            {
                _shownStatusKey = statusKey;
                // 쉬는 동안은 붙어 있어도 일하지 않는다(K1-4). 있는 곳은 "버섯 굴 버섯밭"처럼 노드 · 시설로 적는다(목업 6).
                string place = facility == null ? "시설 없음" : HabitatNodeNames.Name(world.Map, world.Map.NodeOf(facility.Cell)) + " " + HabitatNodeNames.FacilityName(facility.Kind);
                if (rest > 0) status.SetText(place + " · 쉼 {0}초", rest);
                else status.SetText(facility == null ? place + " · 일하지 않음" : place);
            }

            bool canLevel = HabitatWorkerRules.CanLevelUp(settings, worker) && _controller.CanAfford(HabitatWorkerRules.LevelUpCost(settings, worker));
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

        private void BeginMove() => _controller.BeginMoveWorker(_workerId);

        private void LevelUp() => _controller.LevelUp(_workerId);
    }
}
