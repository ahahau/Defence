using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 값 판 아래 목표 줄(목표 사슬 6장, 2026-12-10 목업 "이 배치로 시작"). 첫 줄은 목표 번호와 등급, 둘째 줄은 진화 · 도전 승리 조건이다.
    /// 다 마치면 계속 운영할 수 있다고 바꿔 쓴다. 값이 바뀔 때만 다시 쓴다.
    /// </summary>
    public sealed class HabitatGoalView : MonoBehaviour
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private TMP_Text text;

        private int _shownKey = int.MinValue;

        private void Update()
        {
            HabitatWorld world = controller.World;
            HabitatWorldState state = world.State;
            int goal = state.GoalsDone + 1;
            int grade = world.Grade;
            int evolved = HabitatChallengeRules.CountEvolved(state);
            int key = ((goal * 64 + Mathf.Min(grade, 63)) * 8 + Mathf.Min(evolved, 7)) * 32 + state.ChallengeWinMask;
            if (key == _shownKey) return;

            _shownKey = key;
            if (goal > HabitatChallengeRules.GoalCount)
            {
                text.SetText($"<color=#{Hex(HudPalette.HabitatGold)}>목표 5/5 완료</color> · 계속 운영 가능\n도전은 계속 반복할 수 있습니다");
                return;
            }

            int needGrade = HabitatChallengeRules.GoalGrade(goal);
            string first = $"<color=#{Hex(HudPalette.HabitatGold)}>목표 {goal}/{HabitatChallengeRules.GoalCount}</color> · 등급 {needGrade} {Count(Mathf.Min(grade, needGrade), needGrade)}";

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

        // 다 채운 조건은 숫자를 민트색으로 칠한다(글꼴에 체크 표시가 있는지 확인하지 않았다).
        private static string Count(int have, int need) => have >= need ? $"<color=#{Hex(HudPalette.HabitatMint)}>({have}/{need})</color>" : $"({have}/{need})";

        private static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);
    }
}
