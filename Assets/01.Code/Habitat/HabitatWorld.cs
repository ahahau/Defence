using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 채집 던전 규칙 모델. Unity 오브젝트 없이 Tick(dt)으로 돈다(RunBattle과 같은 방식). 화면은 State를 그리기만 한다.
    /// 한 틱 순서(구현 설계 5장): 시간 → 마력 → 재생 → 손님(식별자 순) → 떠난 손님 정리 → 새 손님.
    /// 일꾼 쉼은 재생 앞에 줄어든다. 일꾼은 붙은 시설의 재생을 빠르게 하고, 전투 모험가와 대결한다(C 단계).
    /// </summary>
    public sealed class HabitatWorld
    {
        // 프레임이 끊겨도 한 번에 너무 멀리 가지 않게 나눠 돈다.
        private const float MaxStepSeconds = 0.1f;

        private readonly int[] _parents;
        // 길을 정할 때마다 새 배열을 만들지 않게 다시 쓴다(2026-12-11 할당 측정). 계산한 자리에서만 쓰고 밖으로 넘기지 않는다.
        private readonly bool[] _blocked;
        private readonly int[] _distances;
        private readonly int[] _queue;
        private readonly List<HabitatEvent> _events = new List<HabitatEvent>();
        // 틱 밖(조작 중)에 생긴 사건. 다음 틱 사건 목록 앞에 넣어 화면이 보게 한다(2026-12-10, 예전에는 다음 틱 시작에 지워졌다).
        private readonly List<HabitatEvent> _pendingEvents = new List<HabitatEvent>();
        private bool _ticking;

        public HabitatWorld(HabitatSettings settings, HabitatMap map, HabitatWorldState state)
        {
            Settings = settings;
            Map = map;
            State = state;
            _parents = new int[map.CellCount];
            _blocked = new bool[map.CellCount];
            _distances = new int[map.CellCount];
            _queue = new int[map.CellCount];
            SyncOpenNodes();
        }

        public HabitatSettings Settings { get; }
        public HabitatMap Map { get; }
        public HabitatWorldState State { get; }

        public int Grade => HabitatGradeRules.GradeFromPoints(Settings, State.GradePoints);
        public int GuestCap => HabitatGradeRules.GuestCap(Settings, Grade, State.CallLevel);

        /// <summary>마지막 <see cref="Tick"/> 동안 일어난 일. 다음 Tick이 비운다.</summary>
        public IReadOnlyList<HabitatEvent> Events => _events;

        /// <summary>Tick마다 1 오른다. 화면은 이 값이 바뀌었을 때만 <see cref="Events"/>를 읽는다(멈춘 동안 같은 일을 두 번 보이지 않게).</summary>
        public int EventsVersion { get; private set; }

        /// <summary>새 판 상태. 마력 0 · 일꾼 0, 미리 놓인 시설은 쓴 마력 0이다(7-1 · K6).</summary>
        public static HabitatWorldState CreateNewState(HabitatSettings settings, IReadOnlyList<HabitatFacilityPlacement> presets, int seed)
        {
            HabitatWorldState state = new HabitatWorldState
            {
                Seed = seed,
                NextGuestAt = settings.FirstGuestSeconds
            };

            for (int i = 0; i < presets.Count; i++)
            {
                state.Facilities.Add(new HabitatFacility
                {
                    Id = state.NextId++,
                    Kind = presets[i].Kind,
                    Cell = presets[i].Cell,
                    Stock = settings.FacilityBaseStock,
                    Spent = 0
                });
            }

            return state;
        }

        public HabitatFacility FindFacility(int id)
        {
            if (id < 0) return null;
            List<HabitatFacility> facilities = State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                if (facilities[i].Id == id) return facilities[i];
            }

            return null;
        }

        public HabitatWorker FindWorker(int id)
        {
            if (id < 0) return null;
            List<HabitatWorker> workers = State.Workers;
            for (int i = 0; i < workers.Count; i++)
            {
                if (workers[i].Id == id) return workers[i];
            }

            return null;
        }

        /// <summary>시설에서 일하는 일꾼 재생 효과 합.</summary>
        // 맞는 시설이 한 번이라도 있으면 골렘 · 꽃눈이 열린다. 시설을 치워도 닫지 않는다(2026-12-10 사용자).
        private void UpdateWorkerUnlocks()
        {
            if (State.GolemUnlocked && State.FlowerUnlocked) return;

            List<HabitatFacility> facilities = State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                if (facilities[i].Kind == HabitatFacilityKind.Ore) State.GolemUnlocked = true;
                else if (facilities[i].Kind == HabitatFacilityKind.Plant) State.FlowerUnlocked = true;
            }
        }

        public float RegenSum(HabitatFacility facility) => HabitatWorkerRules.FacilityRegenSum(Settings, State.Workers, facility);

        public HabitatGuest FindGuest(int id)
        {
            if (id < 0) return null;
            List<HabitatGuest> guests = State.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                if (guests[i].Id == id) return guests[i];
            }

            return null;
        }

        /// <summary>도전이 이 시설을 잠그고 있으면 true(C3 · C9: 이동 · 철거 · 새 일반 이용 불가).</summary>
        public bool IsChallengeLocked(int facilityId)
        {
            HabitatChallenge challenge = State.Challenge;
            return challenge != null && challenge.LocksFacility && challenge.FacilityId == facilityId;
        }

        /// <summary>
        /// 도전을 시작한다(최종 버튼, C11). 조건은 부르는 쪽이 이미 확인했다. 입구에서 대상까지 길이 없으면 아무것도 바꾸지 않고 false.
        /// 성립하면 결제 · 도전자 · 잠금 · 기존 예약 재선택을 한 번에 한다(C7). 이용 중인 손님은 그대로 둔다(C1).
        /// </summary>
        public bool TryStartChallenge(HabitatFacility facility, int stage, int lap, int cost)
        {
            int start = Map.ToIndex(Map.Entry);
            List<int> path = PathToFacility(start, facility);
            if (path == null) return false;

            HabitatChallenge challenge = State.Challenge;
            State.Mana -= cost;
            challenge.Phase = HabitatChallengePhase.Walking;
            challenge.Stage = stage;
            challenge.Lap = System.Math.Max(1, lap);
            challenge.Cleared = 0;
            challenge.Visited.Clear();
            challenge.FacilityId = facility.Id;
            challenge.Paid = cost;
            challenge.WorkersWon = false;
            challenge.JudgedPower = 0;
            challenge.ShowRemaining = 0f;
            int strength = HabitatChallengeRules.Strength(Settings, stage);
            challenge.Guest = new HabitatGuest
            {
                Id = State.NextId++,
                Purpose = HabitatGuestPurpose.Fight,
                Phase = HabitatGuestPhase.Walking,
                TargetFacilityId = facility.Id,
                Strength = strength,
                MaxHealth = HabitatChallengeRules.MaxHealth(Settings, stage),
                Health = HabitatChallengeRules.MaxHealth(Settings, stage)
            };
            SetPath(challenge.Guest, path);
            RerouteGuestsFrom(facility.Id);
            return true;
        }

        // 도전이 잠근 시설로 오거나 기다리던 손님은 다른 시설을 고른다(C7).
        private void RerouteGuestsFrom(int facilityId)
        {
            List<HabitatGuest> guests = State.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                HabitatGuest guest = guests[i];
                if (guest.TargetFacilityId != facilityId) continue;
                if (guest.Phase == HabitatGuestPhase.Walking || guest.Phase == HabitatGuestPhase.Waiting) ChooseTarget(guest);
            }
        }

        /// <summary>
        /// 용사 회차 중간(2026-12-10 사용자): 이긴 자리에서 걸어서 가장 가까운, 활동 일꾼이 있고 이번 회차에 아직 이기지 않은 시설로 간다.
        /// 갈 시설이 없으면 결과 전 진행 오류로 보고 낸 마력을 돌려준다(C5).
        /// </summary>
        private void MoveToNextFacility(HabitatChallenge challenge)
        {
            HabitatGuest challenger = challenge.Guest;
            int start = challenger.CurrentCellIndex >= 0 ? challenger.CurrentCellIndex : Map.ToIndex(Map.Entry);
            int[] distances = FindDistances(start);
            HabitatFacility next = HabitatChallengeRules.NextFacility(this, distances, challenge.Visited, out int bestCell);
            if (next == null)
            {
                AbortChallenge();
                return;
            }

            challenge.FacilityId = next.Id;
            challenge.Phase = HabitatChallengePhase.Walking;
            challenger.Phase = HabitatGuestPhase.Walking;
            challenger.TargetFacilityId = next.Id;
            SetPath(challenger, HabitatGridRules.BuildPath(_parents, start, bestCell));
            RerouteGuestsFrom(next.Id);
        }

        /// <summary>손님이 지금 쓰는 중인 시설이면 true(T3: 옮기기 · 강화 · 치우기 불가).</summary>
        public bool IsInUse(HabitatFacility facility)
        {
            HabitatGuest holder = FindGuest(facility.HolderGuestId);
            return holder != null && holder.Phase == HabitatGuestPhase.Using;
        }

        /// <summary>판 상태의 열린 노드를 지도에 맞춘다. 비어 있으면 지도의 시작 노드로 채운다(R5).</summary>
        public void SyncOpenNodes()
        {
            if (State.OpenNodes == null) State.OpenNodes = new List<int>();
            if (State.OpenNodes.Count == 0)
            {
                IReadOnlyList<int> start = Map.StartOpenNodes;
                for (int i = 0; i < start.Count; i++) State.OpenNodes.Add(start[i]);
            }

            for (int node = 0; node < Map.NodeCount; node++) Map.SetNodeOpen(node, State.OpenNodes.Contains(node));
        }

        /// <summary>게임 시간을 dt(배속을 곱한 초)만큼 진행한다.</summary>
        public void Tick(float deltaSeconds)
        {
            _events.Clear();
            _events.AddRange(_pendingEvents);
            _pendingEvents.Clear();
            EventsVersion++;
            _ticking = true;
            try
            {
                UpdateWorkerUnlocks();
                float remaining = deltaSeconds;
                while (remaining > 0f)
                {
                    float step = remaining > MaxStepSeconds ? MaxStepSeconds : remaining;
                    Step(step);
                    remaining -= step;
                }
            }
            finally
            {
                _ticking = false;
            }
        }

        private void AddEvent(HabitatEvent item)
        {
            if (_ticking) _events.Add(item);
            else _pendingEvents.Add(item);
        }

        /// <summary>
        /// 시설을 놓거나 옮기거나 치운 뒤 손님 길을 다시 잡는다. 걷는 손님은 갈 시설을 다시 고르고(E6 제안),
        /// changedFacilityId 시설을 기다리던 손님은 다시 걸어간다(기다린 시간은 이어서 셈, E10 제안).
        /// </summary>
        public void RefreshGuestRoutes(int changedFacilityId)
        {
            List<HabitatGuest> guests = State.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                HabitatGuest guest = guests[i];
                switch (guest.Phase)
                {
                    case HabitatGuestPhase.Walking:
                        ChooseTarget(guest);
                        break;
                    case HabitatGuestPhase.Waiting:
                        if (guest.TargetFacilityId == changedFacilityId || FindFacility(guest.TargetFacilityId) == null) ChooseTarget(guest);
                        break;
                    case HabitatGuestPhase.Leaving:
                        RouteToExit(guest);
                        break;
                }
            }

            RefreshChallengeRoute();
        }

        // 시설이 놓이거나 치워져 길이 바뀌면 도전자 길도 다시 잡는다. 결과 전 길이 끊기면 환급 중단(C5), 귀환 길이 없으면 그 자리 퇴장(10-2).
        private void RefreshChallengeRoute()
        {
            HabitatChallenge challenge = State.Challenge;
            if (challenge == null) return;

            HabitatGuest challenger = challenge.Guest;
            if (challenge.Phase == HabitatChallengePhase.Walking)
            {
                HabitatFacility facility = FindFacility(challenge.FacilityId);
                List<int> path = facility == null ? null : PathToFacility(challenger.CurrentCellIndex, facility);
                if (path == null)
                {
                    AbortChallenge();
                    return;
                }

                SetPath(challenger, path);
            }
            else if (challenge.Phase == HabitatChallengePhase.Returning)
            {
                RouteToExit(challenger);
                if (challenger.Phase == HabitatGuestPhase.Gone) EndChallenge();
            }
        }

        // 출발 칸에서 시설 작업 칸까지 길. 없으면 null.
        private List<int> PathToFacility(int start, HabitatFacility facility)
        {
            if (start < 0) start = Map.ToIndex(Map.Entry);
            int[] distances = FindDistances(start);
            int cell = HabitatGridRules.FindWorkCell(Map, distances, facility.Cell);
            if (cell < 0) return null;
            return HabitatGridRules.BuildPath(_parents, start, cell);
        }

        private void UpdateChallenge(float dt)
        {
            HabitatChallenge challenge = State.Challenge;
            if (challenge == null || !challenge.IsActive) return;

            HabitatGuest challenger = challenge.Guest;
            switch (challenge.Phase)
            {
                case HabitatChallengePhase.Walking:
                    if (FindFacility(challenge.FacilityId) == null)
                    {
                        AbortChallenge();
                        return;
                    }

                    Advance(challenger, dt);
                    if (!challenger.IsAtPathEnd) return;
                    challenge.Phase = HabitatChallengePhase.WaitingTurn;
                    challenger.Phase = HabitatGuestPhase.Waiting;
                    goto case HabitatChallengePhase.WaitingTurn;
                case HabitatChallengePhase.WaitingTurn:
                    HabitatFacility facility = FindFacility(challenge.FacilityId);
                    if (facility == null)
                    {
                        AbortChallenge();
                        return;
                    }

                    // 이미 쓰는 손님은 마치게 하고 그다음 차례다(C1).
                    if (IsInUse(facility)) return;
                    JudgeChallenge(challenge, facility);
                    return;
                case HabitatChallengePhase.Showing:
                    challenge.ShowRemaining -= dt;
                    if (challenge.ShowRemaining > 0f) return;

                    // 용사 회차 중간이면 다음 시설로 간다.
                    if (challenge.HasNextFacility)
                    {
                        MoveToNextFacility(challenge);
                        return;
                    }

                    // 결과 표시가 끝나면 시설 잠금을 풀고 귀환한다(C9 · C10).
                    challenge.Phase = HabitatChallengePhase.Returning;
                    challenger.Phase = HabitatGuestPhase.Leaving;
                    RouteToExit(challenger);
                    if (challenger.Phase == HabitatGuestPhase.Gone) EndChallenge();
                    return;
                case HabitatChallengePhase.Returning:
                    Advance(challenger, dt);
                    if (challenger.IsAtPathEnd) EndChallenge();
                    return;
            }
        }

        /// <summary>
        /// 도전자 차례의 판정과 한 번 정산(C4 · C6). 활동 일꾼이 없으면 자동 패배.
        /// 이기면 단계 마력 · 점수, 싸운 일꾼 모두 경험치 10 · 1승(일반 승리 3점은 없다). 지면 가장 약한 일꾼이 쉰다. 어느 쪽이든 공통 대기를 시작한다.
        /// </summary>
        private void JudgeChallenge(HabitatChallenge challenge, HabitatFacility facility)
        {
            HabitatGuest challenger = challenge.Guest;
            int power = HabitatDuelRules.FacilityPower(Settings, State.Workers, facility);
            bool won = false;
            if (power > 0)
            {
                double coin = HabitatRandom.Value(State.Seed, HabitatRandomStream.DuelCoin, challenger.Id, facility.Id);
                won = HabitatDuelRules.WorkersWin(power, challenger.Strength, coin);
            }

            challenge.JudgedPower = power;
            challenge.WorkersWon = won;
            challenger.LastDuelPower = power;
            challenger.LastDuelWorkersWon = won;
            State.DuelsFought++;
            if (won)
            {
                RewardWorkers(facility);
                challenge.Cleared++;
                challenge.Visited.Add(facility.Id);
                // 용사 회차 중간 승리는 일꾼 보상만 주고 다음 시설로 간다. 정산 · 대기는 회차 끝에 한 번이다.
                if (challenge.Cleared < challenge.Lap)
                {
                    AddEvent(new HabitatEvent(HabitatEventKind.ChallengeStepWon, facility.Cell, challenge.Cleared));
                    challenge.Phase = HabitatChallengePhase.Showing;
                    challenge.ShowRemaining = Settings.DuelShowSeconds;
                    challenger.Phase = HabitatGuestPhase.Dueling;
                    return;
                }

                State.Mana += HabitatChallengeRules.RewardMana(Settings, challenge.Stage, challenge.Lap);
                State.GradePoints += HabitatChallengeRules.Points(Settings, challenge.Stage, challenge.Lap);
                int ownerBefore = HabitatOwnerRules.Level(Settings, State);
                State.ChallengeWinMask |= 1 << (challenge.Stage - 1);
                if (challenge.Stage == HabitatChallengeRules.FinalStage) State.HeroLapsWon = System.Math.Max(HabitatChallengeRules.HeroLapsWon(State), challenge.Lap);
                AddEvent(new HabitatEvent(HabitatEventKind.ChallengeWon, facility.Cell, challenge.Stage));
                int ownerAfter = HabitatOwnerRules.Level(Settings, State);
                if (ownerAfter > ownerBefore)
                {
                    AddEvent(new HabitatEvent(HabitatEventKind.OwnerLevelUp, facility.Cell, ownerAfter));
                    for (int i = 0; i < State.Workers.Count; i++) SpendBankedExperience(State.Workers[i]);
                }
            }
            else
            {
                HabitatWorker weakest = power > 0 ? HabitatDuelRules.Weakest(Settings, State.Workers, facility) : null;
                if (weakest != null && weakest.RestRemaining < Settings.LoseRestSeconds) weakest.RestRemaining = Settings.LoseRestSeconds;
                AddEvent(new HabitatEvent(HabitatEventKind.ChallengeLost, facility.Cell, challenge.Stage));
            }

            State.NextChallengeAt = State.Time + Settings.ChallengeCooldownSeconds;
            challenge.Phase = HabitatChallengePhase.Showing;
            challenge.ShowRemaining = Settings.DuelShowSeconds;
            challenger.Phase = HabitatGuestPhase.Dueling;
        }

        // 결과 전 진행 오류: 낸 마력만 돌려주고 대기 없이 끝낸다(C5).
        private void AbortChallenge()
        {
            HabitatChallenge challenge = State.Challenge;
            // 용사 회차에서 한 곳이라도 이긴 뒤 멈추면 환급 없이 패배다. 일꾼 보상만 받고 환급받는 것을 막는다(2026-12-10 사용자 "가: 환급 없이 패배").
            if (challenge.Cleared > 0)
            {
                FailLap(challenge);
                return;
            }

            HabitatFacility facility = FindFacility(challenge.FacilityId);
            State.Mana += challenge.Paid;
            AddEvent(new HabitatEvent(HabitatEventKind.ChallengeAborted, facility != null ? facility.Cell : Map.Entry, challenge.Paid));
            EndChallenge();
        }

        // 회차 중간에 다음 시설로 갈 수 없을 때: 값은 돌려주지 않고 공통 대기를 시작한 뒤 바로 귀환한다. 쉬는 일꾼은 없다(싸운 시설이 없다).
        private void FailLap(HabitatChallenge challenge)
        {
            HabitatGuest challenger = challenge.Guest;
            HabitatFacility facility = FindFacility(challenge.FacilityId);
            challenge.WorkersWon = false;
            challenge.JudgedPower = 0;
            challenger.LastDuelPower = 0;
            challenger.LastDuelWorkersWon = false;
            State.NextChallengeAt = State.Time + Settings.ChallengeCooldownSeconds;
            UnityEngine.Vector2Int cell = facility != null ? facility.Cell : challenger.CurrentCellIndex >= 0 ? Map.ToCell(challenger.CurrentCellIndex) : Map.Entry;
            AddEvent(new HabitatEvent(HabitatEventKind.ChallengeLost, cell, challenge.Stage));
            challenge.Phase = HabitatChallengePhase.Returning;
            challenger.Phase = HabitatGuestPhase.Leaving;
            RouteToExit(challenger);
            if (challenger.Phase == HabitatGuestPhase.Gone) EndChallenge();
        }

        private void EndChallenge()
        {
            HabitatChallenge challenge = State.Challenge;
            challenge.Phase = HabitatChallengePhase.None;
            challenge.FacilityId = -1;
            challenge.Paid = 0;
            challenge.Guest.Phase = HabitatGuestPhase.Gone;
        }

        // 목표는 순서대로 하나씩 마친다. 한 틱에 여러 목표를 만족하면 함께 마친다(같은 목표를 두 번 마치지 않음).
        private void UpdateGoals()
        {
            while (State.GoalsDone < HabitatChallengeRules.GoalCount && HabitatChallengeRules.GoalMet(this, State.GoalsDone + 1)) State.GoalsDone++;
        }

        private void Step(float dt)
        {
            State.Time += dt;
            State.Mana += CountEarningGuests() * Settings.ManaPerGuestSecond * (double)dt;
            UpdateRest(dt);
            UpdateRegeneration(dt);

            List<HabitatGuest> guests = State.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                UpdateGuest(guests[i], dt);
            }

            UpdateChallenge(dt);
            RemoveGoneGuests();
            TrySpawnGuest();
            UpdateGoals();
        }

        private int CountEarningGuests()
        {
            int count = 0;
            List<HabitatGuest> guests = State.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                HabitatGuestPhase phase = guests[i].Phase;
                if (phase != HabitatGuestPhase.Leaving && phase != HabitatGuestPhase.Gone) count++;
            }

            return count;
        }

        private void UpdateRest(float dt)
        {
            List<HabitatWorker> workers = State.Workers;
            for (int i = 0; i < workers.Count; i++)
            {
                HabitatWorker worker = workers[i];
                if (worker.RestRemaining <= 0f) continue;
                worker.RestRemaining -= dt;
                if (worker.RestRemaining < 0f) worker.RestRemaining = 0f;
            }
        }

        private void UpdateRegeneration(float dt)
        {
            List<HabitatFacility> facilities = State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                HabitatFacility facility = facilities[i];
                if (!HabitatFacilityRules.IsRegenerating(facility)) continue;

                // 재생 시간 = 20 ÷ (1 + 효과 합)(K1-6). 남은 기본 초를 효과만큼 빨리 줄여, 재생 도중 붙인 일꾼도 남은 시간을 줄인다.
                facility.RegenRemaining -= dt * (1f + RegenSum(facility));
                if (facility.RegenRemaining > 0f) continue;

                // 강화한 양까지 전부 다시 찬다(7-1 · K6).
                facility.RegenRemaining = 0f;
                facility.Stock = HabitatFacilityRules.MaxStock(Settings, facility);
            }
        }

        private void UpdateGuest(HabitatGuest guest, float dt)
        {
            switch (guest.Phase)
            {
                case HabitatGuestPhase.Walking:
                    UpdateWalking(guest, dt);
                    break;
                case HabitatGuestPhase.Waiting:
                    UpdateWaiting(guest, dt);
                    break;
                case HabitatGuestPhase.Using:
                    UpdateUsing(guest, dt);
                    break;
                case HabitatGuestPhase.Staying:
                    guest.StayRemaining -= dt;
                    if (guest.StayRemaining <= 0f) StartLeaving(guest);
                    break;
                case HabitatGuestPhase.Dueling:
                    guest.StayRemaining -= dt;
                    if (guest.StayRemaining > 0f) break;
                    if (guest.LeaveAfterDuel) StartLeaving(guest);
                    else ChooseTarget(guest);
                    break;
                case HabitatGuestPhase.Leaving:
                    Advance(guest, dt);
                    if (guest.IsAtPathEnd) guest.Phase = HabitatGuestPhase.Gone;
                    break;
            }
        }

        private void UpdateWalking(HabitatGuest guest, float dt)
        {
            // 기다리다 다시 걷게 된 손님은 걷는 동안에도 기다림이 줄어든다.
            if (guest.HasWaited)
            {
                guest.WaitRemaining -= dt;
                if (guest.WaitRemaining <= 0f)
                {
                    StartLeaving(guest);
                    return;
                }
            }

            Advance(guest, dt);
            if (!guest.IsAtPathEnd) return;

            if (guest.Purpose == HabitatGuestPurpose.Fight)
            {
                ResolveDuel(guest);
                return;
            }

            HabitatFacility facility = FindFacility(guest.TargetFacilityId);
            if (facility != null && CanTakeNow(guest, facility))
            {
                StartUsing(guest, facility, !guest.HasWaited);
                return;
            }

            BeginWaiting(guest);
        }

        private void UpdateWaiting(HabitatGuest guest, float dt)
        {
            guest.WaitRemaining -= dt;
            HabitatFacility facility = FindFacility(guest.TargetFacilityId);
            if (facility != null && CanTakeNow(guest, facility))
            {
                // 기다렸다가 쓰면 마력은 쌓이지만 만족하지 않는다(K7-1).
                StartUsing(guest, facility, false);
                return;
            }

            if (guest.WaitRemaining <= 0f) StartLeaving(guest);
        }

        private void UpdateUsing(HabitatGuest guest, float dt)
        {
            HabitatFacility facility = FindFacility(guest.TargetFacilityId);
            if (facility == null)
            {
                StartLeaving(guest);
                return;
            }

            guest.UseProgress += dt;
            while (guest.Phase == HabitatGuestPhase.Using && guest.UseProgress >= Settings.SecondsPerUse)
            {
                guest.UseProgress -= Settings.SecondsPerUse;
                facility.Stock--;
                guest.UsesDone++;
                if (guest.UsesDone >= Settings.UsesPerGuest || facility.Stock <= 0) FinishUsing(guest, facility);
            }
        }

        private void FinishUsing(HabitatGuest guest, HabitatFacility facility)
        {
            facility.HolderGuestId = -1;
            if (facility.Stock <= 0)
            {
                facility.Stock = 0;
                facility.RegenRemaining = Settings.BaseRegenSeconds;
            }

            guest.TargetFacilityId = -1;
            if (!guest.Satisfied)
            {
                StartLeaving(guest);
                return;
            }

            // 만족하면 점수를 받고 자리를 비운 채 근처에서 더 머문다(K7-1 · K10 · P12).
            State.SatisfiedGuests++;
            State.GradePoints += Settings.SatisfiedPoints;
            AddEvent(new HabitatEvent(HabitatEventKind.Satisfied, facility.Cell, Settings.SatisfiedPoints));
            guest.Phase = HabitatGuestPhase.Staying;
            guest.StayRemaining = Settings.SatisfiedStaySeconds;
        }

        private void StartUsing(HabitatGuest guest, HabitatFacility facility, bool satisfied)
        {
            facility.HolderGuestId = guest.Id;
            guest.TargetFacilityId = facility.Id;
            guest.Phase = HabitatGuestPhase.Using;
            guest.Satisfied = satisfied;
            guest.UsesDone = 0;
            guest.UseProgress = 0f;
        }

        private void BeginWaiting(HabitatGuest guest)
        {
            HabitatFacility facility = FindFacility(guest.TargetFacilityId);
            if (facility != null && facility.HolderGuestId == guest.Id) facility.HolderGuestId = -1;

            if (!guest.HasWaited)
            {
                guest.HasWaited = true;
                guest.WaitRemaining = Settings.WaitSeconds;
                guest.WaitStartedAt = State.Time;
            }

            guest.Phase = HabitatGuestPhase.Waiting;
        }

        private void StartLeaving(HabitatGuest guest)
        {
            HabitatRegularRules.TryJoin(Settings, State, guest);
            HabitatFacility facility = FindFacility(guest.TargetFacilityId);
            if (facility != null && facility.HolderGuestId == guest.Id) facility.HolderGuestId = -1;

            guest.TargetFacilityId = -1;
            guest.Phase = HabitatGuestPhase.Leaving;
            RouteToExit(guest);
        }

        /// <summary>남은 회분이 있고, 다른 손님이 잡지 않았고, 먼저 기다린 손님이 없으면 지금 쓸 수 있다.</summary>
        private bool CanTakeNow(HabitatGuest guest, HabitatFacility facility)
        {
            if (!HabitatFacilityRules.HasStock(facility)) return false;
            if (facility.HolderGuestId >= 0 && facility.HolderGuestId != guest.Id) return false;
            if (IsChallengeLocked(facility.Id)) return false;
            return !HasWaiterBefore(guest, facility.Id);
        }

        private bool HasWaiterBefore(HabitatGuest guest, int facilityId)
        {
            bool guestWaiting = guest.Phase == HabitatGuestPhase.Waiting;
            List<HabitatGuest> guests = State.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                HabitatGuest other = guests[i];
                if (other == guest || other.Phase != HabitatGuestPhase.Waiting || other.TargetFacilityId != facilityId) continue;
                if (!guestWaiting) return true;

                bool earlier = other.WaitStartedAt < guest.WaitStartedAt
                    || (other.WaitStartedAt == guest.WaitStartedAt && other.Id < guest.Id);
                if (earlier) return true;
            }

            return false;
        }

        /// <summary>
        /// 원하는 종류 시설 중 바로 쓸 수 있는 가장 가까운 곳을 잡는다. 없으면 가장 가까운 같은 종류로 가서 기다린다.
        /// 동률은 먼저 놓은 시설(기술 기본값).
        /// </summary>
        private void ChooseTarget(HabitatGuest guest)
        {
            HabitatFacility previous = FindFacility(guest.TargetFacilityId);
            if (previous != null && previous.HolderGuestId == guest.Id) previous.HolderGuestId = -1;

            int start = guest.CurrentCellIndex >= 0 ? guest.CurrentCellIndex : Map.ToIndex(Map.Entry);
            int[] distances = FindDistances(start);
            if (guest.Purpose == HabitatGuestPurpose.Fight)
            {
                ChooseDuelTarget(guest, start, distances);
                return;
            }

            HabitatFacilityKind kind = guest.Purpose == HabitatGuestPurpose.Mine ? HabitatFacilityKind.Ore : HabitatFacilityKind.Plant;

            HabitatFacility free = null;
            int freeCell = -1;
            int freeDistance = int.MaxValue;
            HabitatFacility any = null;
            int anyCell = -1;
            int anyDistance = int.MaxValue;
            List<HabitatFacility> facilities = State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                HabitatFacility facility = facilities[i];
                // 도전이 잡힌 시설은 새 일반 이용 후보에서 뺀다(C7).
                if (facility.Kind != kind || IsChallengeLocked(facility.Id)) continue;

                int cell = HabitatGridRules.FindWorkCell(Map, distances, facility.Cell);
                if (cell < 0) continue;

                int distance = distances[cell];
                if (distance < anyDistance)
                {
                    any = facility;
                    anyCell = cell;
                    anyDistance = distance;
                }

                bool available = HabitatFacilityRules.HasStock(facility)
                    && (facility.HolderGuestId < 0 || facility.HolderGuestId == guest.Id)
                    && !HasWaiterBefore(guest, facility.Id);
                if (available && distance < freeDistance)
                {
                    free = facility;
                    freeCell = cell;
                    freeDistance = distance;
                }
            }

            HabitatFacility target = free ?? any;
            int targetCell = free != null ? freeCell : anyCell;
            if (target == null)
            {
                // 원하는 종류 시설이 없으면 그 자리에서 기다리다 떠난다(K7-2).
                guest.TargetFacilityId = -1;
                SetPath(guest, new List<int> { start });
                BeginWaiting(guest);
                return;
            }

            if (free != null) target.HolderGuestId = guest.Id;
            guest.TargetFacilityId = target.Id;
            guest.Phase = HabitatGuestPhase.Walking;
            SetPath(guest, HabitatGridRules.BuildPath(_parents, start, targetCell));
        }

        /// <summary>
        /// 싸울 일꾼이 있는(쉬는 일꾼만 있지 않은) 가장 가까운 시설로 간다(K8-5). 이미 싸운 시설은 빼고(E11),
        /// 갈 곳이 없으면 떠난다(K8-13). 동률은 먼저 놓은 시설.
        /// </summary>
        private void ChooseDuelTarget(HabitatGuest guest, int start, int[] distances)
        {
            HabitatFacility best = null;
            int bestCell = -1;
            int bestDistance = int.MaxValue;
            List<HabitatFacility> facilities = State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                HabitatFacility facility = facilities[i];
                if (guest.FoughtFacilityIds.Contains(facility.Id) || IsChallengeLocked(facility.Id)) continue;
                if (HabitatDuelRules.FacilityPower(Settings, State.Workers, facility) <= 0) continue;

                int cell = HabitatGridRules.FindWorkCell(Map, distances, facility.Cell);
                if (cell < 0 || distances[cell] >= bestDistance) continue;

                best = facility;
                bestCell = cell;
                bestDistance = distances[cell];
            }

            if (best == null)
            {
                StartLeaving(guest);
                return;
            }

            guest.TargetFacilityId = best.Id;
            guest.Phase = HabitatGuestPhase.Walking;
            SetPath(guest, HabitatGridRules.BuildPath(_parents, start, bestCell));
        }

        /// <summary>
        /// 도착한 틱에 대결 결과를 정한다(E2). 상대가 없어졌으면 다시 고른다(E1).
        /// 일꾼이 이기면 싸운 일꾼 모두 경험치 10 · 1승(P16), 등급 3점, 모험가는 떠난다.
        /// 모험가가 이기면 가장 약한 일꾼이 20초 쉬고 모험가 체력이 일꾼 힘 합만큼 깎인다. 1/3 이하면 떠나고 아니면 다음 시설로 간다.
        /// 다 이기고 떠나도 손해는 없다(P6, 2026-12-09 사용자 "손해 없음").
        /// </summary>
        private void ResolveDuel(HabitatGuest guest)
        {
            HabitatFacility facility = FindFacility(guest.TargetFacilityId);
            int power = facility == null ? 0 : HabitatDuelRules.FacilityPower(Settings, State.Workers, facility);
            if (power <= 0)
            {
                ChooseTarget(guest);
                return;
            }

            guest.FoughtFacilityIds.Add(facility.Id);
            State.DuelsFought++;
            State.FightDuels++;
            guest.LastDuelPower = power;
            double coin = HabitatRandom.Value(State.Seed, HabitatRandomStream.DuelCoin, guest.Id, facility.Id);
            bool workersWin = HabitatDuelRules.WorkersWin(power, guest.Strength, coin);
            guest.LastDuelWorkersWon = workersWin;
            if (workersWin)
            {
                State.FightWins++;
                RewardWorkers(facility);
                State.GradePoints += Settings.DuelWinPoints;
                AddEvent(new HabitatEvent(HabitatEventKind.DuelWon, facility.Cell, Settings.DuelWinPoints));
                guest.LeaveAfterDuel = true;
            }
            else
            {
                HabitatWorker weakest = HabitatDuelRules.Weakest(Settings, State.Workers, facility);
                guest.Health -= power;
                if (guest.Health < 0) guest.Health = 0;
                guest.LeaveAfterDuel = guest.Health <= HabitatDuelRules.LeaveHealth(Settings, guest.MaxHealth);
                if (weakest != null && weakest.RestRemaining < Settings.LoseRestSeconds) weakest.RestRemaining = Settings.LoseRestSeconds;
                AddEvent(new HabitatEvent(HabitatEventKind.DuelLost, facility.Cell, 0));
            }

            guest.Phase = HabitatGuestPhase.Dueling;
            guest.StayRemaining = Settings.DuelShowSeconds;
        }

        // 싸운(쉬지 않던) 일꾼 모두 경험치와 1승(K9-3, 1승은 P16 2026-12-09 사용자 "싸운 일꾼 모두"). 레벨 5의 경험치는 버리고 승리는 계속 센다(E8).
        private void RewardWorkers(HabitatFacility facility)
        {
            List<HabitatWorker> workers = State.Workers;
            for (int i = 0; i < workers.Count; i++)
            {
                HabitatWorker worker = workers[i];
                if (worker.FacilityId != facility.Id || !HabitatWorkerRules.IsWorking(worker)) continue;
                AddExperience(worker);
                worker.Wins++;
                if (worker.Evolved || worker.Wins < Settings.EvolveWins) continue;

                worker.Evolved = true;
                AddEvent(new HabitatEvent(HabitatEventKind.Evolved, facility.Cell, worker.Number));
            }
        }

        private void AddExperience(HabitatWorker worker)
        {
            if (worker.Level >= HabitatWorkerRules.MaxLevel(Settings))
            {
                worker.Experience = 0;
                return;
            }

            worker.Experience += Settings.ExperiencePerWin;
            SpendBankedExperience(worker);
        }

        // 주인 레벨이 막는 일꾼은 한 레벨분까지 경험치를 쌓아 두고, 상한이 열리면 그것으로 오른다(2026-12-15 사용자).
        private void SpendBankedExperience(HabitatWorker worker)
        {
            int cap = HabitatOwnerRules.WorkerCap(Settings, State);
            while (worker.Experience >= Settings.ExperiencePerLevel && worker.Level < cap)
            {
                worker.Experience -= Settings.ExperiencePerLevel;
                worker.Level++;
            }

            if (worker.Level >= HabitatWorkerRules.MaxLevel(Settings)) worker.Experience = 0;
            else if (worker.Experience > Settings.ExperiencePerLevel) worker.Experience = Settings.ExperiencePerLevel;
        }

        private void RouteToExit(HabitatGuest guest)
        {
            int start = guest.CurrentCellIndex >= 0 ? guest.CurrentCellIndex : Map.ToIndex(Map.Entry);
            FindDistances(start);
            List<int> path = HabitatGridRules.BuildPath(_parents, start, Map.ToIndex(Map.Exit));

            // 시설에 막혀 귀환 칸으로 갈 길이 없으면 그 자리에서 떠난다(기술 기본값).
            if (path.Count == 0)
            {
                guest.Phase = HabitatGuestPhase.Gone;
                return;
            }

            SetPath(guest, path);
        }

        // 시설 · 장식을 막힌 칸으로 두고 start에서의 거리와 _parents를 채운다. 돌려준 배열은 다음 길 계산에서 덮인다.
        private int[] FindDistances(int start)
        {
            HabitatGridRules.FillBlocked(Map, State.Facilities, State.Decorations, _blocked);
            HabitatGridRules.FillDistances(Map, _blocked, start, _distances, _queue, _parents);
            return _distances;
        }

        private static void SetPath(HabitatGuest guest, List<int> path)
        {
            guest.Path = path;
            guest.PathStep = 0;
            guest.StepProgress = 0f;
        }

        private void Advance(HabitatGuest guest, float dt)
        {
            if (guest.IsAtPathEnd)
            {
                guest.StepProgress = 0f;
                return;
            }

            // 사다리 한 걸음은 LadderSeconds가 걸린다(R7). 걸음마다 빠르기가 달라 남은 시간을 넘겨 가며 센다.
            float time = dt;
            while (time > 0f && guest.PathStep < guest.Path.Count - 1)
            {
                float rate = IsLadderStep(guest.Path[guest.PathStep], guest.Path[guest.PathStep + 1])
                    ? 1f / System.Math.Max(0.01f, Settings.LadderSeconds)
                    : Settings.WalkTilesPerSecond;
                float need = (1f - guest.StepProgress) / rate;
                if (time < need)
                {
                    guest.StepProgress += rate * time;
                    break;
                }

                time -= need;
                guest.StepProgress = 0f;
                guest.PathStep++;
            }

            if (guest.IsAtPathEnd) guest.StepProgress = 0f;
        }

        /// <summary>두 칸 사이가 사다리 순간 이동이면 true.</summary>
        public bool IsLadderStep(int fromIndex, int toIndex) => Map.LadderPartner(fromIndex) == toIndex;

        private void RemoveGoneGuests()
        {
            List<HabitatGuest> guests = State.Guests;
            for (int i = guests.Count - 1; i >= 0; i--)
            {
                if (guests[i].Phase == HabitatGuestPhase.Gone) guests.RemoveAt(i);
            }
        }

        /// <summary>
        /// 빈자리가 있으면 30초마다 한 명(P1). 꽉 차 있으면 기다렸다가 빈자리가 난 때부터 다시 센다.
        /// 등급이 올라 상한이 늘어도 같은 규칙을 따른다(E9 제안).
        /// </summary>
        private void TrySpawnGuest()
        {
            int cap = GuestCap;
            if (State.Guests.Count >= cap) return;

            if (State.NextGuestAt < 0d)
            {
                State.NextGuestAt = State.Time + HabitatGradeRules.GuestInterval(Settings, Grade, State.CallLevel, State.NodesOpened);
                return;
            }

            if (State.Time < State.NextGuestAt) return;
            if (!TryPickPurpose(State.NextId, out HabitatGuestPurpose purpose)) return;

            HabitatGuest guest = new HabitatGuest
            {
                Id = State.NextId++,
                Purpose = purpose,
                Phase = HabitatGuestPhase.Walking,
                ArrivedAt = State.Time
            };
            // 목적을 먼저 뽑고 같은 목적의 단골이 대신 온다. 손님 목적 비율은 그대로다(케주얼 전환 17장).
            HabitatRegular regular = HabitatRegularRules.PickVisitor(Settings, State, guest.Id, purpose);
            if (regular != null)
            {
                HabitatRegularRules.Arrive(State, regular, guest);
                AddEvent(new HabitatEvent(HabitatEventKind.RegularArrived, Map.Entry, guest.Id));
            }
            if (purpose == HabitatGuestPurpose.Fight)
            {
                // 세기는 들어올 때 등급으로 정하고 바꾸지 않는다(K8-7).
                guest.Strength = HabitatDuelRules.GuestStrength(Settings, Grade);
                guest.MaxHealth = HabitatDuelRules.GuestMaxHealth(Settings, guest.Strength);
                guest.Health = guest.MaxHealth;
            }
            SetPath(guest, new List<int> { Map.ToIndex(Map.Entry) });
            State.Guests.Add(guest);
            ChooseTarget(guest);

            State.NextGuestAt = State.Guests.Count < cap ? State.Time + HabitatGradeRules.GuestInterval(Settings, Grade, State.CallLevel, State.NodesOpened) : -1d;
        }

        /// <summary>
        /// 목적 표: 광맥 하나 = 채굴 1표, 식물 하나 = 채집 1표, 일꾼이 붙은 시설 하나 = 전투 1표(K7-3).
        /// 쉬는 일꾼만 붙은 시설도 표를 낸다(붙어 있으면 센다, 기술 기본값). 시설이 없으면 손님이 오지 않는다.
        /// </summary>
        private bool TryPickPurpose(int guestId, out HabitatGuestPurpose purpose)
        {
            // 손님 유치 방침 배율은 새로 뽑는 손님에게만 쓴다(이미 들어온 손님은 그대로).
            HabitatGuestMix mix = HabitatGuestMix.Of(Settings, State);
            purpose = HabitatGuestPurpose.Mine;
            double total = mix.Total;
            if (total <= 0d) return false;

            double roll = HabitatRandom.Value(State.Seed, HabitatRandomStream.GuestPurpose, guestId) * total;
            purpose = roll < mix.Ore ? HabitatGuestPurpose.Mine : roll < mix.Ore + mix.Plant ? HabitatGuestPurpose.Gather : HabitatGuestPurpose.Fight;
            return true;
        }
    }
}
