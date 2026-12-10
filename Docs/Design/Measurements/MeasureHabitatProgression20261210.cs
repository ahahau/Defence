using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Code.Habitat;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

public sealed class MeasureHabitatProgression
{
    [Serializable]
    public sealed class Checkpoint
    {
        public int Minute;
        public int Grade;
        public double Mana;
        public int Workers;
        public int Evolved;
        public int Nodes;
        public int Facilities;
        public int CallLevel;
        public int Goals;
        public int Satisfied;
        public int DuelWins;
        public int DuelLosses;
        public int ChallengeWins;
        public int ChallengeLosses;
        public int Guests;
        public int GuestCap;
    }

    [Serializable]
    public sealed class Row
    {
        public string Policy;
        public int Seed;
        public double FirstHire = -1;
        public double FirstNode = -1;
        public double FirstEvolution = -1;
        public double GradeFive = -1;
        public double[] GoalAt = { -1, -1, -1, -1, -1 };
        public double FirstFacilityAffordable = -1;
        public double FirstHireAffordable = -1;
        public double FirstNodeAffordable = -1;
        public int Visitors;
        public int PeakGuests;
        public double CapSeconds;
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

    private const float StepSeconds = 0.25f;
    private const double Horizon = 7200;
    private readonly string _root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "HabitatProgression-20261210");
    private readonly int[] _minutes = { 5, 10, 20, 30, 60, 120 };
    private readonly string[] _policies = { "FocusWorkers", "OpenNodesFirst", "NoPurchases" };
    private readonly int[] _seeds = { 101, 202, 303, 404, 505, 606, 707, 808, 909, 1010 };
    private readonly HashSet<int> _seenGuests = new HashSet<int>();
    private Report _report;
    private HabitatWorld _world;
    private Row _row;
    private int _index;
    private double _nextAction;
    private int _nextCheckpoint;
    private int _satisfied;
    private int _wins;
    private int _losses;
    private int _challengeWins;
    private int _challengeLosses;
    private double _lastFlush;

    public static string Start()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Editor must remain stopped.");
        MeasureHabitatProgression run = new MeasureHabitatProgression();
        Directory.CreateDirectory(run._root);
        if (File.Exists(Path.Combine(run._root, "STOP"))) throw new InvalidOperationException("Remove the prior STOP marker before starting.");
        HabitatSettingsSO asset = AssetDatabase.LoadAssetAtPath<HabitatSettingsSO>("Assets/07.SO/Habitat/HabitatSettings.asset");
        if (asset == null) throw new InvalidOperationException("The actual settings asset is missing.");
        run._report = new Report
        {
            Status = "running", StartedUtc = DateTime.UtcNow.ToString("O"), UnityVersion = Application.unityVersion,
            SettingsJson = JsonUtility.ToJson(asset.Settings), Total = run._policies.Length * run._seeds.Length
        };
        run.Flush();
        EditorApplication.update += run.Update;
        return "Started 30 model simulations, 2 game hours each; no Play Mode, save API or scene objects.";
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
        int seed = _seeds[_index % _seeds.Length];
        HabitatWorldState state = HabitatWorld.CreateNewState(settings, HabitatDefaultMap.CreatePresets(), seed);
        _world = new HabitatWorld(settings, HabitatDefaultMap.Create(), state);
        _row = new Row { Policy = _policies[_index / _seeds.Length], Seed = seed };
        _report.ActivePolicy = _row.Policy;
        _report.ActiveSeed = seed;
        _nextAction = 0;
        _nextCheckpoint = 0;
        _satisfied = _wins = _losses = _challengeWins = _challengeLosses = 0;
        _seenGuests.Clear();
    }

    private void Record()
    {
        HabitatWorldState state = _world.State;
        double time = state.Time;
        if (_row.FirstFacilityAffordable < 0 && state.Mana >= _world.Settings.FacilityCost) _row.FirstFacilityAffordable = time;
        if (_row.FirstHireAffordable < 0 && state.Mana >= _world.Settings.HireBaseCost) _row.FirstHireAffordable = time;
        if (_row.FirstNodeAffordable < 0 && state.Mana >= _world.Settings.NodeOpenBaseCost) _row.FirstNodeAffordable = time;
        if (_row.FirstHire < 0 && state.Workers.Count > 0) _row.FirstHire = time;
        if (_row.FirstNode < 0 && state.NodesOpened > 0) _row.FirstNode = time;
        int evolved = HabitatChallengeRules.CountEvolved(state);
        if (_row.FirstEvolution < 0 && evolved > 0) _row.FirstEvolution = time;
        if (_row.GradeFive < 0 && _world.Grade >= 5) _row.GradeFive = time;
        for (int i = 0; i < state.GoalsDone; i++) if (_row.GoalAt[i] < 0) _row.GoalAt[i] = time;
        foreach (HabitatGuest guest in state.Guests) if (_seenGuests.Add(guest.Id)) _row.Visitors++;
        _row.PeakGuests = Math.Max(_row.PeakGuests, state.Guests.Count);
        if (state.Guests.Count >= _world.GuestCap) _row.CapSeconds += StepSeconds;
        foreach (HabitatEvent item in _world.Events)
        {
            switch (item.Kind)
            {
                case HabitatEventKind.Satisfied: _satisfied++; break;
                case HabitatEventKind.DuelWon: _wins++; break;
                case HabitatEventKind.DuelLost: _losses++; break;
                case HabitatEventKind.ChallengeWon: _challengeWins++; break;
                case HabitatEventKind.ChallengeLost: _challengeLosses++; break;
                case HabitatEventKind.ChallengeAborted: throw new InvalidOperationException("The simulation encountered a challenge abort.");
            }
        }

        if (_nextCheckpoint < _minutes.Length && time >= _minutes[_nextCheckpoint] * 60)
        {
            _row.Checkpoints.Add(new Checkpoint
            {
                Minute = _minutes[_nextCheckpoint++], Grade = _world.Grade, Mana = state.Mana,
                Workers = state.Workers.Count, Evolved = evolved, Nodes = state.OpenNodes.Count,
                Facilities = state.Facilities.Count, CallLevel = state.CallLevel, Goals = state.GoalsDone,
                Satisfied = _satisfied, DuelWins = _wins, DuelLosses = _losses,
                ChallengeWins = _challengeWins, ChallengeLosses = _challengeLosses,
                Guests = state.Guests.Count, GuestCap = _world.GuestCap
            });
        }

        _report.ActiveGameSeconds = time;
    }

    private void Act()
    {
        if (_row.Policy == "NoPurchases") return;
        HabitatWorldState state = _world.State;
        HabitatFacility home = state.Facilities[0];
        int stage = Math.Min(4, state.GoalsDone);
        // 마지막 목표 뒤에는 확정 승리인 3단계를 반복한다. 목표 5 전에는 4단계 동률을 허용한다.
        if (state.GoalsDone >= 5) stage = 3;
        if (stage > 0 && HabitatChallengeRules.Check(_world, home, stage) == HabitatChallengeAvailability.Ready
            && HabitatDuelRules.FacilityPower(_world.Settings, state.Workers, home.Id) >= HabitatChallengeRules.Strength(_world.Settings, stage))
        {
            Require(HabitatCommands.CallChallenge(_world, home.Id, stage));
            return;
        }

        int reserve = stage > 0 ? HabitatChallengeRules.Cost(_world.Settings, stage) : 0;
        if (_row.Policy == "OpenNodesFirst" && TryOpen(0)) return;
        if (state.Workers.Count < 3)
        {
            int cost = HabitatWorkerRules.HireCost(_world.Settings, state.HiredCount);
            if (state.Mana >= cost) Require(HabitatCommands.HireWorkerAt(_world, home.Cell));
            return;
        }

        foreach (HabitatWorker worker in state.Workers)
        {
            if (!HabitatWorkerRules.CanLevelUp(_world.Settings, worker)) continue;
            int cost = HabitatWorkerRules.LevelUpCost(_world.Settings, worker);
            if (state.Mana >= cost + reserve) Require(HabitatCommands.LevelUpWorker(_world, worker.Id));
            return;
        }

        if (TryOpen(reserve)) return;
        if (home.Upgrades < _world.Settings.MaxUpgrades)
        {
            if (_world.IsInUse(home)) return;
            if (state.Mana >= _world.Settings.UpgradeCost + reserve) Require(HabitatCommands.UpgradeFacility(_world, home.Id));
            return;
        }

        if (state.Facilities.Count < 12)
        {
            if (state.Mana >= _world.Settings.FacilityCost + reserve) TryPlace();
            return;
        }

        if (state.Mana >= HabitatGradeRules.CallCost(_world.Settings, state.CallLevel) + reserve)
            Require(HabitatCommands.CallGuests(_world));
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
        if (status == "completed")
        {
            if (_report.Rows.Count != _report.Total) throw new InvalidOperationException("Missing simulation rows.");
            foreach (Row row in _report.Rows)
                if (row.Checkpoints.Count != _minutes.Length) throw new InvalidOperationException("Missing progression checkpoints.");
        }
        EditorApplication.update -= Update;
        _report.Status = status;
        _report.FinishedUtc = DateTime.UtcNow.ToString("O");
        Flush();
    }
}
