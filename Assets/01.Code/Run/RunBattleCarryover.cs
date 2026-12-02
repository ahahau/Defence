using System;

namespace Code.Run
{
    /// <summary>전투 간에 이어지는 던전 자원, 부하 체력과 방 상태.</summary>
    [Serializable]
    internal sealed class RunBattleCarryover
    {
        public int HeartHealth;
        public int Gold;
        public int[] MinionHealth;
        public float[] RoomDurability;
        public bool[] RoomBroken;

        // 굴 감옥 포로 수(2026-12-02 사용자 결정). 런 정산 때 포인트로 바뀐다. 예전 저장은 0으로 읽힌다.
        public int Prisoners;

        // 잡힌 적의 표시 이름(우리 안 그림용). 예전 저장은 비어 있고, 빈 자리는 기본 그림으로 그린다.
        public string[] PrisonerNames;

        // 방 레벨(2026-12-02 사용자 결정, 정비에서 금화로 올림). 예전 저장은 비어 있어 모두 1레벨로 읽힌다.
        public int[] RoomLevels;

        internal RunBattleCarryover(RunBattle battle)
        {
            RoomLevels = new int[battle.Rooms.Count];
            for (int i = 0; i < RoomLevels.Length; i++) RoomLevels[i] = battle.Rooms[i].Level;
            HeartHealth = battle.HeartHealth;
            Gold = battle.VaultGold;
            Prisoners = battle.Prisoners;
            PrisonerNames = new string[battle.PrisonerNames.Count];
            for (int i = 0; i < PrisonerNames.Length; i++) PrisonerNames[i] = battle.PrisonerNames[i];
            RoomDurability = new float[battle.Rooms.Count];
            RoomBroken = new bool[battle.Rooms.Count];
            for (int i = 0; i < RoomDurability.Length; i++)
            {
                RoomDurability[i] = battle.Rooms[i].Durability;
                RoomBroken[i] = battle.Rooms[i].IsBroken;
            }

            int count = 0;
            foreach (RunCombatant actor in battle.Combatants)
                if (actor.Side == RunSide.Minion) count++;
            MinionHealth = new int[count];
            foreach (RunCombatant actor in battle.Combatants)
                if (actor.Side == RunSide.Minion) MinionHealth[actor.Id] = actor.Health;
        }

        /// <summary>
        /// 구역을 넘을 때 방 상태를 새 배치로 옮긴다. 같은 번호에 같은 종류 방이 있으면 내구·고장을 그대로 두고,
        /// 나머지(새 방, 1구역 심장 자리였던 입구 방)는 성한 상태로 시작한다(2026-12-01 사용자 결정 "1층 그대로").
        /// </summary>
        internal void RemapRooms(RunRoomLayout[] from, RunRoomLayout[] to, float fullDurability)
        {
            float[] durability = new float[to.Length];
            bool[] broken = new bool[to.Length];
            int[] levels = new int[to.Length];
            for (int i = 0; i < to.Length; i++)
            {
                bool same = i < from.Length && i < RoomDurability.Length && from[i].Kind == to[i].Kind;
                durability[i] = same ? RoomDurability[i] : fullDurability;
                broken[i] = same && RoomBroken[i];
                // 같은 자리의 같은 종류 방은 레벨도 이어진다. 새 방은 1레벨이다.
                levels[i] = same && RoomLevels != null && i < RoomLevels.Length ? Math.Max(1, RoomLevels[i]) : 1;
            }
            RoomDurability = durability;
            RoomBroken = broken;
            RoomLevels = levels;
        }

        internal void ApplyTo(RunBattle battle)
        {
            battle.SetInitialResources(HeartHealth, Gold);
            battle.SetRoomLevels(RoomLevels);
            battle.SetInitialPrisoners(Prisoners, PrisonerNames);
            foreach (RunCombatant actor in battle.Combatants)
                if (actor.Side == RunSide.Minion) actor.SetInitialHealth(MinionHealth[actor.Id]);
            for (int i = 0; i < RoomDurability.Length; i++)
                battle.Rooms[i].SetInitialCondition(RoomDurability[i], RoomBroken[i]);
        }
    }
}
