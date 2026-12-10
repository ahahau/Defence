using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 진행 중인 도전 하나(C2: 전체에서 하나). 도전자는 일반 손님 목록에 넣지 않아 상한 · 체류 마력에 섞이지 않는다(C8).
    /// 결과와 정산은 판정 때 한 번 정해지고, 저장 · 복원으로 다시 하지 않는다(C12).
    /// </summary>
    [Serializable]
    public sealed class HabitatChallenge
    {
        [field: SerializeField] public HabitatChallengePhase Phase { get; set; }

        /// <summary>1 ~ 4단계.</summary>
        [field: SerializeField] public int Stage { get; set; }

        [field: SerializeField] public int FacilityId { get; set; } = -1;

        /// <summary>실제로 낸 마력. 오류 중단 때 이만큼 돌려준다(C5).</summary>
        [field: SerializeField] public int Paid { get; set; }

        /// <summary>판정 결과: 일꾼이 이겼는가.</summary>
        [field: SerializeField] public bool WorkersWon { get; set; }

        /// <summary>판정 때 활동 일꾼 힘 합. 0이면 일꾼 없음 패배(C4).</summary>
        [field: SerializeField] public int JudgedPower { get; set; }

        /// <summary>결과를 보이는 남은 초.</summary>
        [field: SerializeField] public float ShowRemaining { get; set; }

        /// <summary>도전자. 길 · 그림은 일반 손님과 같은 방식이다.</summary>
        [field: SerializeField] public HabitatGuest Guest { get; set; } = new HabitatGuest();

        public bool IsActive => Phase != HabitatChallengePhase.None;

        /// <summary>대상 시설 이동 · 철거와 새 일반 이용을 막는 동안(C9: 결과 표시가 끝나면 풀린다).</summary>
        public bool LocksFacility => Phase == HabitatChallengePhase.Walking || Phase == HabitatChallengePhase.WaitingTurn || Phase == HabitatChallengePhase.Showing;
    }
}
