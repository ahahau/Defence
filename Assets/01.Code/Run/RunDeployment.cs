using System;

namespace Code.Run
{
    /// <summary>전투 전 부하 자리와 마력. 방에 놓기만 하며 시간이나 전투 상태를 바꾸지 않는다.</summary>
    public class RunDeployment
    {
        private readonly RunEncounterSO _encounter;
        private RunPlacement[] _roster;
        private int[] _rooms;
        private readonly int[] _mana;
        // 마지막으로 불러온 배치의 용량. 불러온 적이 없으면 -1이다(기본 마력에서 늘어난 용량을 셀 때 쓴다).
        private int _loadedCapacity = -1;

        public RunDeployment(RunEncounterSO encounter)
        {
            _encounter = encounter ?? throw new ArgumentNullException(nameof(encounter));
            Capacity = encounter.Settings.StartingManaCapacity;
            _roster = encounter.Minions;
            _rooms = new int[_roster.Length];
            _mana = new int[encounter.GridLayout.Length];
            for (int i = 0; i < _rooms.Length; i++) _rooms[i] = _roster[i].Room;
        }

        public RunEncounterSO Encounter => _encounter;
        public int MinionCount => _rooms.Length;
        public int RoomCount => _mana.Length;
        public int Capacity { get; internal set; }
        public int ManaInUse
        {
            get
            {
                int total = 0;
                for (int i = 0; i < _mana.Length; i++) total += _mana[i];
                return total;
            }
        }

        /// <summary>이번 런의 부하 목록. 시연 런은 새 부하·강화한 변형으로 에셋 목록과 다를 수 있다.</summary>
        internal RunPlacement[] Roster => _roster;

        public RunPlacement MinionAt(int minion) => _roster[minion];
        public int RoomOf(int minion) => _rooms[minion];
        public int ManaAt(int room) => _mana[room];

        /// <summary>부하 목록을 바꾼다. 있던 부하의 자리는 두고, 새로 생긴 부하는 목록의 시작 방에 둔다.</summary>
        internal void SetRoster(RunPlacement[] roster)
        {
            if (roster == null || roster == _roster) return;
            int[] rooms = new int[roster.Length];
            for (int i = 0; i < rooms.Length; i++) rooms[i] = i < _rooms.Length ? _rooms[i] : roster[i].Room;
            _roster = roster;
            _rooms = rooms;
            EnforceRoomLimit();
        }

        // 방 정원을 넘은 부하를 같은 층의 빈자리로 옮긴다. 뒤 번호(새로 들어온 부하)부터 옮겨 앞 부하의 자리는 그대로 둔다.
        private void EnforceRoomLimit()
        {
            if (RoomLimit <= 0) return;
            for (int i = _rooms.Length - 1; i >= 0; i--)
            {
                if (CountIn(_rooms[i], i) < RoomLimit) continue;
                for (int room = 0; room < _mana.Length; room++)
                    if (_encounter.GridLayout[room].Floor == _encounter.GridLayout[_rooms[i]].Floor && CountIn(room, i) < RoomLimit)
                    {
                        _rooms[i] = room;
                        break;
                    }
            }
        }

        /// <summary>방 하나에 둘 수 있는 부하 수(<see cref="RunBattleSettings.MinionsPerRoom"/>). 0이면 제한 없음.</summary>
        public int RoomLimit => _encounter.Settings.MinionsPerRoom;

        /// <summary>이 부하를 그 방에 놓을 자리가 있는가. 이미 그 방에 있으면 참이다.</summary>
        public bool HasRoomFor(int minion, int room) => RoomLimit <= 0 || CountIn(room, minion) < RoomLimit;

        /// <summary>
        /// 방마다 <see cref="RoomLimit"/>명까지 둘 수 있다. 준비 중에는 다른 층의 방에도 놓는다(2026-12-01 사용자 결정 "준비에도 층 탭").
        /// 전투 중에는 놓인 층에 머문다.
        /// </summary>
        public bool Place(int minion, int room)
        {
            if (minion < 0 || minion >= _rooms.Length || room < 0 || room >= _mana.Length) return false;
            if (!HasRoomFor(minion, room)) return false;
            _rooms[minion] = room;
            return true;
        }

        private int CountIn(int room, int except)
        {
            int count = 0;
            for (int i = 0; i < _rooms.Length; i++)
                if (i != except && _rooms[i] == room) count++;
            return count;
        }

        public int MaxMana(int room) => _encounter.GridLayout[room].Kind switch
        {
            RunRoomKind.Trap => 2,
            RunRoomKind.HealingSpring or RunRoomKind.DoorControl => 1,
            RunRoomKind.MagicBarrier => RunBattleSettings.BarrierMaxMana,
            _ => 0,
        };

        /// <summary>
        /// 켜진 마력이 하나도 없으면 함정 방 → 치유 샘 → 문 제어실 순으로 용량만큼 채운다(2026-11-25 사용자 결정 "기본 마력 켜 두기").
        /// 사람 플레이 기록에서 준비 3초 만에 마력 없이 시작한 런이 있었고, 마력 없이는 런 48판 0승이다(함정 2·샘 1은 48승).
        /// FTL처럼 처음부터 전력이 나뉘어 있고, 준비 화면에서 바꿀 수 있다.
        /// 직전 배치를 불러왔는데 그때보다 용량이 늘었으면(원정 승리 등) 늘어난 만큼만 같은 순서로 빈 칸에 넣는다
        /// (2026-11-25 사용자 결정 "늘어난 만큼만 채움"). 플레이어가 일부러 비워 둔 마력은 그대로 둔다.
        /// </summary>
        internal void ApplyDefaultMana()
        {
            int budget = ManaInUse == 0 ? Capacity
                : _loadedCapacity >= 0 ? Math.Min(Capacity - _loadedCapacity, Capacity - ManaInUse) : 0;
            // 늘어난 용량은 한 번만 채운다. 다시 불려도 플레이어가 비워 둔 칸을 채우지 않는다.
            _loadedCapacity = Capacity;
            foreach (RunRoomKind kind in new[] { RunRoomKind.Trap, RunRoomKind.HealingSpring, RunRoomKind.DoorControl })
                for (int room = 0; room < _mana.Length && budget > 0; room++)
                {
                    if (_encounter.GridLayout[room].Kind != kind) continue;
                    int current = _mana[room];
                    for (int amount = Math.Min(MaxMana(room), current + budget); amount > current; amount--)
                        if (SetMana(room, amount))
                        {
                            budget -= amount - current;
                            break;
                        }
                }
        }

        public bool SetMana(int room, int amount)
        {
            if (room < 0 || room >= _mana.Length || amount < 0 || amount > MaxMana(room)) return false;
            if (ManaInUse - _mana[room] + amount > Capacity) return false;
            _mana[room] = amount;
            return true;
        }

        public RunDeployment Copy()
        {
            RunDeployment copy = new(_encounter);
            copy.Capacity = Capacity;
            copy.SetRoster(_roster);
            copy.Load(this);
            return copy;
        }

        /// <summary>동일한 구성의 배치만 복원한다. 복사하므로 이후 조작이 기억한 배치를 바꾸지 않는다.
        /// 부하 수가 다르면(새 부하를 들인 뒤) 겹치는 앞쪽만 옮긴다.</summary>
        public bool Load(RunDeployment other)
        {
            if (other == null || other._encounter != _encounter) return false;
            Array.Copy(other._rooms, _rooms, Math.Min(_rooms.Length, other._rooms.Length));
            Array.Copy(other._mana, _mana, _mana.Length);
            _loadedCapacity = other.Capacity;
            // 부하 수가 달라 앞쪽만 옮기면 새 부하가 있는 방이 정원을 넘을 수 있다.
            EnforceRoomLimit();
            return true;
        }
    }
}
