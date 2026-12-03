using System;
using UnityEngine;

namespace Code.Run
{
    /// <summary>같은 직업도 파티마다 상성을 지정한다. 원본 SO는 바꾸지 않는다.</summary>
    [Serializable]
    public struct RunIntruderEntry
    {
        [field: SerializeField] public RunCombatantSO Combatant { get; private set; }
        [field: SerializeField] public bool OverrideAffinity { get; private set; }
        [field: SerializeField] public RunAffinity Affinity { get; private set; }

        /// <summary>마지막 무리에서는 입구 대신 심장 방에 나타난다(시연 정예전, 저장하지 않는 런타임 값).</summary>
        internal bool InfiltratesHeartOnLastWave { get; private set; }

        /// <summary>
        /// 이 무리 번호(1부터)에서는 입구 대신 <see cref="InfiltrationRoomKind"/> 방에 굴을 파고 나타난다. 0이면 없다.
        /// 두 방 동시 위협용 시연 런타임 값이다(2026-12-03 사용자 결정 "굴 파기").
        /// </summary>
        internal int InfiltrationWave { get; private set; }

        internal RunRoomKind InfiltrationRoomKind { get; private set; }

        internal RunIntruderEntry WithInfiltration(int wave, RunRoomKind roomKind)
        {
            RunIntruderEntry entry = this;
            entry.InfiltrationWave = wave;
            entry.InfiltrationRoomKind = roomKind;
            return entry;
        }

        internal RunIntruderEntry WithCombatant(RunCombatantSO combatant)
        {
            RunIntruderEntry entry = this;
            entry.Combatant = combatant;
            return entry;
        }

        internal RunIntruderEntry WithHeartInfiltration(bool enabled = true)
        {
            RunIntruderEntry entry = this;
            entry.InfiltratesHeartOnLastWave = enabled;
            return entry;
        }
    }
}
