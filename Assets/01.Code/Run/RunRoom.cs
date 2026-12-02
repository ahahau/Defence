namespace Code.Run
{
    /// <summary>
    /// 실시간 전투 한 판 동안의 방 상태. 값은 `RunBattle`만 바꾼다.
    /// 층 안의 행·열과 방 내부 길이를 가진다.
    /// </summary>
    public class RunRoom
    {
        public RunRoom(int index, RunRoomLayout layout, float length, int durability, int maxMana)
        {
            Index = index;
            Kind = layout.Kind;
            Floor = layout.Floor;
            Row = layout.Row;
            Column = layout.Column;
            TrapAffinity = layout.TrapAffinity;
            Length = length;
            MaxDurability = HasSystemFor(Kind) ? durability : 0;
            Durability = MaxDurability;
            MaxMana = maxMana;
        }

        public int Index { get; }
        public RunRoomKind Kind { get; }

        /// <summary>층 번호(0이 1층). 행과는 별개이며 층 사이 길은 아직 없다.</summary>
        public int Floor { get; }

        public int Row { get; }
        public int Column { get; }
        public RunAffinity TrapAffinity { get; }
        public float Center => Length * 0.5f;
        public float Length { get; }

        /// <summary>내구가 있어 고장 날 수 있는 방 시스템인가. 입구·심장·금고·계단방은 아니다.</summary>
        public bool HasSystem => MaxDurability > 0;

        public float Durability { get; private set; }
        public int MaxDurability { get; }

        /// <summary>내구가 0이 되면 고장 나고, 가득 찰 때까지 고쳐야 다시 작동한다.</summary>
        public bool IsBroken { get; private set; }

        public bool IsDamaged => HasSystem && Durability < MaxDurability;

        public int Mana { get; private set; }
        public int MaxMana { get; }

        // ── 방 레벨(2026-12-02 사용자 결정: 정비에서 금화로 올림, 최대 3) ──

        public const int MaxLevel = 3;

        /// <summary>방 레벨(1~3). 내구가 있는 방만 올린다. 레벨 하나당 효과는 방 종류마다 하나다(<see cref="RunBattle"/>).</summary>
        public int Level { get; private set; } = 1;

        /// <summary>1레벨보다 높은 만큼(효과 계산용).</summary>
        public int LevelBonus => Level - 1;

        internal void SetLevel(int level) => Level = System.Math.Clamp(level, 1, MaxLevel);

        /// <summary>마력을 넣어야 작동하는 방인가. 굴 감옥처럼 마력 칸이 없는 시설 방은 "꺼짐"으로 보지 않는다(2026-12-02).</summary>
        public bool UsesMana => MaxMana > 0;

        /// <summary>함정이 다시 터질 때까지 남은 초.</summary>
        public float TrapCooldown { get; private set; }

        internal float SpringTimer { get; set; }

        public static bool HasSystemFor(RunRoomKind kind) =>
            kind != RunRoomKind.Entrance && kind != RunRoomKind.Heart && kind != RunRoomKind.Vault && kind != RunRoomKind.Stairs;

        internal void SetMana(int amount) => Mana = amount;

        internal void SetInitialCondition(float durability, bool broken)
        {
            Durability = durability;
            IsBroken = broken;
        }

        internal void Damage(int amount)
        {
            if (!HasSystem || amount <= 0) return;
            Durability = System.Math.Max(0f, Durability - amount);
            if (Durability <= 0f)
                IsBroken = true;
        }

        internal void RepairBy(float amount)
        {
            if (!HasSystem || amount <= 0f) return;
            Durability = System.Math.Min(MaxDurability, Durability + amount);
            if (Durability >= MaxDurability)
                IsBroken = false;
        }

        internal void SetTrapCooldown(float seconds) => TrapCooldown = System.Math.Max(0f, seconds);

        /// <summary>함정이 다 찬 뒤 더 모은 초. 단계 계산에 쓰고 발동하면 0으로 돌아간다.</summary>
        public float TrapStoredSeconds { get; private set; }

        internal void SetTrapStored(float seconds) => TrapStoredSeconds = System.Math.Max(0f, seconds);

        // ── 마법 방벽(2026-12-01 사용자 결정, DungeonFtlMagicBarrierDesign.md "첫 구현 규칙") ──

        /// <summary>지금 막을 수 있는 횟수. 마력 칸 수를 넘지 않는다. 전력이 끊겨도 보존된다.</summary>
        public int BarrierCharges { get; private set; }

        /// <summary>다음 빈 칸이 차기까지 지난 초.</summary>
        public float BarrierProgress { get; private set; }

        /// <summary>마지막으로 칸을 쓴 공격 번호. 같은 공격이 방 안 다른 부하를 맞혀도 칸을 더 쓰지 않는다.</summary>
        internal int BarrierAttack { get; private set; } = -1;

        /// <summary>이 전투에서 방벽이 막은 피격 수(화면·기록용).</summary>
        public int BarrierBlocks { get; private set; }

        internal void FillBarrier()
        {
            BarrierCharges = Mana;
            BarrierProgress = 0f;
        }

        /// <summary>마력을 뺀 만큼 넘친 충전을 버리고, 전력이 통하는 동안 빈 칸을 하나씩 채운다.</summary>
        internal void TickBarrier(float dt, bool powered, float rechargeSeconds)
        {
            if (BarrierCharges > Mana) BarrierCharges = Mana;
            if (BarrierCharges >= Mana)
            {
                BarrierProgress = 0f;
                return;
            }
            if (!powered) return;
            BarrierProgress += dt;
            if (BarrierProgress < rechargeSeconds) return;
            BarrierProgress -= rechargeSeconds;
            BarrierCharges++;
            if (BarrierCharges >= Mana) BarrierProgress = 0f;
        }

        /// <summary>이 공격을 막는가. 이미 이 공격에 칸을 썼으면 더 쓰지 않고 막는다.</summary>
        internal bool TryBlock(int attack)
        {
            if (attack >= 0 && attack == BarrierAttack)
            {
                BarrierBlocks++;
                return true;
            }
            if (BarrierCharges <= 0) return false;
            BarrierCharges--;
            BarrierAttack = attack;
            BarrierBlocks++;
            return true;
        }
    }
}
