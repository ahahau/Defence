using System;
using System.Collections.Generic;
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

        /// <summary>1 ~ 7단계(7 = 용사).</summary>
        [field: SerializeField] public int Stage { get; set; }

        /// <summary>용사 회차. 이 수만큼 시설을 차례로 이겨야 한다(2026-12-10 사용자 "용사 뒤 끝없는 도전"). 다른 단계와 첫 용사는 1.</summary>
        [field: SerializeField] public int Lap { get; set; } = 1;

        /// <summary>이번 회차에서 이긴 시설 수.</summary>
        [field: SerializeField] public int Cleared { get; set; }

        /// <summary>이번 회차에서 이미 이긴 시설. 다시 찾아가지 않는다.</summary>
        [field: SerializeField] public List<int> Visited { get; set; } = new List<int>();

        /// <summary>이긴 시설 뒤 다음 시설로 가야 하는가(회차 중간).</summary>
        public bool HasNextFacility => WorkersWon && Cleared < Lap;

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
