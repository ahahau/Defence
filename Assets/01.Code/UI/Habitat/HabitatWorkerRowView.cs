using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>일꾼 목록의 한 줄: 이름 · 레벨 · 진화, 힘 · 재생 효과 · 경험치 · 승리, 있는 곳 · 쉼, 붙이기 · 레벨 올리기 버튼. 값이 바뀔 때만 다시 쓴다.</summary>
    public sealed class HabitatWorkerRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text stats;
        [SerializeField] private TMP_Text status;
        [SerializeField] private TMP_Text progress;
        [SerializeField] private UiFrameButton assignButton;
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
            assignButton.Button.onClick.AddListener(BeginAssign);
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
                if (HabitatWorkerRules.CanLevelUp(settings, worker)) levelButton.Label.SetText("레벨 올리기 · {0}", HabitatWorkerRules.LevelUpCost(settings, worker));
                else levelButton.Label.SetText("최고 레벨");
            }

            HabitatFacility facility = world.FindFacility(worker.FacilityId);
            int rest = HabitatWorkerRules.IsResting(worker) ? Mathf.CeilToInt(worker.RestRemaining) : 0;
            int place = facility == null ? 0 : facility.Kind == HabitatFacilityKind.Ore ? 1 : 2;
            int statusKey = place * 1000 + rest;
            if (statusKey != _shownStatusKey)
            {
                _shownStatusKey = statusKey;
                // 쉬는 동안은 붙어 있어도 일하지 않는다(K1-4).
                string kind = place == 1 ? "수정 광맥" : "버섯밭";
                if (place == 0) status.SetText(rest > 0 ? "시설 없음 · 쉼 {0}초" : "시설 없음 · 일하지 않음", rest);
                else if (rest > 0) status.SetText(kind + "에 붙음 · 쉼 {0}초", rest);
                else status.SetText(kind + "에서 일함");
            }

            bool canLevel = HabitatWorkerRules.CanLevelUp(settings, worker) && _controller.CanAfford(HabitatWorkerRules.LevelUpCost(settings, worker));
            int affordable = canLevel ? 1 : 0;
            if (affordable == _shownAffordable) return;

            _shownAffordable = affordable;
            levelButton.SetInteractable(canLevel);
        }

        private void OnDestroy()
        {
            if (assignButton != null) assignButton.Button.onClick.RemoveListener(BeginAssign);
            if (levelButton != null) levelButton.Button.onClick.RemoveListener(LevelUp);
        }

        private void BeginAssign() => _controller.BeginAssign(_workerId);

        private void LevelUp() => _controller.LevelUp(_workerId);
    }
}
