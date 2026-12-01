using System;
using UnityEngine;

namespace Code.Run
{
    /// <summary>
    /// 다른 층의 두 방을 잇는 층간 복도(2026-12-01 사용자 결정 "층간 복도 한 곳").
    /// 위층 방의 남쪽 끝에서 아래층 방의 북쪽 끝으로 내려간다. 문은 없다.
    /// </summary>
    [Serializable]
    public struct RunFloorLink
    {
        [field: SerializeField, Min(0)] public int UpperRoom { get; private set; }
        [field: SerializeField, Min(0)] public int LowerRoom { get; private set; }

        public RunFloorLink(int upperRoom, int lowerRoom)
        {
            UpperRoom = upperRoom;
            LowerRoom = lowerRoom;
        }
    }
}
