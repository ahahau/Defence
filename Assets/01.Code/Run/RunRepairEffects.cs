using System.Collections.Generic;

namespace Code.Run
{
    /// <summary>
    /// 정비에서 고장 난 방을 고치면 다시 마력이 흐르게 되는 방을 센다(2026-11-25 사용자 목업 승인 "정비 상세에 효과").
    /// 마력은 심장에서 고장 나지 않은 방을 따라 흐른다(<see cref="RunNavigation.Connected"/>와 같은 규칙).
    /// </summary>
    public static class RunRepairEffects
    {
        /// <param name="broken">지금 고장 난 방(정비 시점의 이월 상태).</param>
        /// <param name="room">고칠 방.</param>
        /// <param name="result">지금은 끊겼다가 고치면 이어지는, 마력을 넣을 수 있는 다른 방. 비우고 채운다.</param>
        public static void ReconnectedBy(RunBattle battle, bool[] broken, int room, List<int> result)
        {
            result.Clear();
            if (battle == null || broken == null || room < 0 || room >= broken.Length) return;
            bool[] before = Reach(battle, broken, -1);
            bool[] after = Reach(battle, broken, room);
            for (int i = 0; i < broken.Length; i++)
            {
                if (i == room || before[i] || !after[i] || broken[i]) continue;
                RunRoomKind kind = battle.Rooms[i].Kind;
                if (kind is RunRoomKind.Trap or RunRoomKind.HealingSpring or RunRoomKind.DoorControl) result.Add(i);
            }
        }

        // 심장에서 고장 나지 않은 방을 따라 닿는 방. fixedRoom은 고쳤다고 본다.
        private static bool[] Reach(RunBattle battle, bool[] broken, int fixedRoom)
        {
            bool[] reached = new bool[broken.Length];
            var queue = new Queue<int>();
            reached[battle.HeartRoom] = true;
            queue.Enqueue(battle.HeartRoom);
            while (queue.Count > 0)
            {
                int current = queue.Dequeue();
                foreach (RunLink link in battle.Links)
                {
                    int next = link.From == current ? link.To : link.To == current ? link.From : -1;
                    if (next < 0 || reached[next] || (broken[next] && next != fixedRoom)) continue;
                    reached[next] = true;
                    queue.Enqueue(next);
                }
            }
            return reached;
        }
    }
}
