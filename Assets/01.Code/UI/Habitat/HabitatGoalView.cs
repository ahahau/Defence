using Code.Habitat;
using TMPro;
using UnityEngine;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 위 막대 아래 왼쪽의 첫 성장 목표 한 줄(F1, 2026-12-09 사용자 "위 막대 아래 작은 목표 줄").
    /// 두 조건의 상태를 보이고, 다 이루면 계속 운영할 수 있다고 바꿔 쓴다. 값이 바뀔 때만 다시 쓴다.
    /// </summary>
    public sealed class HabitatGoalView : MonoBehaviour
    {
        [SerializeField] private HabitatPlayController controller;
        [SerializeField] private TMP_Text text;

        private int _shownKey = int.MinValue;

        private void Update()
        {
            HabitatWorld world = controller.World;
            int grade = world.Grade;
            bool gradeDone = HabitatGoalRules.GradeDone(world);
            bool evolveDone = HabitatGoalRules.EvolveDone(world.State);
            int key = (gradeDone ? HabitatGoalRules.TargetGrade : grade) * 2 + (evolveDone ? 1 : 0);
            if (key == _shownKey) return;

            _shownKey = key;
            if (gradeDone && evolveDone)
            {
                text.SetText("목표 완료 · 계속 운영할 수 있습니다");
                text.color = HudPalette.Gain;
                return;
            }

            string gradePart = gradeDone ? "등급 5 완료" : $"등급 5 ({grade}/{HabitatGoalRules.TargetGrade})";
            string evolvePart = evolveDone ? "첫 진화 완료" : "첫 진화 아직";
            text.SetText($"목표 · {gradePart} · {evolvePart}");
            text.color = HudPalette.TextBody;
        }
    }
}
