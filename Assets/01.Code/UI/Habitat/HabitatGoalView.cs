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
        private HabitatGradePace _pace;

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
            if (key == _shownKey && wait == _shownWait) return;

            _shownKey = key;
            _shownWait = wait;
            string head = $"<color=#{Hex(HudPalette.HabitatGold)}>목표 {goal}/{HabitatChallengeRules.GoalCount}";
            string waitPart = wait < 0 ? string.Empty : wait > MaxWaitMinutes ? $" · 약 {MaxWaitMinutes}분+" : $" · 약 {wait}분";
            string first = $"{head}</color> · 등급 {needGrade} {Count(Mathf.Min(grade, needGrade), needGrade)}{waitPart}";

            // 목표 8은 둘째 줄에 용사 승리와 최대 강화 시설을 쓴다.
            if (goal == HabitatChallengeRules.GoalCount)
            {
                bool finalWon = HabitatChallengeRules.HasWon(state, HabitatChallengeRules.FinalStage);
                int needUpgraded = HabitatChallengeRules.GoalMaxUpgraded(goal);
                text.SetText($"{first}\n용사 {Count(finalWon ? 1 : 0, 1)} · 최대 강화 {Count(Mathf.Min(upgraded, needUpgraded), needUpgraded)}");
                return;
            }

            // 목표 6 · 7은 조건 하나와 도전 승리를 한 줄에 담는다. 칸에 여유를 두려고 "도전"을 뺀다(2026-12-14 사용자 "둘 다 줄이기").
            int stageWin = HabitatChallengeRules.GoalStageWin(goal);
            string stagePart = $"{stageWin}단계 {Count(HabitatChallengeRules.HasWon(state, stageWin) ? 1 : 0, 1)}";
            if (HabitatChallengeRules.GoalNeedsEvolvedKinds(goal))
            {
                text.SetText($"{first}\n진화 골렘·꽃눈 {Count(kinds, 2)} · {stagePart}");
                return;
            }

            if (HabitatChallengeRules.GoalNeedsAllNodes(goal))
            {
                int allNodes = world.Map.NodeCount;
                text.SetText($"{first}\n노드 {Count(Mathf.Min(nodes, allNodes), allNodes)} · {stagePart}");
                return;
            }

            string second = "";
            int needEvolved = HabitatChallengeRules.GoalEvolved(goal);
            if (needEvolved > 0) second = $"진화 일꾼 {Count(Mathf.Min(evolved, needEvolved), needEvolved)}";
            int stage = HabitatChallengeRules.GoalStageWin(goal);
            if (stage > 0)
            {
                bool won = HabitatChallengeRules.HasWon(state, stage);
                string part = $"도전 {stage}단계 승리 {Count(won ? 1 : 0, 1)}";
                // 목표 3은 두 조건을 한 줄에 담으려고 짧게 쓴다.
                second = second.Length == 0 ? part : $"진화 {Count(Mathf.Min(evolved, needEvolved), needEvolved)} · 도전 {stage}단계 {Count(won ? 1 : 0, 1)}";
            }

            text.SetText($"{first}\n{second}");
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

        // 다 채운 조건은 숫자를 민트색으로 칠한다(글꼴에 체크 표시가 있는지 확인하지 않았다).
        private static string Count(int have, int need) => have >= need ? $"<color=#{Hex(HudPalette.HabitatMint)}>({have}/{need})</color>" : $"({have}/{need})";

        private static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);
    }
}
