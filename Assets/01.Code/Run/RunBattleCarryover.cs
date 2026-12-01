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

        internal RunBattleCarryover(RunBattle battle)
        {
            HeartHealth = battle.HeartHealth;
            Gold = battle.VaultGold;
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
            for (int i = 0; i < to.Length; i++)
            {
                bool same = i < from.Length && i < RoomDurability.Length && from[i].Kind == to[i].Kind;
                durability[i] = same ? RoomDurability[i] : fullDurability;
                broken[i] = same && RoomBroken[i];
            }
            RoomDurability = durability;
            RoomBroken = broken;
        }

        internal void ApplyTo(RunBattle battle)
        {
            battle.SetInitialResources(HeartHealth, Gold);
            foreach (RunCombatant actor in battle.Combatants)
                if (actor.Side == RunSide.Minion) actor.SetInitialHealth(MinionHealth[actor.Id]);
            for (int i = 0; i < RoomDurability.Length; i++)
                battle.Rooms[i].SetInitialCondition(RoomDurability[i], RoomBroken[i]);
        }
    }
}
