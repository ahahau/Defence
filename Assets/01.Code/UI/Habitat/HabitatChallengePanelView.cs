using System.Collections.Generic;
using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 시설 패널의 "시설 / 도전 대결" 탭과 도전 영역(목표 사슬 6장 · C11, 2026-12-10 목업 "이 배치로 시작").
    /// 단계를 고르고 양쪽 힘 · 보상을 비교한 뒤 최종 버튼에서만 결제한다. 단계 고르기 · 탭 · 닫기는 결제나 취소가 아니다.
    /// 진행 중 도전과 공통 대기는 어느 시설을 열어도 같은 값으로 보인다.
    /// </summary>
    public sealed class HabitatChallengePanelView : MonoBehaviour
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private GameObject facilityTab;
        [SerializeField] private GameObject challengeTab;
        [SerializeField] private UiFrameButton facilityTabButton;
        [SerializeField] private UiFrameButton challengeTabButton;
        [SerializeField, Tooltip("1 ~ 7단계 버튼. 순서가 단계이고 마지막이 용사다.")] private UiFrameButton[] stageButtons;
        [SerializeField] private TMP_Text ourPower;
        [SerializeField] private TMP_Text enemyPower;
        [SerializeField] private TMP_Text rule;
        [SerializeField] private TMP_Text reward;
        [SerializeField] private UiFrameButton callButton;
        [SerializeField] private TMP_Text status;

        private bool _showChallenge;
        private int _stage = 1;
        private int _shownFacilityId = int.MinValue;
        private int _shownTabKey = int.MinValue;
        private int _shownKey = int.MinValue;
        private int[] _shownStageKeys;

        private void OnEnable()
        {
            EnsureRuntimeState();
            facilityTabButton.Button.onClick.AddListener(ShowFacility);
            challengeTabButton.Button.onClick.AddListener(ShowChallenge);
            callButton.Button.onClick.AddListener(Call);
            for (int i = 0; i < stageButtons.Length; i++)
            {
                int stage = i + 1;
                stageButtons[i].Button.onClick.AddListener(() => SelectStage(stage));
            }
        }

        private void OnDisable()
        {
            if (facilityTabButton != null) facilityTabButton.Button.onClick.RemoveListener(ShowFacility);
            if (challengeTabButton != null) challengeTabButton.Button.onClick.RemoveListener(ShowChallenge);
            if (callButton != null) callButton.Button.onClick.RemoveListener(Call);
            if (stageButtons == null) return;
            for (int i = 0; i < stageButtons.Length; i++)
            {
                if (stageButtons[i] != null) stageButtons[i].Button.onClick.RemoveAllListeners();
            }
        }

        private void Update()
        {
            HabitatFacility facility = controller.SelectedFacility;
            if (facility == null)
            {
                _shownFacilityId = int.MinValue;
                return;
            }

            HabitatWorld world = controller.World;
            if (facility.Id != _shownFacilityId)
            {
                // 다른 시설을 열면 시설 탭부터 보이고, 진행 중 도전이 있으면 그 단계, 아니면 열린 가장 높은 단계를 고른다.
                _shownFacilityId = facility.Id;
                _showChallenge = false;
                HabitatChallenge challenge = world.State.Challenge;
                _stage = challenge.IsActive ? challenge.Stage : Mathf.Clamp(world.State.GoalsDone, 1, HabitatChallengeRules.StageCount);
                _shownKey = int.MinValue;
            }

            RefreshTabs();
            if (!_showChallenge) return;

            RefreshStages(world);
            if (_stage == HabitatChallengeRules.FinalStage && !world.State.Challenge.IsActive
                && HabitatChallengeRules.NextLap(world.State, _stage) > 1) controller.RequestRoutePreview();
            Refresh(world, facility);
        }

        private void ShowFacility()
        {
            _showChallenge = false;
        }

        private void ShowChallenge()
        {
            _showChallenge = true;
            _shownKey = int.MinValue;
        }

        private void SelectStage(int stage)
        {
            _stage = stage;
            _shownKey = int.MinValue;
        }

        private void Call()
        {
            controller.CallChallengeSelected(_stage);
            _shownKey = int.MinValue;
        }

        private void RefreshTabs()
        {
            int key = _showChallenge ? 1 : 0;
            if (key == _shownTabKey) return;

            _shownTabKey = key;
            facilityTab.SetActive(!_showChallenge);
            challengeTab.SetActive(_showChallenge);
            facilityTabButton.SetSelected(!_showChallenge);
            challengeTabButton.SetSelected(_showChallenge);
        }

        // 단계 버튼: 이긴 단계는 "승리", 열린 단계는 값, 잠긴 단계는 여는 목표.
        private void RefreshStages(HabitatWorld world)
        {
            HabitatWorldState state = world.State;
            for (int i = 0; i < stageButtons.Length; i++)
            {
                int stage = i + 1;
                bool unlocked = HabitatChallengeRules.IsUnlocked(state, stage);
                // 용사는 이겨도 다음 회차가 열려 있다(2026-12-10 사용자 "다음 회차만").
                int lap = HabitatChallengeRules.NextLap(state, stage);
                bool won = HabitatChallengeRules.HasWon(state, stage) && stage != HabitatChallengeRules.FinalStage;
                int key = ((unlocked ? 1 : 0) | (won ? 2 : 0) | (stage == _stage ? 4 : 0)) + lap * 8;
                if (key == _shownStageKeys[i]) continue;

                _shownStageKeys[i] = key;
                string sub = won ? "승리" : unlocked ? HabitatNumberText.Group(HabitatChallengeRules.Cost(world.Settings, stage, lap)) : $"목표 {stage}";
                // 단계 버튼은 좁아서 용사 2회차부터 "n회차"만 적는다(마지막 버튼이 용사다).
                // 세 자리 회차는 "100회차"가 단추 칸을 넘어 "회"만 쓴다(2026-12-14 사용자). 회차 상한(MaxHeroLap 30) 때문에 지금은 나오지 않고, 상한을 100 이상으로 올리면 다시 쓰인다.
                string name = stage == HabitatChallengeRules.FinalStage && lap > 1 ? (lap >= 100 ? $"{lap}회" : $"{lap}회차") : HabitatNodeNames.ChallengeName(stage);
                stageButtons[i].SetLabel($"{name}\n{sub}");
                stageButtons[i].SetSelected(stage == _stage);
                stageButtons[i].SetLabelColor(unlocked ? HudPalette.HabitatCream : HudPalette.HabitatMist);
            }
        }

        private void Refresh(HabitatWorld world, HabitatFacility facility)
        {
            HabitatSettings settings = world.Settings;
            HabitatWorldState state = world.State;
            HabitatChallenge challenge = state.Challenge;
            int power = HabitatDuelRules.FacilityPower(settings, state.Workers, facility);
            int enemy = HabitatChallengeRules.Strength(settings, _stage);
            int lap = HabitatChallengeRules.NextLap(state, _stage);
            // 용사 n회차를 부르기 전에는 우리 힘이 길 위 가장 약한 시설 힘이다(2026-12-10 사용자 "가장 약한 곳 + 지도 번호").
            IReadOnlyList<HabitatFacility> route = controller.RoutePreview;
            int weakestAt = 0;
            bool allSame = route.Count > 1;
            for (int i = 0; i < route.Count; i++)
            {
                int routePower = HabitatDuelRules.FacilityPower(settings, state.Workers, route[i]);
                if (i > 0 && routePower != power) allSame = false;
                if (weakestAt != 0 && routePower >= power) continue;
                power = routePower;
                weakestAt = i + 1;
            }
            int cost = HabitatChallengeRules.Cost(settings, _stage, lap);
            int mana = (int)System.Math.Floor(state.Mana);
            int cooldown = Mathf.CeilToInt(HabitatChallengeRules.CooldownLeft(state));
            HabitatChallengeAvailability availability = HabitatChallengeRules.Check(world, facility, _stage);
            int manaKey = availability == HabitatChallengeAvailability.NotEnoughMana ? mana : -1;
            int key = ((((((int)availability * 8 + (int)challenge.Phase) * 8 + _stage) * 512 + power) * 4096 + cooldown) ^ (manaKey * 7919)) + (lap * 31 + challenge.Cleared) * 104729 + ((weakestAt * 64 + route.Count) * 2 + (allSame ? 1 : 0)) * 7;
            key = key * 8 + HabitatOwnerRules.WinsCounted(state);
            if (key == _shownKey) return;

            _shownKey = key;
            ourPower.SetText("{0}", (float)power);
            enemyPower.SetText("{0}", (float)enemy);
            enemyPower.color = enemy > power ? HudPalette.Loss : enemy == power ? HudPalette.HabitatGold : HudPalette.HabitatMint;
            // 용사 n회차는 이 시설부터 가까운 시설 n곳을 차례로 이겨야 한다.
            if (lap > 1 && route.Count > 0 && route.Count < lap) rule.SetText($"{lap}곳 중 {route.Count}곳만 갈 수 있음");
            // 길 위 시설 힘이 모두 같으면 가장 약한 곳이 따로 없다(2026-12-11 사용자 "힘이 모두 같을 때 규칙 줄").
            else if (lap > 1 && allSame) rule.SetText($"{lap}곳 차례로 · 모두 힘 {power}");
            else if (lap > 1 && weakestAt > 0) rule.SetText($"{lap}곳 차례로 · 가장 약한 곳 {weakestAt}곳째");
            else if (lap > 1) rule.SetText($"{lap}곳 차례로 · 지면 일꾼 하나 쉼");
            else rule.SetText(enemy == power ? "힘이 같아 반반 · 지면 일꾼 하나 쉼" : "같으면 반반 · 지면 일꾼 하나 쉼");
            reward.SetText($"이기면 <color=#{Hex(HudPalette.HabitatMint)}>마력 {HabitatNumberText.Group(HabitatChallengeRules.RewardMana(settings, _stage, lap))}</color> · <color=#{Hex(HudPalette.HabitatGold)}>등급 +{HabitatNumberText.Group(HabitatChallengeRules.Points(settings, _stage, lap))}점</color>\n<color=#{Hex(HudPalette.HabitatPeach)}>일꾼 경험 +{settings.ExperiencePerWin} · 승리 +1</color>{OwnerLine(settings, state, _stage)}");

            callButton.SetInteractable(availability == HabitatChallengeAvailability.Ready);
            if (challenge.IsActive) callButton.SetLabel("도전 진행 중");
            else if (availability == HabitatChallengeAvailability.Cooldown) callButton.SetLabel($"다음 도전까지 {cooldown / 60:00}:{cooldown % 60:00}");
            else callButton.SetLabel($"도전 부르기 · {HabitatNumberText.Group(cost)}");

            status.SetText(StatusText(world, challenge, availability, cost, mana, cooldown, lap));
            status.color = availability == HabitatChallengeAvailability.Ready ? HudPalette.HabitatMint
                : availability == HabitatChallengeAvailability.NotEnoughMana || availability == HabitatChallengeAvailability.NoWorkers
                  || availability == HabitatChallengeAvailability.NotEnoughFacilities ? HudPalette.Loss
                : HudPalette.HabitatGold;
        }

        // 처음 이기는 단계만 주인 레벨로 센다. 주인 레벨이 끝이면 줄을 비운다(2026-12-15 사용자 목업 "안 가").
        private static string OwnerLine(HabitatSettings settings, HabitatWorldState state, int stage)
        {
            int left = HabitatOwnerRules.WinsToNext(settings, state);
            if (left == 0 || HabitatChallengeRules.HasWon(state, stage)) return string.Empty;
            if (left > 1) return $"\n<color=#{Hex(HudPalette.HabitatGold)}>이기면 주인 레벨까지 {left - 1}승 남음</color>";
            int next = HabitatOwnerRules.Level(settings, state) + 1;
            return $"\n<color=#{Hex(HudPalette.HabitatGold)}>이기면 주인 {next} · 일꾼 최대 레벨 {HabitatOwnerRules.WorkerCap(settings, next)}</color>";
        }

        private string StatusText(HabitatWorld world, HabitatChallenge challenge, HabitatChallengeAvailability availability, int cost, int mana, int cooldown, int lap)
        {
            if (challenge.IsActive)
            {
                string name = HabitatNodeNames.ChallengeName(challenge.Stage, challenge.Lap);
                string progress = challenge.Lap > 1 ? $" ({System.Math.Min(challenge.Cleared + 1, challenge.Lap)}/{challenge.Lap})" : string.Empty;
                switch (challenge.Phase)
                {
                    case HabitatChallengePhase.Walking:
                        return $"도전자 이동 중 · {name}{progress}";
                    case HabitatChallengePhase.WaitingTurn:
                        return "손님이 이용을 마치면 대결합니다";
                    case HabitatChallengePhase.Showing:
                        if (!challenge.WorkersWon && challenge.Lap > 1 && challenge.JudgedPower > 0) return $"패배 · {challenge.Cleared + 1}/{challenge.Lap}곳째 · 일꾼 하나 쉼";
                        if (!challenge.WorkersWon) return challenge.JudgedPower > 0 ? "패배 · 가장 약한 일꾼이 쉼" : "패배 · 활동 일꾼 없음";
                        if (challenge.HasNextFacility) return $"{challenge.Cleared}/{challenge.Lap}곳 승리 · 다음 시설로 갑니다";
                        return $"승리 · 마력 +{HabitatChallengeRules.RewardMana(world.Settings, challenge.Stage, challenge.Lap)} · 등급 +{HabitatChallengeRules.Points(world.Settings, challenge.Stage, challenge.Lap)}점";
                    default:
                        return "도전자 귀환 중";
                }
            }

            switch (availability)
            {
                case HabitatChallengeAvailability.StageLocked:
                    return world.State.GoalsDone == 0 ? "첫 목표를 마치면 도전이 열립니다"
                        : $"목표 {_stage}{HabitatNodeNames.ObjectParticle(_stage)} 마치면 {HabitatNodeNames.ChallengeName(_stage)}{(_stage == HabitatChallengeRules.FinalStage ? " 도전이" : "가")} 열립니다";
                case HabitatChallengeAvailability.Cooldown:
                    return "결과 뒤 공통 대기 · 모든 시설 같음";
                case HabitatChallengeAvailability.NoWorkers:
                    return "활동 중인 일꾼이 필요합니다";
                case HabitatChallengeAvailability.NotEnoughFacilities:
                    return $"일꾼 있는 시설 {lap}곳 필요 · 지금 {HabitatChallengeRules.CountWorkingFacilities(world)}곳";
                case HabitatChallengeAvailability.NotEnoughMana:
                    return $"필요 마력 {HabitatNumberText.Group(cost)} · 지금 {HabitatNumberText.Group(mana)}";
                default:
                    return "지금 부를 수 있음 · 부르면 취소 안 됨";
            }
        }

        private void EnsureRuntimeState()
        {
            int count = stageButtons == null ? 0 : stageButtons.Length;
            if (_shownStageKeys == null || _shownStageKeys.Length != count) _shownStageKeys = new int[count];
            for (int i = 0; i < count; i++) _shownStageKeys[i] = int.MinValue;
            _shownTabKey = int.MinValue;
            _shownKey = int.MinValue;
        }

        private static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);
    }
}
