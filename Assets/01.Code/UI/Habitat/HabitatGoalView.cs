using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 값 판 아래 목표 줄(목표 사슬 6장, 2026-12-10 목업 "이 배치로 시작"). 첫 줄은 목표 번호와 등급, 둘째 줄은 진화 · 도전 승리 조건이다.
    /// 다 마치면 용사 최고 회차와 다음 회차 조건(일꾼 있는 시설 수)을 쓴다. 값이 바뀔 때만 다시 쓴다.
    /// 등급을 기다리는 동안 첫 줄 끝에 "· 약 n분"을 붙인다(2026-12-15 사용자 W2, 목업 habitat-grade-wait-20261215, 케주얼 전환 20장).
    /// </summary>
    public sealed class HabitatGoalView : MonoBehaviour
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private TMP_Text text;

        private const int MaxWaitMinutes = 99;

        private int _shownKey = int.MinValue;
        private int _shownWait = int.MinValue;
        private int _shownAction = int.MinValue;
        private int _shownExtra = int.MinValue;
        private HabitatGradePace _pace;

        /// <summary>안내 중 같은 카드에 함께 표시할 현재 목표.</summary>
        public string Summary => text != null ? text.text : string.Empty;

        private void Update()
        {
            HabitatWorld world = controller.World;
            HabitatWorldState state = world.State;
            int goal = state.GoalsDone + 1;
            int grade = world.Grade;
            int evolved = HabitatChallengeRules.CountEvolved(state);
            int kinds = HabitatChallengeRules.CountEvolvedKinds(state);
            int nodes = HabitatChallengeRules.CountOpenNodes(world);
            int upgraded = HabitatChallengeRules.CountMaxUpgraded(world);
            int action = goal <= HabitatChallengeRules.GoalCount ? HabitatChallengeRules.CountGoalAction(world, HabitatChallengeRules.GoalAction(goal)) : 0;
            int extra = goal <= HabitatChallengeRules.GoalCount ? HabitatChallengeRules.CountGoalAction(world, HabitatChallengeRules.GoalExtraAction(goal)) : 0;
            _pace ??= new HabitatGradePace();
            _pace.Record(state.Time, state.GradePoints);
            // 목표를 다 마친 뒤에는 용사 회차와 일꾼 있는 시설 수만 본다(음수 열쇠로 앞 목표와 겹치지 않게).
            if (goal > HabitatChallengeRules.GoalCount)
            {
                ShowLaps(world);
                return;
            }

            int key = ((((goal * 64 + Mathf.Min(grade, 63)) * 8 + Mathf.Min(evolved, 7)) * 3 + kinds) * 16 + Mathf.Min(nodes, 15)) * 4 + Mathf.Min(upgraded, 3);
            key = key * 128 + state.ChallengeWinMask;
            int needGrade = HabitatChallengeRules.GoalGrade(goal);
            int wait = WaitMinutes(world, grade, needGrade);
            if (key == _shownKey && wait == _shownWait && action == _shownAction && extra == _shownExtra) return;

            _shownKey = key;
            _shownWait = wait;
            _shownAction = action;
            _shownExtra = extra;
            string head = $"<color=#{Hex(HudPalette.HabitatGold)}>목표 {goal}/{HabitatChallengeRules.GoalCount}";
            string waitPart = wait < 0 ? string.Empty : wait > MaxWaitMinutes ? $" · 약 {MaxWaitMinutes}분+" : $" · 약 {wait}분";
            string first = $"{head}</color> · 등급 {needGrade} {Count(Mathf.Min(grade, needGrade), needGrade)}{waitPart}";

            int needAction = HabitatChallengeRules.GoalActionNeed(goal);
            string actionCount = Count(Mathf.Min(action, needAction), needAction);

            // 목표 8은 둘째 줄에 용사 승리 · 최대 강화 시설 · 장식 종류를 쓴다. 한 줄(폭 414)에 들도록 "최대 강화"를 "강화 끝"으로 줄였다(에디터 410).
            if (goal == HabitatChallengeRules.GoalCount)
            {
                bool finalWon = HabitatChallengeRules.HasWon(state, HabitatChallengeRules.FinalStage);
                int needUpgraded = HabitatChallengeRules.GoalMaxUpgraded(goal);
                text.SetText($"{first}\n용사{Count(finalWon ? 1 : 0, 1)} · 강화 끝{Count(Mathf.Min(upgraded, needUpgraded), needUpgraded)} · {ActionName(HabitatChallengeRules.GoalAction(goal))}{actionCount}");
                return;
            }

            // 목표 2 ~ 7은 행동 조건이 하나 더 붙는다(케주얼 전환 22장). 셋이 한 줄(폭 414)에 들도록 짧은 이름을 쓰고(2026-12-15 사용자 "짧은 이름으로 한 줄"),
            // 조건이 셋인 줄은 괄호 앞 띄어쓰기도 뺀다("부름 (19/19)"까지 넣으면 422로 넘친다).
            // 목표 4 · 5는 부르기가 하나 더 붙어 "도전"을 빼고 단계만 쓴다(넣으면 442 · 490으로 넘친다).
            int stageWin = HabitatChallengeRules.GoalStageWin(goal);
            int needEvolved = HabitatChallengeRules.GoalEvolved(goal);
            int needExtra = HabitatChallengeRules.GoalExtraActionNeed(goal);
            bool three = needAction > 0 && (needExtra > 0 || needEvolved > 0 || HabitatChallengeRules.GoalNeedsEvolvedKinds(goal) || HabitatChallengeRules.GoalNeedsAllNodes(goal));
            string gap = three ? string.Empty : " ";
            string stagePart = $"{stageWin}단계{gap}{Count(HabitatChallengeRules.HasWon(state, stageWin) ? 1 : 0, 1)}";
            string actionPart = needAction > 0 ? $" · {ActionName(HabitatChallengeRules.GoalAction(goal))}{gap}{actionCount}" : string.Empty;
            if (needExtra > 0) actionPart += $" · {ActionName(HabitatChallengeRules.GoalExtraAction(goal))}{Count(Mathf.Min(extra, needExtra), needExtra)}";
            string second;
            if (HabitatChallengeRules.GoalNeedsEvolvedKinds(goal)) second = $"진화종{gap}{Count(kinds, 2)} · {stagePart}";
            else if (HabitatChallengeRules.GoalNeedsAllNodes(goal))
            {
                int allNodes = world.Map.NodeCount;
                second = $"노드{gap}{Count(Mathf.Min(nodes, allNodes), allNodes)} · {stagePart}";
            }
            else
            {
                string evolvedPart = Count(Mathf.Min(evolved, needEvolved), needEvolved);
                if (stageWin == 0) second = $"진화 일꾼 {evolvedPart}";
                else if (needEvolved > 0) second = $"진화{gap}{evolvedPart} · {stagePart}";
                else if (needExtra > 0) second = stagePart;
                else second = $"도전 {stagePart}";
            }

            text.SetText($"{first}\n{second}{actionPart}");
        }

        // 목표 8 뒤(2026-12-10 사용자 "다음 회차 조건 세기"). 다음 회차는 일꾼 있는 시설이 회차 수만큼 있어야 부를 수 있다.
        private void ShowLaps(HabitatWorld world)
        {
            int won = HabitatChallengeRules.HeroLapsWon(world.State);
            int next = HabitatChallengeRules.NextLap(world.State, HabitatChallengeRules.FinalStage);
            int working = HabitatChallengeRules.CountWorkingFacilities(world);
            int key = -1 - (won * 1024 + Mathf.Min(working, next));
            if (key == _shownKey) return;

            _shownKey = key;
            int goals = HabitatChallengeRules.GoalCount;
            // 상한에 닿으면 같은 회차를 다시 부른다(2026-12-15 사용자 "② 횟수 없이", 목업 habitat-hero-lap-cap-goal-20261215).
            string nextPart = HabitatChallengeRules.IsHeroLapCapped(world.State) ? $"{next}회차(최고) 다시" : $"다음 {next}회차";
            text.SetText($"<color=#{Hex(HudPalette.HabitatGold)}>목표 {goals}/{goals} 완료</color> · 용사 {won}회차 승리\n{nextPart} · 일꾼 시설 {Count(Mathf.Min(working, next), next)}");
        }

        // 목표 등급까지 남은 점수를 최근 5분 점수 속도와 지금 배속으로 나눈 실제 분. 채웠거나 잴 수 없으면 -1.
        private int WaitMinutes(HabitatWorld world, int grade, int needGrade)
        {
            if (grade >= needGrade) return -1;
            int remaining = HabitatGradeRules.PointsToReach(world.Settings, needGrade) - world.State.GradePoints;
            if (!_pace.TryMinutes(remaining, controller.Director.Speed, out int minutes)) return -1;
            return Mathf.Min(minutes, MaxWaitMinutes + 1);
        }

        private static string ActionName(HabitatGoalAction action) => action switch
        {
            HabitatGoalAction.DecorationKinds => "장식종",
            HabitatGoalAction.CallLevel => "부름",
            HabitatGoalAction.Upgrades => "강화",
            HabitatGoalAction.RegularReturns => "재방문",
            _ => string.Empty
        };

        // 다 채운 조건은 숫자를 민트색으로 칠한다(글꼴에 체크 표시가 있는지 확인하지 않았다).
        private static string Count(int have, int need) => have >= need ? $"<color=#{Hex(HudPalette.HabitatMint)}>({have}/{need})</color>" : $"({have}/{need})";

        private static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);
    }
}
