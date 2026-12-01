namespace Code.Run
{
    /// <summary>튜토리얼에서 해 볼 조작(2026-11-25 사용자 결정 "A 단계별 연습").</summary>
    public enum RunTutorialStep
    {
        PowerTrap,
        StartBattle,
        Pause,
        SendToVault,
        Resume,
        FireTrap,
        Done,
    }

    /// <summary>
    /// 튜토리얼 한 판의 진행. 본편 첫 판 안내 기록(<c>RunCoachMemory</c>)과 따로 두고, 다시 연습하면 새로 만든다.
    /// 안내보다 먼저 해도 인정한다(2026-11-25 사용자 승인 안). 판정은 전투 상태에서만 읽는다.
    /// </summary>
    public sealed class RunTutorialProgress
    {
        /// <summary>도적이 들어오기 몇 초 전부터 멈춤 안내를 보이나. 첫 도적은 15초에 들어온다.</summary>
        public const float PauseHintSeconds = 10f;
        public const float FirstThiefSeconds = 15f;
        public const float ThiefGapSeconds = 15f;
        public const int ThiefCount = 2;

        private readonly bool[] _done = new bool[(int)RunTutorialStep.Done];

        public bool IsDone(RunTutorialStep step) => step == RunTutorialStep.Done || _done[(int)step];

        /// <summary>아직 하지 않은 첫 조작.</summary>
        public RunTutorialStep Current
        {
            get
            {
                for (int i = 0; i < _done.Length; i++) if (!_done[i]) return (RunTutorialStep)i;
                return RunTutorialStep.Done;
            }
        }

        /// <summary>매 프레임 전투 상태를 보고 해 본 조작을 표시한다.</summary>
        public void Observe(RunBattle battle, bool preparing, bool paused, int trapRoom, int vaultRoom)
        {
            if (battle == null) return;
            if (trapRoom >= 0 && battle.Rooms[trapRoom].Mana > 0) Mark(RunTutorialStep.PowerTrap);
            if (preparing) return;
            Mark(RunTutorialStep.StartBattle);
            if (paused) Mark(RunTutorialStep.Pause);
            else if (IsDone(RunTutorialStep.Pause)) Mark(RunTutorialStep.Resume);
            if (vaultRoom >= 0)
                foreach (RunCombatant minion in battle.Combatants)
                    if (minion.Side == RunSide.Minion && minion.IsOnField
                        && ((minion.HasMoveOrder && minion.MoveTarget == vaultRoom) || battle.RoomOf(minion) == vaultRoom))
                        Mark(RunTutorialStep.SendToVault);
            if (battle.TrapActivations > 0) Mark(RunTutorialStep.FireTrap);
        }

        /// <summary>
        /// 결과가 열린 진행에서 마지막으로 읽는다. 예약한 함정이 재개와 함께 마지막 도적을 잡으면
        /// 안내 갱신 전에 결과가 열려 그 재개·발동이 빠졌다(2026-12-01 사용자 결정 "튜토리얼 틈 고치기").
        /// </summary>
        public void ObserveFinish(RunBattle battle)
        {
            if (battle == null) return;
            if (IsDone(RunTutorialStep.Pause)) Mark(RunTutorialStep.Resume);
            if (battle.TrapActivations > 0) Mark(RunTutorialStep.FireTrap);
        }

        private void Mark(RunTutorialStep step) => _done[(int)step] = true;
    }
}
