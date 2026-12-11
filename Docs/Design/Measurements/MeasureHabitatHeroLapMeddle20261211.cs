using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Code.Habitat;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

// 회차 중 일꾼 빼기 봇 측정(2026-12-11). MeasureHabitatHeroLaps20261210.cs와 같은 길에, 용사 2회차 이상에서 첫 승리 뒤
// 다음 시설로 걷는 동안 회차마다 50% 확률로 그 목표 시설의 쉬지 않는 일꾼 하나를 빼고(배정 없음), 회차가 끝나면 되돌린다.
// 결투 패배와 "이긴 뒤 갈 곳 없음"(중단 패배, 판정 힘 0)을 나눠 센다.
// 용사 회차 도달 시간 측정(2026-12-10). MeasureHabitatGoalChain20261210.cs의 "맞춤 먼저" 길을 그대로 쓰고,
// 목표 8 뒤에는 맞는 일꾼 3명 팀을 하나씩 더 키우며 용사 회차를 부른다. 회차는 도전자가 실제로 걸을 길(부른 시설 → 가장 가까운
// 활동 일꾼 시설 순)을 미리 따라가 보고 앞 n곳이 모두 용사보다 셀 때만 부른다.
// 실행: unity cmd run_script --file Docs/Design/Measurements/MeasureHabitatHeroLapMeddle20261211.cs --entry MeasureHabitatHeroLapMeddle.Start
// 중단: Temp/HabitatHeroLapMeddle-20261211/STOP 파일, 또는 플레이 모드 진입.
public sealed class MeasureHabitatHeroLapMeddle
{
    [Serializable]
    public sealed class Checkpoint
    {
        public int Minute;
        public int Grade;
        public double Mana;
        public int Workers;
        public int Evolved;
        public int HireCost;
        public int StrongFacilities;
        public int WorkingFacilities;
        public int LapsWon;
        public int Goals;
    }

    [Serializable]
    public sealed class Row
    {
        public int Seed;
        public double Goal8At = -1;
        public List<double> LapWonAt = new List<double>();
        public int LapLosses;
        public int LapAborts;
        public int Meddles;
        public int Restores;
        public int DuelLapLosses;
        public int StrandedLapLosses;
        public int LapsCalled;
        public double ManaSpentOnLaps;
        public double ManaFromLaps;
        public List<Checkpoint> Checkpoints = new List<Checkpoint>();
    }

    [Serializable]
    public sealed class Report
    {
        public string Status;
        public string StartedUtc;
        public string FinishedUtc;
        public string UnityVersion;
        public string SettingsJson;
        public int Total;
        public int Completed;
        public int ActiveSeed;
        public double ActiveGameSeconds;
        public string Error;
        public List<Row> Rows = new List<Row>();
    }

    private sealed class Team
    {
        public HabitatWorkerKind Kind;
        public HabitatFacilityKind FacilityKind;
        public int FacilityId = -1;
    }

    private const float StepSeconds = 0.25f;
    private const double Horizon = 8 * 3600;
    private readonly string _root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "HabitatHeroLapMeddle-20261211");
    private readonly int[] _seeds = { 101, 202, 303, 404, 505, 606, 707, 808, 909, 1010 };
    private Report _report;
    private HabitatWorld _world;
    private Row _row;
    private List<Team> _teams;
    private int _index;
    private double _nextAction;
    private int _nextCheckpoint;
    private int _lastStage;
    private int _lastLap;
    private double _lastFlush;
    private System.Random _meddleRng;
    private int _lapSerial;
    private int _meddledSerial;
    private int _movedWorker = -1;
    private int _movedFrom = -1;

    public static string Start()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Editor must remain stopped.");
        MeasureHabitatHeroLapMeddle run = new MeasureHabitatHeroLapMeddle();
        Directory.CreateDirectory(run._root);
        if (File.Exists(Path.Combine(run._root, "STOP"))) throw new InvalidOperationException("Remove the prior STOP marker before starting.");
        HabitatSettingsSO asset = AssetDatabase.LoadAssetAtPath<HabitatSettingsSO>("Assets/07.SO/Habitat/HabitatSettings.asset");
        if (asset == null) throw new InvalidOperationException("The actual settings asset is missing.");
        run._report = new Report
        {
            Status = "running", StartedUtc = DateTime.UtcNow.ToString("O"), UnityVersion = Application.unityVersion,
            SettingsJson = JsonUtility.ToJson(asset.Settings), Total = run._seeds.Length
        };
        run.Flush();
        EditorApplication.update += run.Update;
        return "Started " + run._report.Total + " model simulations, 8 game hours each; no Play Mode, save API or scene objects.";
    }

    private void Update()
    {
        try
        {
            if (File.Exists(Path.Combine(_root, "STOP")) || EditorApplication.isPlaying)
            {
                Finish("stopped");
                return;
            }

            Stopwatch budget = Stopwatch.StartNew();
            while (budget.ElapsedMilliseconds < 12)
            {
                if (_world == null)
                {
                    if (_index >= _report.Total)
                    {
                        Finish("completed");
                        return;
                    }

                    BeginRow();
                }

                _world.Tick(StepSeconds);
                Record();
                if (_world.State.Time >= _nextAction)
                {
                    Act();
                    _nextAction += 1;
                }

                if (_world.State.Time >= Horizon)
                {
                    _report.Rows.Add(_row);
                    _report.Completed = ++_index;
                    _world = null;
                    Flush();
                }
            }

            if (EditorApplication.timeSinceStartup - _lastFlush >= 1) Flush();
        }
        catch (Exception error)
        {
            _report.Error = error.ToString();
            Finish("failed");
        }
    }

    private void BeginRow()
    {
        HabitatSettings settings = JsonUtility.FromJson<HabitatSettings>(_report.SettingsJson);
        int seed = _seeds[_index];
        HabitatWorldState state = HabitatWorld.CreateNewState(settings, HabitatDefaultMap.CreatePresets(), seed);
        _world = new HabitatWorld(settings, HabitatDefaultMap.Create(), state);
        _row = new Row { Seed = seed };
        _report.ActiveSeed = seed;
        _nextAction = 0;
        _nextCheckpoint = 1;
        _lastStage = 0;
        _lastLap = 0;
        _meddleRng = new System.Random(seed * 7919);
        _lapSerial = 0;
        _meddledSerial = 0;
        _movedWorker = -1;
        _movedFrom = -1;
        _teams = new List<Team>
        {
            new Team { Kind = HabitatWorkerKind.Flower, FacilityKind = HabitatFacilityKind.Plant, FacilityId = state.Facilities[0].Id },
            new Team { Kind = HabitatWorkerKind.Golem, FacilityKind = HabitatFacilityKind.Ore, FacilityId = state.Facilities[1].Id }
        };
    }

    private void Record()
    {
        HabitatWorldState state = _world.State;
        double time = state.Time;
        if (_row.Goal8At < 0 && state.GoalsDone >= HabitatChallengeRules.GoalCount) _row.Goal8At = time;
        foreach (HabitatEvent item in _world.Events)
        {
            bool lap = _lastStage == HabitatChallengeRules.FinalStage && _lastLap > 1;
            switch (item.Kind)
            {
                case HabitatEventKind.ChallengeWon:
                    if (_lastStage != HabitatChallengeRules.FinalStage) break;
                    _row.LapWonAt.Add(time);
                    _row.ManaFromLaps += HabitatChallengeRules.RewardMana(_world.Settings, _lastStage, _lastLap);
                    break;
                case HabitatEventKind.ChallengeLost:
                    if (lap)
                    {
                        _row.LapLosses++;
                        HabitatChallenge lost = state.Challenge;
                        if (lost != null && lost.Cleared > 0 && lost.JudgedPower == 0) _row.StrandedLapLosses++;
                        else _row.DuelLapLosses++;
                    }
                    break;
                case HabitatEventKind.ChallengeAborted:
                    _row.LapAborts++;
                    break;
            }
        }

        if (time >= _nextCheckpoint * 3600)
        {
            _row.Checkpoints.Add(new Checkpoint
            {
                Minute = _nextCheckpoint++ * 60, Grade = _world.Grade, Mana = state.Mana, Workers = state.Workers.Count,
                Evolved = HabitatChallengeRules.CountEvolved(state), HireCost = HabitatWorkerRules.HireCost(_world.Settings, state.HiredCount),
                StrongFacilities = CountStrong(), WorkingFacilities = HabitatChallengeRules.CountWorkingFacilities(_world),
                LapsWon = HabitatChallengeRules.HeroLapsWon(state), Goals = state.GoalsDone
            });
        }

        _report.ActiveGameSeconds = time;
    }

    private int HeroStrength => HabitatChallengeRules.Strength(_world.Settings, HabitatChallengeRules.FinalStage);

    private int Power(HabitatFacility facility) => HabitatDuelRules.FacilityPower(_world.Settings, _world.State.Workers, facility);

    private int CountStrong()
    {
        int count = 0;
        foreach (HabitatFacility facility in _world.State.Facilities) if (Power(facility) > HeroStrength) count++;
        return count;
    }

    private int BestPower(out HabitatFacility bestFacility)
    {
        bestFacility = null;
        int best = -1;
        foreach (HabitatFacility facility in _world.State.Facilities)
        {
            int power = Power(facility);
            if (power <= best) continue;
            best = power;
            bestFacility = facility;
        }

        return best;
    }

    // 목표 사슬 측정과 같다. 용사를 한 번 이긴 뒤에는 회차를 여기서 고르지 않는다(길 확인이 필요해서 Act가 따로 부른다).
    private int PickStage(int power)
    {
        HabitatWorldState state = _world.State;
        int needed = state.GoalsDone < HabitatChallengeRules.GoalCount ? HabitatChallengeRules.GoalStageWin(state.GoalsDone + 1) : 0;
        if (needed > 0 && HabitatChallengeRules.IsUnlocked(state, needed) && !HabitatChallengeRules.HasWon(state, needed)
            && power >= HabitatChallengeRules.Strength(_world.Settings, needed)) return needed;
        int top = HabitatChallengeRules.HeroLapsWon(state) >= 1 ? HabitatChallengeRules.FinalStage - 1 : HabitatChallengeRules.FinalStage;
        for (int stage = top; stage >= 1; stage--)
        {
            if (HabitatChallengeRules.IsUnlocked(state, stage) && power >= HabitatChallengeRules.Strength(_world.Settings, stage)) return stage;
        }

        return 0;
    }

    // 도전자가 이 시설에서 시작해 걸을 길(HabitatWorld.MoveToNextFacility와 같은 규칙)에서 앞 lap곳이 모두 용사보다 센가.
    private bool RouteIsStrong(HabitatFacility start, int lap)
    {
        HabitatMap map = _world.Map;
        bool[] blocked = HabitatGridRules.BuildBlocked(map, _world.State.Facilities, _world.State.Decorations);
        int[] fromEntry = HabitatGridRules.Distances(map, blocked, map.ToIndex(map.Entry));
        int cell = HabitatGridRules.FindWorkCell(map, fromEntry, start.Cell);
        if (cell < 0 || Power(start) <= HeroStrength) return false;
        List<int> visited = new List<int> { start.Id };
        for (int step = 1; step < lap; step++)
        {
            int[] distances = HabitatGridRules.Distances(map, blocked, cell);
            HabitatFacility next = null;
            int nextCell = -1;
            int best = int.MaxValue;
            foreach (HabitatFacility facility in _world.State.Facilities)
            {
                if (visited.Contains(facility.Id) || Power(facility) <= 0) continue;
                int work = HabitatGridRules.FindWorkCell(map, distances, facility.Cell);
                if (work < 0 || distances[work] >= best) continue;
                next = facility;
                nextCell = work;
                best = distances[work];
            }

            if (next == null || Power(next) <= HeroStrength) return false;
            visited.Add(next.Id);
            cell = nextCell;
        }

        return true;
    }

    private bool TryCallLap()
    {
        HabitatWorldState state = _world.State;
        if (HabitatChallengeRules.HeroLapsWon(state) < 1) return false;
        int lap = HabitatChallengeRules.NextLap(state, HabitatChallengeRules.FinalStage);
        if (CountStrong() < lap) return false;
        foreach (HabitatFacility facility in state.Facilities)
        {
            if (HabitatChallengeRules.Check(_world, facility, HabitatChallengeRules.FinalStage) != HabitatChallengeAvailability.Ready) continue;
            if (!RouteIsStrong(facility, lap)) continue;
            double before = state.Mana;
            Require(HabitatCommands.CallChallenge(_world, facility.Id, HabitatChallengeRules.FinalStage));
            _row.ManaSpentOnLaps += before - state.Mana;
            _row.LapsCalled++;
            _lapSerial++;
            _lastStage = HabitatChallengeRules.FinalStage;
            _lastLap = lap;
            return true;
        }

        return false;
    }

    private void Act()
    {
        HabitatWorldState state = _world.State;
        if (Meddle()) return;
        // 뺀 일꾼이 돌아오기 전에는 그 자리를 새 일꾼으로 채우지 않게 이번 회차 동안 쓰지 않는다.
        if (_movedWorker >= 0) return;
        if (TryCallLap()) return;

        int power = BestPower(out HabitatFacility best);
        HabitatFacility growing = GrowingTeamFacility();
        if (growing != null)
        {
            int growingPower = Power(growing);
            if (PickStage(growingPower) > 0)
            {
                best = growing;
                power = growingPower;
            }
        }

        int stage = best != null ? PickStage(power) : 0;
        if (stage > 0 && HabitatChallengeRules.Check(_world, best, stage) == HabitatChallengeAvailability.Ready)
        {
            Require(HabitatCommands.CallChallenge(_world, best.Id, stage));
            _lastStage = stage;
            _lastLap = HabitatChallengeRules.NextLap(state, stage);
            return;
        }

        // 다음 회차에 쓸 돈을 남긴다(용사를 이긴 뒤).
        int reserve = stage > 0 ? HabitatChallengeRules.Cost(_world.Settings, stage) : 0;
        if (HabitatChallengeRules.HeroLapsWon(state) >= 1)
        {
            int lap = HabitatChallengeRules.NextLap(state, HabitatChallengeRules.FinalStage);
            reserve = Math.Max(reserve, HabitatChallengeRules.Cost(_world.Settings, HabitatChallengeRules.FinalStage, lap));
        }

        if (BuildTeam(_teams[0], 0)) return;
        if (TryOpen(reserve)) return;
        if (TryUpgrade(_teams[0].FacilityId, reserve)) return;
        if (state.Facilities.Count < 12)
        {
            if (state.Mana >= _world.Settings.FacilityCost + reserve) TryPlace();
            return;
        }

        for (int i = 1; i < _teams.Count; i++) if (BuildTeam(_teams[i], reserve)) return;
        // 목표 8 뒤: 모든 팀이 용사보다 세면 다음 팀(광맥 · 버섯밭 번갈아)을 더한다. 빈 시설이 없으면 놓는다.
        if (state.GoalsDone >= HabitatChallengeRules.GoalCount && AllTeamsStrong())
        {
            HabitatFacilityKind kind = _teams.Count % 2 == 0 ? HabitatFacilityKind.Plant : HabitatFacilityKind.Ore;
            if (!HasFreeFacility(kind))
            {
                if (state.Mana >= _world.Settings.FacilityCost + reserve) TryPlace(kind);
                return;
            }

            _teams.Add(new Team { Kind = kind == HabitatFacilityKind.Ore ? HabitatWorkerKind.Golem : HabitatWorkerKind.Flower, FacilityKind = kind });
            return;
        }

        if (TryUpgrade(_teams[_teams.Count - 1].FacilityId, reserve)) return;
        if (state.Mana >= HabitatGradeRules.CallCost(_world.Settings, state.CallLevel) + reserve)
            Require(HabitatCommands.CallGuests(_world));
    }

    // 회차 중 손대기: 첫 승리 뒤 다음 시설로 걷는 동안 회차마다 한 번 50%로 그 시설의 일꾼 하나를 뺀다. 회차가 끝나면 되돌린다.
    private bool Meddle()
    {
        HabitatWorldState state = _world.State;
        HabitatChallenge challenge = state.Challenge;
        bool active = challenge != null && challenge.IsActive;
        if (!active && _movedWorker >= 0)
        {
            HabitatWorker moved = _world.FindWorker(_movedWorker);
            if (moved != null && moved.FacilityId < 0 && _world.FindFacility(_movedFrom) != null
                && HabitatWorkerRules.CountAssigned(state.Workers, _movedFrom) < _world.Settings.WorkersPerFacility)
            {
                Require(HabitatCommands.AssignWorker(_world, moved.Id, _movedFrom));
                _row.Restores++;
            }

            _movedWorker = -1;
            _movedFrom = -1;
            return true;
        }

        if (!active || challenge.Stage != HabitatChallengeRules.FinalStage || challenge.Lap <= 1) return false;
        if (challenge.Cleared < 1 || challenge.Phase != HabitatChallengePhase.Walking || _meddledSerial == _lapSerial) return false;
        _meddledSerial = _lapSerial;
        if (_meddleRng.NextDouble() >= 0.5) return false;
        foreach (HabitatWorker worker in state.Workers)
        {
            if (worker.FacilityId != challenge.FacilityId || worker.RestRemaining > 0f) continue;
            _movedFrom = worker.FacilityId;
            _movedWorker = worker.Id;
            Require(HabitatCommands.AssignWorker(_world, worker.Id, -1));
            _row.Meddles++;
            return true;
        }

        return false;
    }

    private bool AllTeamsStrong()
    {
        foreach (Team team in _teams)
        {
            HabitatFacility facility = team.FacilityId < 0 ? null : _world.FindFacility(team.FacilityId);
            if (facility == null || Power(facility) <= HeroStrength) return false;
        }

        return true;
    }

    private HabitatFacility GrowingTeamFacility()
    {
        foreach (Team team in _teams)
        {
            if (team.FacilityId < 0) continue;
            int members = 0;
            bool waiting = false;
            foreach (HabitatWorker worker in _world.State.Workers)
            {
                if (worker.FacilityId != team.FacilityId || worker.Kind != team.Kind) continue;
                members++;
                if (!worker.Evolved && !HabitatWorkerRules.CanLevelUp(_world.Settings, worker)) waiting = true;
            }

            if (members >= _world.Settings.WorkersPerFacility && waiting) return _world.FindFacility(team.FacilityId);
        }

        return null;
    }

    private bool BuildTeam(Team team, int reserve)
    {
        HabitatWorldState state = _world.State;
        if (team.FacilityId < 0) team.FacilityId = FreeFacility(team.FacilityKind);
        int members = 0;
        foreach (HabitatWorker worker in state.Workers)
        {
            if (worker.FacilityId != team.FacilityId || worker.Kind != team.Kind) continue;
            members++;
            if (!HabitatWorkerRules.CanLevelUp(_world.Settings, worker)) continue;
            if (state.Mana >= HabitatWorkerRules.LevelUpCost(_world.Settings, worker) + reserve) Require(HabitatCommands.LevelUpWorker(_world, worker.Id));
            return true;
        }

        if (members >= _world.Settings.WorkersPerFacility) return false;
        int cost = HabitatWorkerRules.HireCost(_world.Settings, state.HiredCount);
        if (state.Mana < cost + reserve) return true;
        Require(HabitatCommands.HireWorker(_world, team.Kind));
        Require(HabitatCommands.AssignWorker(_world, state.Workers[state.Workers.Count - 1].Id, team.FacilityId));
        return true;
    }

    private bool HasFreeFacility(HabitatFacilityKind kind)
    {
        foreach (HabitatFacility facility in _world.State.Facilities)
        {
            if (facility.Kind == kind && HabitatWorkerRules.CountAssigned(_world.State.Workers, facility.Id) == 0) return true;
        }

        return false;
    }

    private int FreeFacility(HabitatFacilityKind kind)
    {
        foreach (HabitatFacility facility in _world.State.Facilities)
        {
            if (facility.Kind != kind) continue;
            if (HabitatWorkerRules.CountAssigned(_world.State.Workers, facility.Id) == 0) return facility.Id;
        }

        throw new InvalidOperationException("No free facility for the next team.");
    }

    private bool TryUpgrade(int facilityId, int reserve)
    {
        HabitatFacility facility = _world.FindFacility(facilityId);
        if (facility.Upgrades >= _world.Settings.MaxUpgrades) return false;
        if (_world.IsInUse(facility)) return true;
        if (_world.State.Mana >= _world.Settings.UpgradeCost + reserve) Require(HabitatCommands.UpgradeFacility(_world, facility.Id));
        return true;
    }

    private bool TryOpen(int reserve)
    {
        for (int node = 0; node < _world.Map.NodeCount; node++)
        {
            if (!_world.Map.CanOpenNode(node)) continue;
            int cost = HabitatCommands.NodeOpenCost(_world.Settings, _world.State.NodesOpened);
            if (_world.State.Mana >= cost + reserve) Require(HabitatCommands.OpenNode(_world, node));
            return true;
        }

        return false;
    }

    private void TryPlace()
    {
        int ore = 0;
        foreach (HabitatFacility facility in _world.State.Facilities) if (facility.Kind == HabitatFacilityKind.Ore) ore++;
        TryPlace(ore * 2 <= _world.State.Facilities.Count ? HabitatFacilityKind.Ore : HabitatFacilityKind.Plant);
    }

    private void TryPlace(HabitatFacilityKind kind)
    {
        for (int y = 0; y < _world.Map.Height - 1; y++)
        {
            for (int x = 0; x < _world.Map.Width - 1; x++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (!HabitatGridRules.CanPlace(_world.Map, _world.State.Facilities, _world.State.Decorations, kind, cell)) continue;
                Require(HabitatCommands.PlaceFacility(_world, kind, cell));
                return;
            }
        }

        throw new InvalidOperationException("The policy could not place its next resource facility.");
    }

    private static void Require(HabitatCommandResult result)
    {
        if (result != HabitatCommandResult.Ok) throw new InvalidOperationException("Command rejected: " + result);
    }

    private void Flush()
    {
        _lastFlush = EditorApplication.timeSinceStartup;
        File.WriteAllText(Path.Combine(_root, "results.json"), JsonConvert.SerializeObject(_report, Formatting.Indented));
    }

    private void Finish(string status)
    {
        EditorApplication.update -= Update;
        _report.Status = status;
        _report.FinishedUtc = DateTime.UtcNow.ToString("O");
        Flush();
    }
}
