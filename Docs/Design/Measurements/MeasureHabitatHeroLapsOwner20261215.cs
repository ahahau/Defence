using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Code.Habitat;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

// 2026-12-15 주인 레벨 뒤 용사 회차 다시 재기(StartOwner). 아래 기획 점검 봇의 늦은 판(10시간 · 맞춤 먼저 · 씨앗 3)을 세 가지로 돌린다:
// old-evolved = 옛 레벨 표 5칸 · 상한 없음 · 팀이 모두 진화해야 회차, owner-evolved = 지금 설정(표 6 · 주인 상한) · 같은 봇,
// owner-power = 지금 설정 · 팀 힘이 용사보다 크면 바로 회차(모두 진화를 기다리지 않음).
// 실행: unity cmd run_script --file Docs/Design/Measurements/MeasureHabitatHeroLapsOwner20261215.cs --entry MeasureHabitatHeroLapsOwner.StartOwner
// 원래 설명: 2026-12-15 기획 점검(사용자 "기획해줘 지금 게임의 문제점과 고칠점 추가하면 좋을거같은거 찾아줘" · "질문은 하지마").
// MeasureHabitatIdeaCheck20261213.cs의 봇(맞춤 먼저 · 슬라임 먼저)을 그대로 쓰고, 지금 설정(노드 빠르기 3% · 단골 · 회차 상한 30 포함)에서 더 잰다.
// 1) 확인 간격: 매초(예전 봇과 같음) · 1분마다 · 5분마다 들러 살 수 있는 것을 한꺼번에 산다.
// 2) 구경거리: 10분 칸마다 만족 · 대결 · 진화 · 도전 결과 · 단골 · 등급 오름 · 봇 명령 수, 큰 사건 · 대결 사이 가장 긴 빈 시간.
// 3) 할 일: 봇 명령 사이 가장 긴 빈 시간, 5분 넘게 명령이 없던 구간의 합.
// 4) 목표마다 다음 목표가 된 때 · 등급을 채운 때 · 등급 말고 다른 조건을 다 채운 때 · 끝난 때.
// 5) 긴 판(8시간, 매초 · 맞춤 먼저 · 씨앗 3): 시간마다 손님 수 · 부르기 단계 · 게임 1시간 계산 시간.
// 6) 늦은 판(StartLate, 10시간, 맞춤 먼저 · 씨앗 3): 목표 8 뒤에도 맞춤 팀을 하나씩 늘리고 키워 용사 회차를 올린다. 회차마다 이긴 때를 남긴다.
// 7) 시설 수(StartFacilities, 4시간, 맞춤 먼저 · 매초 · 씨앗 10): 봇이 시설을 12곳 대신 24곳 · 놓을 수 있는 만큼 놓으면 목표가 얼마나 당겨지는가.
// 8) 단골 명부(StartRoster, 4시간, 씨앗 3): 맞춤 먼저 봇과 아무것도 하지 않는 판(Passive)에서 10분마다 명부에 오른 수 · 지워진 수 · 쉬는 시간 20분을 채우기 전에 지워진 수를 센다.
// 실행: unity cmd run_script --file Docs/Design/Measurements/MeasureHabitatPlanning20261215.cs --entry MeasureHabitatPlanning.Start (1 ~ 5) 또는 MeasureHabitatPlanning.StartLate (6)
// 중단: Temp/HabitatPlanning-20261215/STOP 파일, 또는 플레이 모드 진입. 플레이 모드 · 저장 · 씬 물체를 쓰지 않는다.
public sealed class MeasureHabitatHeroLapsOwner
{
    [Serializable]
    public sealed class Checkpoint
    {
        public int Minute;
        public int Grade;
        public double Mana;
        public int Guests;
        public int Workers;
        public int Evolved;
        public int Nodes;
        public int Facilities;
        public int Goals;
        public int CallLevel;
        public int HeroLaps;
        public int Regulars;
        public double TickMs;
    }

    [Serializable]
    public sealed class Row
    {
        public string Policy;
        public int Interval;
        public int Seed;
        public double Horizon;
        public int MaxGuests;
        public int Aborts;
        public double[] GoalAt = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public double[] GoalNext = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public double[] GoalGradeMet = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public double[] GoalOtherMet = { -1, -1, -1, -1, -1, -1, -1, -1 };
        // W3 크기 맞추기(2026-12-15): 판 시작부터 들어온 마력 누계를 등급 외 조건을 채운 때 · 목표를 마친 때 남긴다. 그때의 부르기 단계도.
        public double[] GoalEarnedAtOther = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public double[] GoalEarnedAtGoal = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public int[] GoalCallLevel = { -1, -1, -1, -1, -1, -1, -1, -1 };
        public double FirstHire = -1;
        public double FirstLevelUp = -1;
        public double FirstEvolved = -1;
        public double FirstNode = -1;
        public double FirstDuel = -1;
        public double FirstChallenge = -1;
        public double FirstRegular = -1;
        public double AllNodes = -1;
        public double Power96 = -1;
        public int[] Satisfied;
        public int[] Duels;
        public int[] DuelLosses;
        public int[] Evolutions;
        public int[] ChallengeResults;
        public int[] ChallengeLosses;
        public int[] RegularArrivals;
        public int[] GradeUps;
        public int[] Commands;
        public double LongestHighlightGap;
        public double LongestHighlightGapAt;
        public double LongestHighlightGapAfter30;
        public double LongestDuelGap;
        public double LongestDuelGapAt;
        public double LongestDuelGapAfter30;
        public double LongestCommandGap;
        public double LongestCommandGapAt;
        public double CommandGapsOver5Min;
        public int RegularRoster;
        public int HeroLaps;
        public int CallLevel;
        public double[] LapAt = Enumerable.Repeat(-1d, HabitatChallengeRules.MaxHeroLap).ToArray();
        public int Teams;
        public string LateStop;
        // 끝맺음 카드 값(W10): 판 끝의 만족 손님 · 전투 대결 · 단골 · 카드 차례.
        public int SatisfiedGuests;
        public int FightDuels;
        public int FightWins;
        public string TopRegular;
        public int TopRegularVisits;
        public string Cards;
        public int FacilityTarget;
        public double PlaceFullAt = -1;
        public int[] RegularJoins;
        public int[] RegularEvictions;
        public int[] RegularEvictedResting;
        public int Decorations;
        public string Variant;
        public List<double> OwnerUpAt = new List<double>();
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
        public string Active;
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

    private sealed class Config
    {
        public string Policy;
        public int Interval;
        public double Horizon;
        public int[] Seeds;
        public int CheckpointMinutes;
        public bool LateTeams;
        public int FacilityTarget = 12;
        public string Variant = "";
        public bool OldLevels;
        public bool PowerReady;
    }

    private const float StepSeconds = 0.25f;
    private const double BucketSeconds = 600;
    private readonly string _root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Temp", "HabitatHeroLapsOwner-20261215");
    private static readonly int[] TenSeeds = { 101, 202, 303, 404, 505, 606, 707, 808, 909, 1010 };
    private readonly List<Config> _configs = new List<Config>();
    private readonly List<KeyValuePair<Config, int>> _plan = new List<KeyValuePair<Config, int>>();
    private Report _report;
    private HabitatWorld _world;
    private Row _row;
    private Config _config;
    private List<Team> _teams;
    private int _index;
    private double _nextAction;
    private double _nextCheckpoint;
    private int _lastStage;
    private double _lastFlush;
    private int _commands;
    private int _lastGrade;
    private int _lastGoals;
    private double _lastHighlight;
    private double _lastDuel;
    private double _lastCommand;
    private double _tickMs;
    private double _earned;
    private readonly List<HabitatFacility> _route = new List<HabitatFacility>();
    private readonly List<int> _visited = new List<int>();
    private bool _noSpace;
    private readonly Dictionary<string, double> _roster = new Dictionary<string, double>();
    private readonly List<string> _gone = new List<string>();

    public static string Start() => Begin(false);

    public static string StartLate() => Begin(true);

    // 용사 상한 30회차와 끝맺음 상한 카드까지 가는 한 판(10시간 판은 24 ~ 25회차에서 끝났다).
    public static string StartCap() => Begin(true, false, false, false, true);

    public static string StartFacilities() => Begin(false, true);

    public static string StartRoster() => Begin(false, false, true);

    /// <summary>W4 목표 1 등급을 바꾼 뒤 초반 기준 묶음(맞춤 먼저 · 매초 · 씨앗 10 · 4시간)만 다시 잰다(2026-12-15).</summary>
    public static string StartGoalOne() => Begin(false, false, false, true);

    public static string StartOwner() => Begin(true, false, false, false, false, true);

    private static string Begin(bool late, bool facilities = false, bool roster = false, bool goalOne = false, bool cap = false, bool owner = false)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Editor must remain stopped.");
        MeasureHabitatHeroLapsOwner run = new MeasureHabitatHeroLapsOwner();
        Directory.CreateDirectory(run._root);
        if (File.Exists(Path.Combine(run._root, "STOP"))) throw new InvalidOperationException("Remove the prior STOP marker before starting.");
        HabitatSettingsSO asset = AssetDatabase.LoadAssetAtPath<HabitatSettingsSO>("Assets/07.SO/Habitat/HabitatSettings.asset");
        if (asset == null) throw new InvalidOperationException("The actual settings asset is missing.");

        if (owner)
        {
            int[] seeds = { 101, 202, 303 };
            run._configs.Add(new Config { Policy = "MatchedFirst", Interval = 1, Horizon = 10 * 3600, Seeds = seeds, CheckpointMinutes = 60, LateTeams = true, Variant = "old-evolved", OldLevels = true });
            run._configs.Add(new Config { Policy = "MatchedFirst", Interval = 1, Horizon = 10 * 3600, Seeds = seeds, CheckpointMinutes = 60, LateTeams = true, Variant = "owner-evolved" });
            run._configs.Add(new Config { Policy = "MatchedFirst", Interval = 1, Horizon = 10 * 3600, Seeds = seeds, CheckpointMinutes = 60, LateTeams = true, Variant = "owner-power", PowerReady = true });
        }
        else if (cap) run._configs.Add(new Config { Policy = "MatchedFirst", Interval = 1, Horizon = 13 * 3600, Seeds = new[] { 101 }, CheckpointMinutes = 60, LateTeams = true });
        else if (late) run._configs.Add(new Config { Policy = "MatchedFirst", Interval = 1, Horizon = 10 * 3600, Seeds = new[] { 101, 202, 303 }, CheckpointMinutes = 60, LateTeams = true });
        else if (roster)
        {
            foreach (string policy in new[] { "MatchedFirst", "Passive" })
                run._configs.Add(new Config { Policy = policy, Interval = 1, Horizon = 4 * 3600, Seeds = new[] { 101, 202, 303 }, CheckpointMinutes = 30 });
        }
        else if (goalOne) run._configs.Add(new Config { Policy = "MatchedFirst", Interval = 1, Horizon = 4 * 3600, Seeds = TenSeeds, CheckpointMinutes = 30 });
        else if (facilities)
        {
            foreach (int target in new[] { 24, 99 })
                run._configs.Add(new Config { Policy = "MatchedFirst", Interval = 1, Horizon = 4 * 3600, Seeds = TenSeeds, CheckpointMinutes = 30, FacilityTarget = target });
        }
        else AddEarlyConfigs(run);
        foreach (Config config in run._configs)
        {
            foreach (int seed in config.Seeds) run._plan.Add(new KeyValuePair<Config, int>(config, seed));
        }

        run._report = new Report
        {
            Status = "running", StartedUtc = DateTime.UtcNow.ToString("O"), UnityVersion = Application.unityVersion,
            SettingsJson = JsonUtility.ToJson(asset.Settings), Total = run._plan.Count
        };
        run.Flush();
        EditorApplication.update += run.Update;
        return "Started " + run._report.Total + " model simulations; no Play Mode, save API or scene objects.";
    }

    private static void AddEarlyConfigs(MeasureHabitatHeroLapsOwner run)
    {
        // 2026-12-15 첫 실행은 에디터가 뒤에 있어 한 판에 1분쯤 걸려 멈췄다. 1분 간격 묶음을 빼고 긴 판 씨앗을 둘로 줄였다.
        foreach (int interval in new[] { 1, 300 })
        {
            foreach (string policy in new[] { "MatchedFirst", "SlimesFirst" })
                run._configs.Add(new Config { Policy = policy, Interval = interval, Horizon = 4 * 3600, Seeds = TenSeeds, CheckpointMinutes = 30 });
        }

        run._configs.Add(new Config { Policy = "MatchedFirst", Interval = 1, Horizon = 8 * 3600, Seeds = new[] { 101, 202 }, CheckpointMinutes = 60 });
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

            // 에디터가 뒤에 있으면 갱신이 드물어 한 번에 45ms까지 돌린다(예전 측정은 12ms).
            Stopwatch budget = Stopwatch.StartNew();
            while (budget.ElapsedMilliseconds < 45)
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

                long before = Stopwatch.GetTimestamp();
                double manaBefore = _world.State.Mana;
                _world.Tick(StepSeconds);
                if (_world.State.Mana > manaBefore) _earned += _world.State.Mana - manaBefore;
                _tickMs += (Stopwatch.GetTimestamp() - before) * 1000.0 / Stopwatch.Frequency;
                Record();
                if (_world.State.Time >= _nextAction)
                {
                    // 매초 봇은 예전처럼 한 번에 한 걸음. 1분 · 5분 봇은 들를 때 살 수 있는 것을 한꺼번에 산다.
                    if (_config.Interval <= 1) Act();
                    else
                    {
                        int guard = 0;
                        int done;
                        do
                        {
                            done = _commands;
                            Act();
                        }
                        while (_commands > done && ++guard < 60);
                    }

                    _nextAction += _config.Interval;
                }

                if (_world.State.Time >= _config.Horizon)
                {
                    EndRow();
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
        KeyValuePair<Config, int> item = _plan[_index];
        _config = item.Key;
        int seed = item.Value;
        HabitatSettings settings = JsonUtility.FromJson<HabitatSettings>(_report.SettingsJson);
        if (_config.OldLevels) ApplyOldLevels(settings);
        _lastOwner = 1;
        HabitatWorldState state = HabitatWorld.CreateNewState(settings, HabitatDefaultMap.CreatePresets(), seed);
        _world = new HabitatWorld(settings, HabitatDefaultMap.Create(), state);
        int buckets = (int)Math.Ceiling(_config.Horizon / BucketSeconds);
        _row = new Row
        {
            Variant = _config.Variant, Policy = _config.Policy, Interval = _config.Interval, Seed = seed, Horizon = _config.Horizon, FacilityTarget = _config.FacilityTarget,
            Satisfied = new int[buckets], Duels = new int[buckets], DuelLosses = new int[buckets], Evolutions = new int[buckets],
            ChallengeResults = new int[buckets], ChallengeLosses = new int[buckets], RegularArrivals = new int[buckets],
            GradeUps = new int[buckets], Commands = new int[buckets],
            RegularJoins = new int[buckets], RegularEvictions = new int[buckets], RegularEvictedResting = new int[buckets]
        };
        _roster.Clear();
        _report.Active = _config.Policy + "/" + _config.Interval + "s/" + seed + "/" + (_config.Horizon / 3600) + "h";
        _nextAction = 0;
        _nextCheckpoint = _config.CheckpointMinutes * 60;
        _lastStage = 0;
        _commands = 0;
        _lastGrade = _world.Grade;
        _lastGoals = 0;
        _lastHighlight = 0;
        _lastDuel = 0;
        _lastCommand = 0;
        _tickMs = 0;
        _earned = 0;
        _noSpace = false;
        _teams = new List<Team>();
        // 맞춤 먼저: 시작 버섯밭에 꽃눈, 시작 광맥에 골렘. 슬라임 먼저: 예전 경로 뒤에 꽃눈 · 골렘 팀을 따로 만든다.
        if (_config.Policy == "MatchedFirst")
        {
            _teams.Add(new Team { Kind = HabitatWorkerKind.Flower, FacilityKind = HabitatFacilityKind.Plant, FacilityId = state.Facilities[0].Id });
            _teams.Add(new Team { Kind = HabitatWorkerKind.Golem, FacilityKind = HabitatFacilityKind.Ore, FacilityId = state.Facilities[1].Id });
        }
        else if (_config.Policy == "SlimesFirst")
        {
            _teams.Add(new Team { Kind = HabitatWorkerKind.Slime, FacilityKind = HabitatFacilityKind.Plant, FacilityId = state.Facilities[0].Id });
            _teams.Add(new Team { Kind = HabitatWorkerKind.Flower, FacilityKind = HabitatFacilityKind.Plant });
            _teams.Add(new Team { Kind = HabitatWorkerKind.Golem, FacilityKind = HabitatFacilityKind.Ore, FacilityId = state.Facilities[1].Id });
        }
    }

    private void EndRow()
    {
        double end = _world.State.Time;
        Highlight(end, false);
        DuelMark(end);
        CommandMark(end);
        _row.RegularRoster = _world.State.Regulars != null ? _world.State.Regulars.Count : 0;
        _row.HeroLaps = HabitatChallengeRules.HeroLapsWon(_world.State);
        _row.CallLevel = _world.State.CallLevel;
        _row.Teams = _teams.Count;
        HabitatRunRecord record = HabitatRunRecordRules.Build(_world);
        _row.SatisfiedGuests = record.Satisfied;
        _row.FightDuels = record.FightDuels;
        _row.FightWins = record.FightWins;
        _row.TopRegular = record.TopRegular;
        _row.TopRegularVisits = record.TopRegularVisits;
        _row.Cards = HabitatRunRecordRules.TakeCard(_world.State) + "," + HabitatRunRecordRules.TakeCard(_world.State) + "," + HabitatRunRecordRules.TakeCard(_world.State);
    }

    private int Bucket(double time) => Math.Min(_row.Satisfied.Length - 1, (int)(time / BucketSeconds));

    private int _lastOwner = 1;

    // 옛 설정: 레벨 표 5칸, 첫 상한 5(주인 레벨이 1에서 끝나 상한이 늘 5).
    private static void ApplyOldLevels(HabitatSettings settings)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        Type type = typeof(HabitatSettings);
        type.GetField("<StrengthByLevel>k__BackingField", flags).SetValue(settings, new[] { 10, 12, 14, 16, 18 });
        type.GetField("<RegenEffectByLevel>k__BackingField", flags).SetValue(settings, new[] { 0.10f, 0.15f, 0.20f, 0.25f, 0.30f });
        type.GetField("<OwnerFirstWorkerCap>k__BackingField", flags).SetValue(settings, 5);
    }

    private int HeroPower => HabitatChallengeRules.Strength(_world.Settings, HabitatChallengeRules.FinalStage);

    private int TeamPower(Team team) => HabitatDuelRules.FacilityPower(_world.Settings, _world.State.Workers, _world.FindFacility(team.FacilityId));

    private void Record()
    {
        HabitatWorldState state = _world.State;
        double time = state.Time;
        int owner = HabitatOwnerRules.Level(_world.Settings, state);
        if (owner > _lastOwner)
        {
            _lastOwner = owner;
            _row.OwnerUpAt.Add(time);
        }
        int bucket = Bucket(time);

        for (int i = 0; i < state.GoalsDone && i < _row.GoalAt.Length; i++)
        {
            if (_row.GoalAt[i] >= 0) continue;
            _row.GoalAt[i] = time;
            _row.GoalEarnedAtGoal[i] = _earned;
            _row.GoalCallLevel[i] = state.CallLevel;
            if (_row.GoalEarnedAtOther[i] < 0) _row.GoalEarnedAtOther[i] = _earned;
            if (_row.GoalNext[i] < 0) _row.GoalNext[i] = time;
            if (_row.GoalGradeMet[i] < 0) _row.GoalGradeMet[i] = time;
            if (_row.GoalOtherMet[i] < 0) _row.GoalOtherMet[i] = time;
        }

        int next = state.GoalsDone + 1;
        if (next <= HabitatChallengeRules.GoalCount)
        {
            int g = next - 1;
            if (_row.GoalNext[g] < 0) _row.GoalNext[g] = time;
            if (_row.GoalGradeMet[g] < 0 && _world.Grade >= HabitatChallengeRules.GoalGrade(next)) _row.GoalGradeMet[g] = time;
            if (_row.GoalOtherMet[g] < 0 && OtherMet(next))
            {
                _row.GoalOtherMet[g] = time;
                _row.GoalEarnedAtOther[g] = _earned;
            }
        }

        if (state.GoalsDone > _lastGoals)
        {
            _lastGoals = state.GoalsDone;
            Highlight(time, true);
        }

        int grade = _world.Grade;
        if (grade > _lastGrade)
        {
            _row.GradeUps[bucket] += grade - _lastGrade;
            _lastGrade = grade;
            Highlight(time, true);
        }

        int laps = HabitatChallengeRules.HeroLapsWon(state);
        for (int i = 0; i < laps && i < _row.LapAt.Length; i++) if (_row.LapAt[i] < 0) _row.LapAt[i] = time;
        if (_row.FirstEvolved < 0 && HabitatChallengeRules.CountEvolved(state) > 0) _row.FirstEvolved = time;
        if (_row.FirstNode < 0 && state.NodesOpened > 0) _row.FirstNode = time;
        if (_row.AllNodes < 0 && HabitatChallengeRules.CountOpenNodes(_world) >= _world.Map.NodeCount) _row.AllNodes = time;
        if (_row.Power96 < 0 && BestPower(out _) >= HabitatChallengeRules.Strength(_world.Settings, HabitatChallengeRules.FinalStage)) _row.Power96 = time;

        foreach (HabitatEvent item in _world.Events)
        {
            switch (item.Kind)
            {
                case HabitatEventKind.Satisfied:
                    _row.Satisfied[bucket]++;
                    break;
                case HabitatEventKind.DuelWon:
                case HabitatEventKind.DuelLost:
                    _row.Duels[bucket]++;
                    if (item.Kind == HabitatEventKind.DuelLost) _row.DuelLosses[bucket]++;
                    if (_row.FirstDuel < 0) _row.FirstDuel = time;
                    DuelMark(time);
                    break;
                case HabitatEventKind.Evolved:
                    _row.Evolutions[bucket]++;
                    Highlight(time, true);
                    break;
                case HabitatEventKind.ChallengeWon:
                case HabitatEventKind.ChallengeLost:
                    _row.ChallengeResults[bucket]++;
                    if (item.Kind == HabitatEventKind.ChallengeLost) _row.ChallengeLosses[bucket]++;
                    Highlight(time, true);
                    break;
                case HabitatEventKind.ChallengeStepWon:
                    Highlight(time, true);
                    break;
                case HabitatEventKind.ChallengeAborted:
                    _row.Aborts++;
                    break;
                case HabitatEventKind.RegularArrived:
                    _row.RegularArrivals[bucket]++;
                    if (_row.FirstRegular < 0) _row.FirstRegular = time;
                    Highlight(time, true);
                    break;
            }
        }

        if (time >= _nextCheckpoint && _nextCheckpoint <= _config.Horizon)
        {
            _row.Checkpoints.Add(new Checkpoint
            {
                Minute = (int)(_nextCheckpoint / 60), Grade = grade, Mana = state.Mana, Guests = state.Guests.Count, Workers = state.Workers.Count,
                Evolved = HabitatChallengeRules.CountEvolved(state), Nodes = HabitatChallengeRules.CountOpenNodes(_world),
                Facilities = state.Facilities.Count, Goals = state.GoalsDone, CallLevel = state.CallLevel,
                HeroLaps = HabitatChallengeRules.HeroLapsWon(state), Regulars = state.Regulars != null ? state.Regulars.Count : 0, TickMs = _tickMs
            });
            _tickMs = 0;
            _nextCheckpoint += _config.CheckpointMinutes * 60;
        }

        if (state.Guests.Count > _row.MaxGuests) _row.MaxGuests = state.Guests.Count;
        TrackRoster(state, bucket);
        _report.ActiveGameSeconds = time;
    }

    // 명부에 새로 오른 이름 · 빠진 이름. 빠진 사람이 마지막으로 온 지 쉬는 시간이 안 됐으면 다시 올 기회 없이 지워진 것이다.
    private void TrackRoster(HabitatWorldState state, int bucket)
    {
        if (state.Regulars == null) return;
        _gone.Clear();
        foreach (KeyValuePair<string, double> pair in _roster)
        {
            bool present = false;
            foreach (HabitatRegular regular in state.Regulars) if (regular.Name == pair.Key) present = true;
            if (!present) _gone.Add(pair.Key);
        }

        foreach (string name in _gone)
        {
            _row.RegularEvictions[bucket]++;
            if (state.Time - _roster[name] < _world.Settings.RegularRestSeconds) _row.RegularEvictedResting[bucket]++;
            _roster.Remove(name);
        }

        foreach (HabitatRegular regular in state.Regulars)
        {
            if (!_roster.ContainsKey(regular.Name)) _row.RegularJoins[bucket]++;
            _roster[regular.Name] = regular.LastVisit;
        }
    }

    // 목표 조건 중 등급만 뺀 것(HabitatChallengeRules.GoalMet와 같은 순서).
    private bool OtherMet(int goal)
    {
        HabitatWorldState state = _world.State;
        if (HabitatChallengeRules.CountEvolved(state) < HabitatChallengeRules.GoalEvolved(goal)) return false;
        if (HabitatChallengeRules.GoalNeedsEvolvedKinds(goal) && HabitatChallengeRules.CountEvolvedKinds(state) < 2) return false;
        if (HabitatChallengeRules.GoalNeedsAllNodes(goal) && HabitatChallengeRules.CountOpenNodes(_world) < _world.Map.NodeCount) return false;
        if (HabitatChallengeRules.CountMaxUpgraded(_world) < HabitatChallengeRules.GoalMaxUpgraded(goal)) return false;
        if (HabitatChallengeRules.CountGoalAction(_world, HabitatChallengeRules.GoalAction(goal)) < HabitatChallengeRules.GoalActionNeed(goal)) return false;
        if (HabitatChallengeRules.CountGoalAction(_world, HabitatChallengeRules.GoalExtraAction(goal)) < HabitatChallengeRules.GoalExtraActionNeed(goal)) return false;
        int stage = HabitatChallengeRules.GoalStageWin(goal);
        return stage == 0 || HabitatChallengeRules.HasWon(state, stage);
    }

    // 큰 사건: 등급 오름 · 목표 · 진화 · 도전 결과 · 용사 한 곳 승리 · 단골 도착(가운데 알림이나 소식판에 남는 것).
    private void Highlight(double time, bool mark)
    {
        double gap = time - _lastHighlight;
        if (gap > _row.LongestHighlightGap)
        {
            _row.LongestHighlightGap = gap;
            _row.LongestHighlightGapAt = _lastHighlight;
        }

        double from = Math.Max(_lastHighlight, 1800);
        if (time > from && time - from > _row.LongestHighlightGapAfter30) _row.LongestHighlightGapAfter30 = time - from;
        if (mark) _lastHighlight = time;
    }

    private void DuelMark(double time)
    {
        double gap = time - _lastDuel;
        if (gap > _row.LongestDuelGap)
        {
            _row.LongestDuelGap = gap;
            _row.LongestDuelGapAt = _lastDuel;
        }

        double from = Math.Max(_lastDuel, 1800);
        if (time > from && time - from > _row.LongestDuelGapAfter30) _row.LongestDuelGapAfter30 = time - from;
        _lastDuel = time;
    }

    private void CommandMark(double time)
    {
        double gap = time - _lastCommand;
        if (gap > _row.LongestCommandGap)
        {
            _row.LongestCommandGap = gap;
            _row.LongestCommandGapAt = _lastCommand;
        }

        if (gap > 300) _row.CommandGapsOver5Min += gap;
        _lastCommand = time;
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
        if (_config.Policy == "Passive") return;
        HabitatWorldState state = _world.State;
        if (_config.LateTeams && state.GoalsDone >= HabitatChallengeRules.GoalCount)
        {
            LateAct();
            return;
        }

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
            Require(HabitatCommands.CallChallenge(_world, best.Id, stage));
            if (_row.FirstChallenge < 0) _row.FirstChallenge = state.Time;
            _lastStage = stage;
            return;
        }

        int reserve = stage > 0 ? HabitatChallengeRules.Cost(_world.Settings, stage) : 0;
        // 첫 팀을 다 키운 뒤 노드 · 시작 시설 강화 · 시설 12개, 그다음 남은 팀과 둘째 시설 강화, 끝으로 손님 부르기.
        if (BuildTeam(_teams[0], 0)) return;
        // W3(2026-12-15): 다음 목표의 행동 조건(장식 · 손님 부르기 · 강화)을 첫 팀 다음으로 먼저 채운다. 단골 재방문은 기다린다.
        if (TryGoalAction(reserve)) return;
        if (TryOpen(reserve)) return;
        if (TryUpgrade(_teams[0].FacilityId, reserve)) return;
        if (state.Facilities.Count < _config.FacilityTarget && _row.PlaceFullAt < 0)
        {
            if (state.Mana >= _world.Settings.FacilityCost + reserve && !TryPlace()) _row.PlaceFullAt = state.Time;
            if (_row.PlaceFullAt < 0) return;
        }

        for (int i = 1; i < _teams.Count; i++) if (BuildTeam(_teams[i], reserve)) return;
        if (TryUpgrade(_teams[_teams.Count - 1].FacilityId, reserve)) return;
        if (state.Mana >= HabitatGradeRules.CallCost(_world.Settings, state.CallLevel) + reserve)
            Require(HabitatCommands.CallGuests(_world));
    }

    // 목표 8 뒤: 자라는 팀 훈련(용사 말고 이길 수 있는 가장 높은 단계) → 팀이 다 크면 용사 다음 회차 → 팀 하나 더 → 손님 부르기.
    private void LateAct()
    {
        HabitatWorldState state = _world.State;
        HabitatSettings settings = _world.Settings;
        bool ready = !state.Challenge.IsActive && HabitatChallengeRules.CooldownLeft(state) <= 0f;
        HabitatFacility growing = GrowingTeamFacility();
        if (growing != null)
        {
            int stage = TrainingStage(HabitatDuelRules.FacilityPower(settings, state.Workers, growing));
            if (stage > 0)
            {
                if (!ready) return;
                if (state.Mana < HabitatChallengeRules.Cost(settings, stage)) return;
                if (HabitatChallengeRules.Check(_world, growing, stage) == HabitatChallengeAvailability.Ready) Require(HabitatCommands.CallChallenge(_world, growing.Id, stage));
                return;
            }
        }

        bool allReady = AllTeamsReady();
        int lap = HabitatChallengeRules.NextLap(state, HabitatChallengeRules.FinalStage);
        if (allReady && CountTeams() >= lap)
        {
            int cost = HabitatChallengeRules.Cost(settings, HabitatChallengeRules.FinalStage, lap);
            if (!ready || state.Mana < cost) return;
            HabitatFacility start = HeroStart(lap);
            if (start != null && HabitatChallengeRules.Check(_world, start, HabitatChallengeRules.FinalStage) == HabitatChallengeAvailability.Ready)
            {
                Require(HabitatCommands.CallChallenge(_world, start.Id, HabitatChallengeRules.FinalStage));
                return;
            }

            if (_row.LateStop == null) _row.LateStop = "no hero route at lap " + lap + " t=" + Math.Round(state.Time / 60) + "m";
        }

        for (int i = 0; i < _teams.Count; i++) if (BuildTeam(_teams[i], 0)) return;
        if (allReady && !_noSpace && CountTeams() < lap)
        {
            bool flower = _teams.Count % 2 == 0;
            HabitatFacilityKind kind = flower ? HabitatFacilityKind.Plant : HabitatFacilityKind.Ore;
            int free = FindFreeFacility(kind);
            if (free < 0)
            {
                if (state.Mana < settings.FacilityCost) return;
                if (!TryPlaceKind(kind))
                {
                    _noSpace = true;
                    _row.LateStop = "no space for team " + (_teams.Count + 1) + " t=" + Math.Round(state.Time / 60) + "m";
                    return;
                }

                free = FindFreeFacility(kind);
            }

            _teams.Add(new Team { Kind = flower ? HabitatWorkerKind.Flower : HabitatWorkerKind.Golem, FacilityKind = kind, FacilityId = free });
            return;
        }

        if (state.Mana >= HabitatGradeRules.CallCost(settings, state.CallLevel)) Require(HabitatCommands.CallGuests(_world));
    }

    // 자라는 팀이 이길 수 있는(힘이 더 큰) 용사 말고 가장 높은 열린 단계. 없으면 0.
    private int TrainingStage(int power)
    {
        for (int stage = HabitatChallengeRules.FinalStage - 1; stage >= 1; stage--)
        {
            if (HabitatChallengeRules.IsUnlocked(_world.State, stage) && power > HabitatChallengeRules.Strength(_world.Settings, stage)) return stage;
        }

        return 0;
    }

    private int CountTeams() => _teams.Count;

    // 모든 팀이 3명이고 모두 진화했는가.
    private bool AllTeamsReady()
    {
        foreach (Team team in _teams)
        {
            if (team.FacilityId < 0) return false;
            if (_config.PowerReady)
            {
                if (TeamPower(team) <= HeroPower) return false;
                continue;
            }

            int evolved = 0;
            foreach (HabitatWorker worker in _world.State.Workers)
            {
                if (worker.FacilityId == team.FacilityId && worker.Kind == team.Kind && worker.Evolved) evolved++;
            }

            if (evolved < _world.Settings.WorkersPerFacility) return false;
        }

        return true;
    }

    // 용사 lap회차를 부를 시작 시설: 미리 본 길이 lap곳이고 모두 용사 힘보다 센 첫 시설.
    private HabitatFacility HeroStart(int lap)
    {
        int strength = HabitatChallengeRules.Strength(_world.Settings, HabitatChallengeRules.FinalStage);
        foreach (HabitatFacility facility in _world.State.Facilities)
        {
            if (HabitatDuelRules.FacilityPower(_world.Settings, _world.State.Workers, facility) <= strength) continue;
            HabitatChallengeRules.PredictRoute(_world, facility, lap, _route, _visited);
            if (_route.Count < lap) continue;
            bool strong = true;
            foreach (HabitatFacility stop in _route)
            {
                if (HabitatDuelRules.FacilityPower(_world.Settings, _world.State.Workers, stop) > strength) continue;
                strong = false;
                break;
            }

            if (strong) return facility;
        }

        return null;
    }

    private bool TryPlaceKind(HabitatFacilityKind kind)
    {
        for (int y = 0; y < _world.Map.Height - 1; y++)
        {
            for (int x = 0; x < _world.Map.Width - 1; x++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (!HabitatGridRules.CanPlace(_world.Map, _world.State.Facilities, _world.State.Decorations, kind, cell)) continue;
                Require(HabitatCommands.PlaceFacility(_world, kind, cell));
                return true;
            }
        }

        return false;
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
                if (!worker.Evolved && !HabitatWorkerRules.CanLevelUp(_world.Settings, _world.State, worker)) waiting = true;
            }

            // owner-power: 이미 용사보다 센 팀은 더 키우지 않는다.
            if (_config.PowerReady && members >= _world.Settings.WorkersPerFacility && TeamPower(team) > HeroPower) continue;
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
            if (!HabitatWorkerRules.CanLevelUp(_world.Settings, _world.State, worker)) continue;
            if (state.Mana >= HabitatWorkerRules.LevelUpCost(_world.Settings, worker) + reserve)
            {
                Require(HabitatCommands.LevelUpWorker(_world, worker.Id));
                if (_row.FirstLevelUp < 0) _row.FirstLevelUp = state.Time;
            }

            return true;
        }

        if (members >= _world.Settings.WorkersPerFacility) return false;
        int cost = HabitatWorkerRules.HireCost(_world.Settings, state.HiredCount);
        if (state.Mana < cost + reserve) return true;
        Require(HabitatCommands.HireWorker(_world, team.Kind));
        Require(HabitatCommands.AssignWorker(_world, state.Workers[state.Workers.Count - 1].Id, team.FacilityId));
        if (_row.FirstHire < 0) _row.FirstHire = state.Time;
        return true;
    }

    // 일꾼이 없는 그 종류의 시설 중 먼저 놓은 것.
    private int FreeFacility(HabitatFacilityKind kind)
    {
        int id = FindFreeFacility(kind);
        if (id < 0) throw new InvalidOperationException("No free facility for the next team.");
        return id;
    }

    private int FindFreeFacility(HabitatFacilityKind kind)
    {
        foreach (HabitatFacility facility in _world.State.Facilities)
        {
            if (facility.Kind != kind) continue;
            if (HabitatWorkerRules.CountAssigned(_world.State.Workers, facility.Id) == 0) return facility.Id;
        }

        return -1;
    }

    // 다음 목표의 행동 조건을 채우는 한 걸음. 마력을 모으는 중이면 true.
    private bool TryGoalAction(int reserve)
    {
        HabitatWorldState state = _world.State;
        int goal = state.GoalsDone + 1;
        if (goal > HabitatChallengeRules.GoalCount) return false;
        HabitatGoalAction action = HabitatChallengeRules.GoalAction(goal);
        if (HabitatChallengeRules.CountGoalAction(_world, action) >= HabitatChallengeRules.GoalActionNeed(goal))
        {
            // 첫 행동 조건을 채웠으면 둘째(목표 4 · 5 부르기)로 넘어간다.
            action = HabitatChallengeRules.GoalExtraAction(goal);
            if (HabitatChallengeRules.CountGoalAction(_world, action) >= HabitatChallengeRules.GoalExtraActionNeed(goal)) return false;
        }

        switch (action)
        {
            case HabitatGoalAction.DecorationKinds:
                return TryDecorate(reserve);
            case HabitatGoalAction.CallLevel:
                if (state.Mana >= HabitatGradeRules.CallCost(_world.Settings, state.CallLevel) + reserve) Require(HabitatCommands.CallGuests(_world));
                return true;
            case HabitatGoalAction.Upgrades:
                foreach (HabitatFacility facility in state.Facilities)
                {
                    if (TryUpgrade(facility.Id, reserve)) return true;
                }

                return false;
            default:
                return false;
        }
    }

    // 아직 놓지 않은 열린 장식 종류 중 가장 싼 것을 왼쪽 아래부터 놓을 수 있는 첫 칸에 놓는다(안 A "장식 종류 수").
    private bool TryDecorate(int reserve)
    {
        HabitatDecorationKind cheapest = HabitatDecorationKind.Candle;
        int cost = int.MaxValue;
        int placed = 0;
        foreach (HabitatDecoration decoration in _world.State.Decorations) placed |= 1 << (int)decoration.Kind;
        foreach (HabitatDecorationKind kind in (HabitatDecorationKind[])Enum.GetValues(typeof(HabitatDecorationKind)))
        {
            int price = HabitatCommands.DecorationCost(_world.Settings, kind);
            if ((placed & (1 << (int)kind)) != 0) continue;
            if (price <= 0 || price >= cost || !HabitatDecorationRules.IsOpen(_world.Settings, _world.Grade, kind)) continue;
            cheapest = kind;
            cost = price;
        }

        if (cost == int.MaxValue) return false;
        if (_world.State.Mana < cost + reserve) return true;
        for (int y = 0; y < _world.Map.Height; y++)
        {
            for (int x = 0; x < _world.Map.Width; x++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (!HabitatGridRules.CanPlaceDecoration(_world.Map, _world.State.Facilities, _world.State.Decorations, cell)) continue;
                HabitatCommandResult result = HabitatCommands.PlaceDecoration(_world, cheapest, cell);
                if (result == HabitatCommandResult.CannotPlaceHere) continue;
                Require(result);
                _row.Decorations++;
                return true;
            }
        }

        return false;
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

    private bool TryPlace()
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
                return true;
            }
        }

        if (_config.FacilityTarget <= 12) throw new InvalidOperationException("The policy could not place its next resource facility.");
        return false;
    }

    private void Require(HabitatCommandResult result)
    {
        if (result != HabitatCommandResult.Ok) throw new InvalidOperationException("Command rejected: " + result);
        _commands++;
        double time = _world.State.Time;
        _row.Commands[Bucket(time)]++;
        CommandMark(time);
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
