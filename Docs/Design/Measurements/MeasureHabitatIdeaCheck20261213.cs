using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Code.Habitat;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

// 2026-12-13 아이디어 확인(DungeonHabitatIdeaFunnel20261212 T1 · T10 · D3). MeasureHabitatIdeaCheck20261212.cs에 변형만 더함.
// Base: 그대로. NodePlus1: 시작 뒤 연 노드마다 BaseGuestCap +1(설정 사본을 메모리에서만 바꿈). Rush: 300초마다 60초 동안 GuestIntervalSeconds 절반.
// 도전 패배마다 부를 때 힘 · 판정 힘 · 쉬는 일꾼 수를 남긴다.
// 실행: unity cmd run_script --file Docs/Design/Measurements/MeasureHabitatIdeaCheck20261213.cs --entry MeasureHabitatIdeaCheck.Start
// 중단: Temp/HabitatIdeaCheck-20261213/STOP 파일, 또는 플레이 모드 진입.
public sealed class MeasureHabitatIdeaCheck
{
    [Serializable]
    public sealed class Checkpoint
    {
        public int Minute;
        public int Grade;
        public double Mana;
        public int Workers;
        public int Evolved;
        public int EvolvedKinds;
        public int Nodes;
        public int Facilities;
        public int MaxUpgraded;
        public int BestPower;
        public int Goals;
        public int ChallengeWins;
        public int ChallengeLosses;
    }

    [Serializable]
    public sealed class Row
    {
        public string Variant;
        public string Policy;
        public int MaxGuests;
        public List<string> Losses = new List<string>();
        public int Seed;
        public double[] GoalAt = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public double FirstEvolvedGolem = -1;
        public double FirstEvolvedFlower = -1;
        public double AllNodes = -1;
        public double TwoMaxUpgraded = -1;
        public double Power96 = -1;
        public int[] StageWins = new int[HabitatChallengeRules.StageCount];
        public int[] StageLosses = new int[HabitatChallengeRules.StageCount];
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
        public string ActivePolicy;
        public int ActiveSeed;
        public double ActiveGameSeconds;
        public string Error;
        public List<Row> Rows = new List<Row>();
    }

    // 팀: 시설 하나에 같은 종류 3명. 순서대로 들이고 키운다.
    private sealed class Team
    {
        public HabitatWorkerKind Kind;
        public HabitatFacilityKind FacilityKind;
        public int FacilityId = -1;
    }

    private const float StepSeconds = 0.25f;
    private const double Horizon = 4 * 3600;
    private readonly string _root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "HabitatIdeaCheck-20261213-noderate");
    private readonly int[] _minutes = { 30, 60, 90, 120, 150, 180, 210, 240 };
    private readonly string[] _policies = { "MatchedFirst", "SlimesFirst" };
    // 2026-12-13 둘째 실행: NodeRate만(시작 뒤 연 노드마다 GuestIntervalSeconds ÷ (1 + 0.03 × 연 노드), 출력 -noderate). 첫 실행은 { "Base", "NodePlus1", "Rush" }.
    private readonly string[] _variants = { "NodeRate" };
    private HabitatSettings _settings;
    private int _baseCap;
    private float _baseInterval;
    private int _callPower;
    private readonly int[] _seeds = { 101, 202, 303, 404, 505, 606, 707, 808, 909, 1010 };
    private Report _report;
    private HabitatWorld _world;
    private Row _row;
    private List<Team> _teams;
    private int _index;
    private double _nextAction;
    private int _nextCheckpoint;
    private int _challengeWins;
    private int _challengeLosses;
    private int _lastStage;
    private double _lastFlush;

    public static string Start()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Editor must remain stopped.");
        MeasureHabitatIdeaCheck run = new MeasureHabitatIdeaCheck();
        Directory.CreateDirectory(run._root);
        if (File.Exists(Path.Combine(run._root, "STOP"))) throw new InvalidOperationException("Remove the prior STOP marker before starting.");
        HabitatSettingsSO asset = AssetDatabase.LoadAssetAtPath<HabitatSettingsSO>("Assets/07.SO/Habitat/HabitatSettings.asset");
        if (asset == null) throw new InvalidOperationException("The actual settings asset is missing.");
        run._report = new Report
        {
            Status = "running", StartedUtc = DateTime.UtcNow.ToString("O"), UnityVersion = Application.unityVersion,
            SettingsJson = JsonUtility.ToJson(asset.Settings), Total = run._variants.Length * run._policies.Length * run._seeds.Length
        };
        run.Flush();
        EditorApplication.update += run.Update;
        return "Started " + run._report.Total + " model simulations, 4 game hours each; no Play Mode, save API or scene objects.";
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

                ApplyVariant();
                _world.Tick(StepSeconds);
                Record();
                if (_world.State.Time >= _nextAction)
                {
                    Act();
                    _nextAction += 1;
                }

                if (_world.State.Time >= Horizon || _world.State.GoalsDone >= HabitatChallengeRules.GoalCount && _nextCheckpoint >= _minutes.Length)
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
        _settings = settings;
        _baseCap = settings.BaseGuestCap;
        _baseInterval = settings.GuestIntervalSeconds;
        int seed = _seeds[_index % _seeds.Length];
        HabitatWorldState state = HabitatWorld.CreateNewState(settings, HabitatDefaultMap.CreatePresets(), seed);
        _world = new HabitatWorld(settings, HabitatDefaultMap.Create(), state);
        int per = _policies.Length * _seeds.Length;
        _row = new Row { Variant = _variants[_index / per], Policy = _policies[_index % per / _seeds.Length], Seed = seed };
        _report.ActivePolicy = _row.Policy;
        _report.ActiveSeed = seed;
        _nextAction = 0;
        _nextCheckpoint = 0;
        _challengeWins = _challengeLosses = 0;
        _lastStage = 0;
        _teams = new List<Team>();
        // 맞춤 먼저: 시작 버섯밭에 꽃눈, 시작 광맥에 골렘. 슬라임 먼저: 예전 경로 뒤에 꽃눈 · 골렘 팀을 따로 만든다.
        if (_row.Policy == "MatchedFirst")
        {
            _teams.Add(new Team { Kind = HabitatWorkerKind.Flower, FacilityKind = HabitatFacilityKind.Plant, FacilityId = state.Facilities[0].Id });
            _teams.Add(new Team { Kind = HabitatWorkerKind.Golem, FacilityKind = HabitatFacilityKind.Ore, FacilityId = state.Facilities[1].Id });
        }
        else
        {
            _teams.Add(new Team { Kind = HabitatWorkerKind.Slime, FacilityKind = HabitatFacilityKind.Plant, FacilityId = state.Facilities[0].Id });
            _teams.Add(new Team { Kind = HabitatWorkerKind.Flower, FacilityKind = HabitatFacilityKind.Plant });
            _teams.Add(new Team { Kind = HabitatWorkerKind.Golem, FacilityKind = HabitatFacilityKind.Ore, FacilityId = state.Facilities[1].Id });
        }
    }

    private void Record()
    {
        HabitatWorldState state = _world.State;
        double time = state.Time;
        for (int i = 0; i < state.GoalsDone; i++) if (_row.GoalAt[i] < 0) _row.GoalAt[i] = time;
        if (_row.FirstEvolvedGolem < 0 && HabitatChallengeRules.HasEvolved(state, HabitatWorkerKind.Golem)) _row.FirstEvolvedGolem = time;
        if (_row.FirstEvolvedFlower < 0 && HabitatChallengeRules.HasEvolved(state, HabitatWorkerKind.Flower)) _row.FirstEvolvedFlower = time;
        if (_row.AllNodes < 0 && HabitatChallengeRules.CountOpenNodes(_world) >= _world.Map.NodeCount) _row.AllNodes = time;
        if (_row.TwoMaxUpgraded < 0 && HabitatChallengeRules.CountMaxUpgraded(_world) >= 2) _row.TwoMaxUpgraded = time;
        int best = BestPower(out _);
        if (_row.Power96 < 0 && best >= HabitatChallengeRules.Strength(_world.Settings, HabitatChallengeRules.FinalStage)) _row.Power96 = time;
        foreach (HabitatEvent item in _world.Events)
        {
            switch (item.Kind)
            {
                case HabitatEventKind.ChallengeWon: _challengeWins++; _row.StageWins[_lastStage - 1]++; break;
                case HabitatEventKind.ChallengeLost:
                    _challengeLosses++;
                    _row.StageLosses[_lastStage - 1]++;
                    _row.Losses.Add("t=" + (int)time + " stage=" + _lastStage + " call=" + _callPower + " judged=" + state.Challenge.JudgedPower + " resting=" + RestingAt(state.Challenge.FacilityId));
                    break;
                case HabitatEventKind.ChallengeAborted: throw new InvalidOperationException("The simulation encountered a challenge abort.");
            }
        }

        if (_nextCheckpoint < _minutes.Length && time >= _minutes[_nextCheckpoint] * 60)
        {
            _row.Checkpoints.Add(new Checkpoint
            {
                Minute = _minutes[_nextCheckpoint++], Grade = _world.Grade, Mana = state.Mana, Workers = state.Workers.Count,
                Evolved = HabitatChallengeRules.CountEvolved(state), EvolvedKinds = HabitatChallengeRules.CountEvolvedKinds(state),
                Nodes = HabitatChallengeRules.CountOpenNodes(_world), Facilities = state.Facilities.Count,
                MaxUpgraded = HabitatChallengeRules.CountMaxUpgraded(_world), BestPower = best, Goals = state.GoalsDone,
                ChallengeWins = _challengeWins, ChallengeLosses = _challengeLosses
            });
        }

        if (state.Guests.Count > _row.MaxGuests) _row.MaxGuests = state.Guests.Count;
        _report.ActiveGameSeconds = time;
    }

    private int RestingAt(int facilityId)
    {
        int count = 0;
        foreach (HabitatWorker worker in _world.State.Workers) if (worker.FacilityId == facilityId && !HabitatWorkerRules.IsWorking(worker)) count++;
        return count;
    }

    private void ApplyVariant()
    {
        if (_row.Variant == "NodePlus1") SetSetting("BaseGuestCap", _baseCap + _world.State.NodesOpened);
        else if (_row.Variant == "NodeRate") SetSetting("GuestIntervalSeconds", _baseInterval / (1f + 0.03f * _world.State.NodesOpened));
        else if (_row.Variant == "Rush") SetSetting("GuestIntervalSeconds", _world.State.Time % 300 < 60 ? _baseInterval * 0.5f : _baseInterval);
    }

    private void SetSetting(string name, object value)
    {
        typeof(HabitatSettings).GetProperty(name).GetSetMethod(true).Invoke(_settings, new[] { value });
    }

    private int BestPower(out HabitatFacility bestFacility)
    {
        bestFacility = null;
        int best = -1;
        foreach (HabitatFacility facility in _world.State.Facilities)
        {
            int power = HabitatDuelRules.FacilityPower(_world.Settings, _world.State.Workers, facility);
            if (power <= best) continue;
            best = power;
            bestFacility = facility;
        }

        return best;
    }

    // 다음 목표에 필요한 단계를 이길 수 있으면 그 단계, 아니면 이길 수 있는 가장 높은 열린 단계(점수용). 힘이 같으면 부른다.
    private int PickStage(int power)
    {
        HabitatWorldState state = _world.State;
        int needed = state.GoalsDone < HabitatChallengeRules.GoalCount ? HabitatChallengeRules.GoalStageWin(state.GoalsDone + 1) : 0;
        if (needed > 0 && HabitatChallengeRules.IsUnlocked(state, needed) && !HabitatChallengeRules.HasWon(state, needed)
            && power >= HabitatChallengeRules.Strength(_world.Settings, needed)) return needed;
        for (int stage = HabitatChallengeRules.StageCount; stage >= 1; stage--)
        {
            if (HabitatChallengeRules.IsUnlocked(state, stage) && power >= HabitatChallengeRules.Strength(_world.Settings, stage)) return stage;
        }

        return 0;
    }

    private void Act()
    {
        HabitatWorldState state = _world.State;
        int power = BestPower(out HabitatFacility best);
        // 전투 손님은 입구에서 가까운 일꾼 시설과만 싸우므로, 덜 진화한 팀은 도전으로 승리를 쌓는다(이길 수 있는 단계가 있을 때).
        HabitatFacility growing = GrowingTeamFacility();
        if (growing != null)
        {
            int growingPower = HabitatDuelRules.FacilityPower(_world.Settings, state.Workers, growing);
            if (PickStage(growingPower) > 0)
            {
                best = growing;
                power = growingPower;
            }
        }

        int stage = best != null ? PickStage(power) : 0;
        if (stage > 0 && HabitatChallengeRules.Check(_world, best, stage) == HabitatChallengeAvailability.Ready)
        {
            _callPower = power;
            Require(HabitatCommands.CallChallenge(_world, best.Id, stage));
            _lastStage = stage;
            return;
        }

        int reserve = stage > 0 ? HabitatChallengeRules.Cost(_world.Settings, stage) : 0;
        // 첫 팀을 다 키운 뒤 노드 · 시작 시설 강화 · 시설 12개, 그다음 남은 팀과 둘째 시설 강화, 끝으로 손님 부르기.
        if (BuildTeam(_teams[0], 0)) return;
        if (TryOpen(reserve)) return;
        if (TryUpgrade(_teams[0].FacilityId, reserve)) return;
        if (state.Facilities.Count < 12)
        {
            if (state.Mana >= _world.Settings.FacilityCost + reserve) TryPlace();
            return;
        }

        for (int i = 1; i < _teams.Count; i++) if (BuildTeam(_teams[i], reserve)) return;
        if (TryUpgrade(_teams[_teams.Count - 1].FacilityId, reserve)) return;
        if (state.Mana >= HabitatGradeRules.CallCost(_world.Settings, state.CallLevel) + reserve)
            Require(HabitatCommands.CallGuests(_world));
    }

    // 3명이 다 찼고 레벨 5인데 아직 진화하지 않은 일꾼이 있는 팀의 시설(앞 팀 먼저).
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

    // 팀이 아직 덜 찼거나 덜 컸으면 한 걸음 하고 true(돈이 모자라면 기다리며 true).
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

    // 일꾼이 없는 그 종류의 시설 중 먼저 놓은 것.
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
        HabitatFacilityKind kind = ore * 2 <= _world.State.Facilities.Count ? HabitatFacilityKind.Ore : HabitatFacilityKind.Plant;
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
