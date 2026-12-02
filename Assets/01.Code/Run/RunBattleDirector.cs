using System.Collections.Generic;
using System.Text;
using Code.Entities;
using Code.UI;
using Code.UI.Run;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Code.Run
{
    /// <summary>
    /// DungeonRun 씬의 목업 8안 화면 조립과 입력. 격자·예고 그림은 전용 뷰가 맡는다.
    /// 규칙(<see cref="RunBattle"/>)에 흐른 시간을 넘기고 방·사방 복도·문·입구 굴와 인물을 월드에, 장부·목표 막대·시간 조작·
    /// 부하 목록·정보 창은 HUD에 그린다. 조작: 부하(또는 목록 칸)를 누르고 방을 누르면 이동, 방 이름판 칸을 누르면 마력,
    /// Space·1·2로 멈춤·배속. 멈춘 채로도 명령할 수 있다.
    /// </summary>
    public class RunBattleDirector : MonoBehaviour
    {
        [SerializeField] private RunEncounterSO encounter;
        [SerializeField] private RunActor actorPrefab;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Transform worldRoot;
        [SerializeField] private RunHudView hud;
        [SerializeField] private RunSessionController session;
        [SerializeField] private RectTransform hudCanvas;
        [SerializeField] private RunRoomPanel[] roomPanels = System.Array.Empty<RunRoomPanel>();
        [SerializeField, Tooltip("평면도 타일·장치 그림. 비면 단색 도형으로 그린다.")] private RunFloorArtSO floorArt;
        [SerializeField, Tooltip("첫 판 안내. 비면 띄우지 않는다.")] private RunCoachView coach;
        [SerializeField, Tooltip("함정 발동 버튼. 첫 판 안내가 가리키고, 누르면 그 안내를 끝낸다.")] private RunTrapControlView trapControl;
        [SerializeField, Tooltip("ESC 설정 창. 떠 있는 동안 전투를 멈춘다.")] private SettingsScreenView settings;

        [SerializeField, Min(0.5f)] private float actorScale = 0.65f;
        [SerializeField, Min(0.3f), Tooltip("머리 위 표시 높이(인물 로컬 단위).")] private float headHeight = 1.1f;
        [SerializeField, Range(0f, 0.4f), Tooltip("왼쪽 부하 목록이 가리는 화면 몫.")] private float leftHudFraction = 0.12f;
        [SerializeField, Range(0f, 0.4f), Tooltip("위 HUD가 가리는 화면 몫.")] private float topHudFraction = 0.1f;
        // 런 길이를 늘리려고 1배속의 실제 속도를 낮췄다(2026-11-18 사용자 결정 "3/3/3 + 0.75배"). 2배 버튼은 이 값의 두 배다.
        [SerializeField, Range(0.25f, 1f), Tooltip("1배속일 때의 timeScale. 2배속은 이 값의 두 배다.")] private float baseTimeScale = 0.75f;

        private const float RefreshSeconds = 0.2f;
        private const float DownVisibleSeconds = 0.8f;

        private readonly List<RunActor> _actors = new();
        private readonly List<RunActorOverlay> _overlays = new();
        private readonly List<SpriteRenderer> _targetLines = new();
        private readonly List<Sprite> _faces = new();
        private readonly List<RunCombatant> _minions = new();
        private readonly Dictionary<Collider2D, RunCombatant> _actorByCollider = new();
        private readonly Dictionary<Collider2D, int> _roomByCollider = new();
        private readonly StringBuilder _text = new();
        private RunGridView _grid;
        private RunWorldPrimitives _drawing;
        private RunFloorArt _floorArt;
        private RunTelegraphView _telegraphs;
        private readonly Collider2D[] _pickHits = new Collider2D[32];
        private ContactFilter2D _pickFilter;
        private readonly List<RunCombatant> _visibleMinions = new();
        private System.Action<int>[] _pipHandlers;
        private int _shownWaiting = -1;
        private int _shownFloorEnemies = -1;
        private int[] _floorEnemies = System.Array.Empty<int>();
        private int[] _shownFloorCounts = System.Array.Empty<int>();
        private string[] _floorLabels = System.Array.Empty<string>();
        private bool[] _floorTrapReady = System.Array.Empty<bool>();
        private bool[] _shownTrapReady = System.Array.Empty<bool>();
        // 준비 화면 층 탭의 층별 부하 수. 준비 중에는 탭을 위험 면으로 바꾸지 않으므로 알림 칸은 늘 0이다.
        private int[] _floorMinions = System.Array.Empty<int>();
        private int[] _noFloorAlerts = System.Array.Empty<int>();
        private int[] _lastHealth;
        private int[] _lastStrikes;
        private int[] _lastGoal;
        private float[] _downSince;
        private bool[] _targeted;
        private RunBattle _battle;
        private PointerEventData _dropPointer;
        private readonly List<RaycastResult> _dropUiHits = new(32);
        private int _dragMinion = -1;
        private Vector2 _dragStart;
        private bool _dragging;
        private RunCombatant _selected;
        private RunCombatant _hovered;
        private int _infoRoom = -1;
        private int _hoveredRoom = -1;
        private bool _paused;
        private int _speed = 1;
        private Sprite _square;
        private Vector2Int _lastScreen;
        private float _refreshTimer;
        private int _shownGold = -1, _shownHeart = -1, _shownManaUse = -1, _shownManaCap = -1, _shownRemaining = -1, _shownSecond = -1;
        private RunBattleOutcome _shownOutcome = (RunBattleOutcome)(-1);
        private Transform _battleVisuals;
        private bool _shownCanContinue;
        private string _shownNextLabel;
        private string _infoTitle, _infoBody, _tooltipText;
        private RunCoachMemory _coachMemory;
        private System.Predicate<RunCoachStep> _coachDone;
        private System.Predicate<int> _coachRevived;

        private void Start()
        {
            if (encounter == null || actorPrefab == null || hud == null || session == null)
            {
                Debug.LogError("RunBattleDirector: 전투 구성·인물 프리팹·HUD 배선이 비었습니다.", this);
                enabled = false;
                return;
            }
            if (worldCamera == null) worldCamera = Camera.main;
            _drawing = new RunWorldPrimitives(worldRoot != null ? worldRoot : transform);
            _square = _drawing.Square;
            if (floorArt != null) _floorArt = new RunFloorArt(floorArt);
            _pickFilter = new ContactFilter2D().NoFilter();

            session.Prepare(encounter);
            _battle = session.Battle;
            _dropPointer = EventSystem.current != null ? new PointerEventData(EventSystem.current) : null;
            session.Started += OnBattleStarted;
            session.Prepared += OnBattleStarted;
            session.PlacementChanged += OnPlacementChanged;
            session.MinionSelected += OnPreparationSelected;
            session.MinionDropped += DropMinion;
            session.CrisisStarted += OnCrisisStarted;
            _paused = true;
            BuildBattleVisuals();
            FitCamera();
            BindPanels();
            hud.PauseClicked += TogglePause;
            hud.NextEncounterClicked += session.OpenNextEncounter;
            hud.SpeedClicked += SetSpeed;
            hud.RosterClicked += OnRosterClicked;
            hud.FloorClicked += OnFloorClicked;
            if (coach != null)
            {
                _coachMemory = new RunCoachMemory();
                _coachDone = _coachMemory.IsDone;
                _coachRevived = session.WasRevived;
            }
            ApplyFloorTabsMode();
            LayoutPanels();
            ApplyTime();
            RefreshSlow();
        }

        private void OnDestroy()
        {
            if (hud == null) return;
            if (session != null)
            {
                session.Started -= OnBattleStarted;
                session.Prepared -= OnBattleStarted;
                session.PlacementChanged -= OnPlacementChanged;
                session.MinionSelected -= OnPreparationSelected;
                session.MinionDropped -= DropMinion;
                session.CrisisStarted -= OnCrisisStarted;
            }
            hud.PauseClicked -= TogglePause;
            if (session != null) hud.NextEncounterClicked -= session.OpenNextEncounter;
            hud.SpeedClicked -= SetSpeed;
            hud.RosterClicked -= OnRosterClicked;
            hud.FloorClicked -= OnFloorClicked;
            if (_pipHandlers != null)
            {
                for (int i = 0; i < _pipHandlers.Length; i++)
                {
                    if (roomPanels[i] != null) roomPanels[i].PipClicked -= _pipHandlers[i];
                }
            }
            _drawing?.Dispose();
            _floorArt?.Dispose();
        }

        private void Update()
        {
            if (_battle == null) return;
            Vector2Int screen = new(Screen.width, Screen.height);
            if (screen != _lastScreen) LayoutPanels();

            // 설정 창이 떠 있는 동안은 전투를 흘리지 않고 Space·1·2도 받지 않는다(2026-11-12 사용자 승인).
            bool settingsOpen = settings != null && settings.IsOpen;
            if (!settingsOpen) HandleKeys();
            // 멈춤은 timeScale 0이라 흐른 시간이 0이다. 프레임이 끊겨도 한 번에 너무 많이 가지 않게 자른다.
            if (_battle.Outcome == RunBattleOutcome.Ongoing && !Code.UI.Popup.PopupController.IsOpen && !settingsOpen)
                session.Advance(Mathf.Min(Time.deltaTime, 0.1f * _speed));
            session.RefreshDisplay(Time.unscaledDeltaTime);
            HandlePointer();

            RefreshActors();
            _grid.Refresh();
            _grid.Tick(Time.deltaTime);
            _telegraphs.Refresh(Time.unscaledDeltaTime);
            RefreshFast();
            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = RefreshSeconds;
                RefreshSlow();
            }
        }

        // ── 입력 ──

        private void HandleKeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.spaceKey.wasPressedThisFrame) TogglePause();
            if (keyboard.digit1Key.wasPressedThisFrame) SetSpeed(1);
            if (keyboard.digit2Key.wasPressedThisFrame) SetSpeed(2);
        }

        private void OnBattleStarted()
        {
            RunBattle next = session.Battle;
            // 구역을 넘으면 방 배치(방 수·층 수)가 바뀌어 평면도부터 다시 만든다.
            bool rebuild = _battle.IsRaid != next.IsRaid || _actors.Count != next.Combatants.Count
                || _battle.Rooms.Count != next.Rooms.Count || _battle.FloorCount != next.FloorCount;
            for (int i = 0; !rebuild && i < next.Combatants.Count; i++)
                rebuild = _battle.Combatants[i].Definition != next.Combatants[i].Definition
                    || _battle.Combatants[i].Affinity != next.Combatants[i].Affinity;
            _battle = next;
            if (rebuild) BuildBattleVisuals();
            _grid.BindBattle(_battle);
            _grid.SetHighlights(null);
            _actorByCollider.Clear();
            _minions.Clear();
            for (int i = 0; i < _actors.Count; i++)
            {
                RunCombatant actor = _battle.Combatants[i];
                if (actor.IsDown)
                {
                    _actors[i].gameObject.SetActive(false);
                    _downSince[i] = float.NegativeInfinity;
                }
                else
                {
                    _actors[i].Bind(actor);
                    _actorByCollider[_actors[i].GetComponent<BoxCollider2D>()] = actor;
                    _downSince[i] = -1f;
                }
                _lastHealth[i] = actor.Health;
                _overlays[i].SetHealth(actor.Health / (float)actor.MaxHealth);
                _lastStrikes[i] = 0;
                _barrierSeen[i] = actor.BarrierBlockCount;
                if (_barrierFx[i] != null) _barrierFx[i].gameObject.SetActive(false);
                _lastGoal[i] = int.MinValue;
                if (actor.Side == RunSide.Minion) _minions.Add(actor);
            }
            _selected = null;
            _infoRoom = -1;
            _hovered = null;
            _hoveredRoom = -1;
            _tooltipText = null;
            hud.ShowTooltip(null, Vector2.zero);
            hud.ShowBanner(null);
            _shownOutcome = (RunBattleOutcome)(-1);
            _shownGold = _shownHeart = _shownManaUse = _shownManaCap = _shownRemaining = _shownSecond = -1;
            _shownFloorEnemies = _shownWaiting = -1;
            _telegraphs.BindBattle(_battle);
            _paused = session.IsPreparing;
            _speed = 1;
            ApplyFloorTabsMode();
            LayoutPanels();
            ApplyTime();
            RefreshActors();
            RefreshSlow();
        }

        private void OnPlacementChanged()
        {
            RefreshActors();
            RefreshSlow();
            _grid.Refresh();
        }

        private void OnPreparationSelected(int index)
        {
            _selected = _minions[index];
            // 카드를 누르면 그 부하가 놓인 층을 보인다(2026-12-01 사용자 승인). 다른 층에 둔 부하를 찾기 쉽게 한다.
            if (session.IsPreparing && !_battle.IsRaid)
            {
                int floor = PreparationFloor(_selected);
                if (floor != _grid.Floor) OnFloorClicked(floor);
            }
            RefreshActors();
        }

        private void DropMinion(int index, Vector2 point)
        {
            session.EndDrag();
            if (!session.IsPreparing) return;
            if (_dropPointer != null)
            {
                _dropPointer.position = point;
                _dropUiHits.Clear();
                EventSystem.current.RaycastAll(_dropPointer, _dropUiHits);
                if (_dropUiHits.Count > 0) return;
            }
            Pick(point, out _, out int room);
            if (room >= 0 && session.Place(index, room)) MarkCoach(RunCoachStep.MoveMinion);
        }

        private void HandlePreparationPointer(Mouse mouse, Vector2 point, bool overUi)
        {
            if (mouse.leftButton.wasPressedThisFrame && !overUi)
            {
                Pick(point, out RunCombatant actor, out int room);
                if (actor != null && actor.Side == RunSide.Minion)
                {
                    session.Select(actor.Id);
                    _dragMinion = actor.Id;
                    _dragStart = point;
                }
                else if (room >= 0 && _selected != null && session.Place(_selected.Id, room)) MarkCoach(RunCoachStep.MoveMinion);
            }
            if (_dragMinion < 0) return;
            if (mouse.leftButton.isPressed && (point - _dragStart).sqrMagnitude > 36f)
            {
                _dragging = true;
                session.Drag(point);
            }
            if (!mouse.leftButton.wasReleasedThisFrame) return;
            if (_dragging) DropMinion(_dragMinion, point);
            _dragMinion = -1;
            _dragging = false;
            session.EndDrag();
        }

        private void OnCrisisStarted()
        {
            _paused = true;
            ApplyTime();
            _grid.SetHighlights(session.Highlighted);
            session.LayoutCrisis(worldCamera, _grid);
            RefreshSlow();
        }

        private void HandlePointer()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pointer = mouse.position.ReadValue();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            if (session.IsPreparing)
            {
                HandlePreparationPointer(mouse, pointer, overUi);
                return;
            }
            RunCombatant hovered = null;
            int hoveredRoom = -1;
            if (!overUi) Pick(pointer, out hovered, out hoveredRoom);
            if (overUi)
            {
                hovered = null;
                hoveredRoom = -1;
            }
            if (hovered != _hovered || hoveredRoom != _hoveredRoom)
            {
                _hovered = hovered;
                _hoveredRoom = hoveredRoom;
                _tooltipText = Describe(hovered, hoveredRoom);
            }
            hud.ShowTooltip(_tooltipText, pointer);

            if (_battle.Outcome != RunBattleOutcome.Ongoing) return;
            if (mouse.rightButton.wasPressedThisFrame && !overUi)
            {
                _selected = null;
                _infoRoom = -1;
                RefreshSlow();
                return;
            }
            if (!mouse.leftButton.wasPressedThisFrame || overUi) return;
            if (hovered != null && hovered.Side == RunSide.Minion)
            {
                _selected = hovered;
                _infoRoom = -1;
            }
            else if (hoveredRoom >= 0)
            {
                if (_selected == null) _infoRoom = hoveredRoom;
                else
                {
                    bool entryHeld = RunEntryGuardRules.IsHeld(_battle, _battle.EntryRoom);
                    if (!_battle.HasRoomFor(hoveredRoom, _selected)) session.Notify(RunSessionController.RoomFullNotice(_battle.RoomCapacity));
                    else if (_battle.OrderMove(_selected, hoveredRoom))
                    {
                        MarkCoach(RunCoachStep.SendMinion);
                        session.PlayLog?.Event("이동 명령", $"{_selected.Definition.DisplayName} → {session.RoomName(hoveredRoom)}{(_paused ? " (멈춤 중)" : string.Empty)}", _battle.Elapsed);
                        // 입구 첫 방의 마지막 부하를 빼는 명령이면 매번 알린다(2026-11-17 사용자 목업 승인 A, 첫 판 안내와 달리 경고라 끝나지 않는다).
                        if (!_battle.IsRaid && entryHeld && !RunEntryGuardRules.IsHeld(_battle, _battle.EntryRoom))
                            session.Notify("입구 첫 방이 비면 적이 지나갑니다");
                    }
                }
            }
            RefreshSlow();
        }

        /// <summary>마우스 아래의 인물(먼저)과 방. 인물이 방 위에 겹쳐 있다.</summary>
        private void Pick(Vector2 pointer, out RunCombatant combatant, out int room)
        {
            combatant = null;
            room = -1;
            Vector3 world = worldCamera.ScreenToWorldPoint(pointer);
            int count = Physics2D.OverlapPoint(world, _pickFilter, _pickHits);
            for (int i = 0; i < count; i++)
            {
                Collider2D hit = _pickHits[i];
                if (_actorByCollider.TryGetValue(hit, out RunCombatant c) && c.IsOnField) combatant ??= c;
                else if (_roomByCollider.TryGetValue(hit, out int r)) room = r;
            }
        }

        private void OnRosterClicked(int index)
        {
            if (index < 0 || index >= _visibleMinions.Count || !_visibleMinions[index].IsActive) return;
            _selected = _visibleMinions[index];
            _infoRoom = -1;
            RefreshSlow();
        }

        private void OnPipClicked(int room, int pip)
        {
            if (_battle.Outcome != RunBattleOutcome.Ongoing) return;
            int current = _battle.Rooms[room].Mana;
            int wanted = current == pip + 1 ? pip : pip + 1;
            if (session.ChangeMana(room, wanted) && wanted > 0 && room == session.TrapRoom)
                MarkCoach(RunCoachStep.PowerTrap);
            _grid.Refresh();
            RefreshSlow();
        }

        private void TogglePause()
        {
            if (session.IsPreparing || session.IsResult) return;
            if (session.IsCrisis) { session.Resume(); _grid.SetHighlights(null); RefreshSlow(); }
            _paused = !_paused;
            if (_paused) MarkCoach(RunCoachStep.Pause);
            session.PlayLog?.Pause(_paused, _battle.Elapsed);
            ApplyTime();
        }

        private void SetSpeed(int speed)
        {
            if (session.IsPreparing || session.IsResult) return;
            // 위기는 계속 조작으로만 닫는다. 배속 버튼으로 건너뛰지 않는다.
            if (session.IsCrisis) return;
            int before = _speed;
            _speed = Mathf.Clamp(speed, 1, 2);
            // 멈춘 상태에서 배속을 고르면 재개한다(2026-12-01 사용자 결정 "지금대로"). 멈춰 있지 않았으면 멈춤 기록을 남기지 않는다.
            if (_paused) session.PlayLog?.Pause(false, _battle.Elapsed);
            _paused = false;
            if (_speed != before) session.PlayLog?.Event("배속", _speed + "배", _battle.Elapsed);
            ApplyTime();
        }

        /// <summary>멈춤·배속을 timeScale로 건다. 그림 애니메이션도 함께 멈춘다(프로젝트 기본 timeScale은 0이다).</summary>
        private void ApplyTime()
        {
            Time.timeScale = session.IsPreparing || _paused ? 0f : _speed * baseTimeScale;
            hud.ShowTimeControls(!session.IsPreparing && _paused, _speed);
        }

        // ── 평면도 ──

        private void BuildBattleVisuals()
        {
            if (_battleVisuals != null)
            {
                _battleVisuals.gameObject.SetActive(false);
                Destroy(_battleVisuals.gameObject);
            }
            _actors.Clear();
            _faces.Clear();
            _overlays.Clear();
            _targetLines.Clear();
            _minions.Clear();
            _actorByCollider.Clear();
            _roomByCollider.Clear();
            _battleVisuals = new GameObject("BattleVisuals").transform;
            _battleVisuals.SetParent(worldRoot != null ? worldRoot : transform, false);
            _grid = new RunGridView(_battle, _drawing, _battleVisuals, _roomByCollider, _floorArt);
            _grid.SetPrisonerLook(PrisonerSprite, actorScale);
            BuildActors();
            _telegraphs = new RunTelegraphView(_battle, _grid, _drawing, _actors, _battleVisuals);
        }

        private Vector3 PathToWorld(RunPosition position) => _grid.ToWorld(position);
        private float RoomTopY(int room) => _grid.RoomRect(room).yMax;
        // 함정 조작·상성 띠를 걷어 아래 몫을 줄였다(2026-11-10 사용자 C 목업 승인). 원정은 아래 줄 방 이름을 방 밑에 달아 조금 더 둔다.
        private void FitCamera() => _grid.FitCamera(worldCamera, session.IsPreparing ? 0.23f : leftHudFraction, topHudFraction,
            session.IsPreparing ? 0.04f : _battle.IsRaid ? 0.09f : 0.06f);

        private int ActorFloor(RunCombatant actor) => _battle.Rooms[actor.Position.IsAtEntrance ? _battle.EntryRoom : actor.Position.IsInRoom
            ? actor.Position.Room : _battle.Links[actor.Position.Link].From].Floor;

        // 층간 복도 위의 인물은 잇는 두 층 어느 쪽을 보든 그 반 칸에 보인다(2026-12-01 사용자 결정 "반 칸 복도 + 표지").
        private bool OnShownFloor(RunCombatant actor) => _grid.IsVisible(actor.Position);

        private bool FloorCountsChanged()
        {
            for (int f = 0; f < _floorEnemies.Length; f++)
                if (_floorEnemies[f] != _shownFloorCounts[f] || _floorTrapReady[f] != _shownTrapReady[f]) return true;
            return false;
        }

        // 준비 중 부하는 아직 전투 자리에 서지 않았으므로 배치한 방의 층으로 본다.
        private int PreparationFloor(RunCombatant minion) => _battle.Rooms[session.Deployment.RoomOf(minion.Id)].Floor;

        /// <summary>준비 화면 층 탭에 "n층 · 부하 k"를 적는다(2026-12-01 사용자 결정). 쓰러진 부하는 세지 않는다.</summary>
        private void RefreshPreparationFloors()
        {
            if (_battle.FloorCount <= 1) return;
            bool changed = _shownFloorEnemies < 0;
            System.Array.Clear(_floorMinions, 0, _floorMinions.Length);
            for (int i = 0; i < _minions.Count; i++)
                if (!_minions[i].IsDown) _floorMinions[PreparationFloor(_minions[i])]++;
            for (int f = 0; f < _floorMinions.Length; f++)
                if (_floorMinions[f] != _shownFloorCounts[f]) changed = true;
            if (!changed) return;
            // 0은 "그렸음"이다. 층을 바꾸거나 준비·전투가 바뀌면 -1로 되돌려 다시 그린다.
            _shownFloorEnemies = 0;
            for (int f = 0; f < _floorMinions.Length; f++)
            {
                _shownFloorCounts[f] = _floorMinions[f];
                _floorLabels[f] = $"{f + 1}층 · 부하 {_floorMinions[f]}";
            }
            hud.ShowFloors(_floorLabels, _noFloorAlerts, _grid.Floor, _battle.FloorCount);
        }

        private void ApplyFloorTabsMode() => hud.SetFloorTabsPreparing(session.IsPreparing, _battle.IsRaid ? 1 : _battle.FloorCount);

        private void OnFloorClicked(int floor)
        {
            if (floor < 0 || floor >= _battle.FloorCount) return;
            hud.ShowFloorNotice(string.Empty);
            _grid.ShowFloor(floor);
            session.ShowTrapOnFloor(floor);
            _shownFloorEnemies = -1;
            LayoutPanels();
            RefreshSlow();
        }

        private void BuildActors()
        {
            int count = _battle.Combatants.Count;
            _lastHealth = new int[count];
            _lastStrikes = new int[count];
            _barrierSeen = new int[count];
            _barrierFx = new SpriteRenderer[count];
            _barrierFxTime = new float[count];
            _barrierFrames ??= _floorArt != null ? _floorArt.SpritesOf(_floorArt.Data.BarrierBlockFrames) : System.Array.Empty<Sprite>();
            _lastGoal = new int[count];
            _downSince = new float[count];
            _targeted = new bool[count];
            foreach (RunCombatant combatant in _battle.Combatants)
            {
                RunActor actor = Instantiate(actorPrefab, _battleVisuals);
                actor.name = $"Actor_{combatant.Id}_{combatant.Definition.DisplayName}";
                actor.transform.localScale = Vector3.one * actorScale;
                actor.transform.position = ActorPosition(combatant);
                actor.Bind(combatant);
                BoxCollider2D hitBox = actor.GetComponent<BoxCollider2D>();
                if (hitBox == null)
                {
                    hitBox = actor.gameObject.AddComponent<BoxCollider2D>();
                    hitBox.size = new Vector2(0.6f, 0.9f);
                    hitBox.offset = new Vector2(0f, 0.45f);
                }
                _actorByCollider[hitBox] = combatant;
                _actors.Add(actor);

                GameObject overlayRoot = new("Overlay");
                overlayRoot.transform.SetParent(actor.transform, false);
                RunActorOverlay overlay = overlayRoot.AddComponent<RunActorOverlay>();
                // 그림 사각형에는 위쪽 여백이 커서 경계로 재면 표시가 머리에서 떠 버린다. 실제 머리 높이에 맞춘 값을 쓴다.
                overlay.Build(_square, combatant.Side == RunSide.Minion, actor.HeadHeight(headHeight) + 0.08f, _drawing.Dot, RunVisualPalette.Affinity(combatant.Affinity));
                _overlays.Add(overlay);
                _faces.Add(FaceOf(combatant));
                if (combatant.Side == RunSide.Minion && _barrierFrames.Length > 0) _barrierFx[combatant.Id] = BuildBarrierFx(actor);

                for (int dash = 0; dash < 6; dash++)
                {
                    SpriteRenderer line = Quad($"TargetLine_{combatant.Id}_{dash}", Vector3.zero, Vector2.one, HudPalette.TargetLine, 35);
                    line.gameObject.SetActive(false);
                    _targetLines.Add(line);
                }

                _lastHealth[combatant.Id] = combatant.Health;
                _lastStrikes[combatant.Id] = combatant.StrikeCount;
                _lastGoal[combatant.Id] = int.MinValue;
                _downSince[combatant.Id] = -1f;
                if (combatant.Side == RunSide.Minion) _minions.Add(combatant);
            }
        }

        private void BindPanels()
        {
            _pipHandlers = new System.Action<int>[roomPanels.Length];
            for (int i = 0; i < roomPanels.Length && i < _battle.Rooms.Count; i++)
            {
                if (roomPanels[i] == null) continue;
                int room = i;
                _pipHandlers[i] = pip => OnPipClicked(room, pip);
                roomPanels[i].PipClicked += _pipHandlers[i];
            }
        }

        private static Sprite FaceOf(RunCombatant combatant)
        {
            CharacterAnimationSetSO set = combatant.Definition.ResolveAnimationSet();
            if (set == null) return null;
            Sprite[] frames = set.GetFrames(CharacterClip.Idle);
            return frames != null && frames.Length > 0 ? frames[0] : null;
        }

        private SpriteRenderer Quad(string name, Vector3 position, Vector2 size, Color color, int order) =>
            _drawing.Quad(name, position, size, color, order, _battleVisuals);

        // ── 이름판 자리 ──

        private void LayoutPanels()
        {
            _lastScreen = new Vector2Int(Screen.width, Screen.height);
            if (_battle == null || hudCanvas == null || worldCamera == null) return;
            FitCamera();
            for (int i = 0; i < roomPanels.Length; i++)
            {
                RunRoomPanel panel = roomPanels[i];
                if (panel == null) continue;
                bool used = i < _battle.Rooms.Count && _battle.Rooms[i].Floor == _grid.Floor;
                panel.gameObject.SetActive(used);
                if (!used) continue;
                if (panel.Footer != null) panel.Footer.gameObject.SetActive(false);
                Rect rect = _grid.RoomRect(i);
                // 원정 진지 아래 줄 방은 위로 난 복도에 이름이 걸려 걷는 부하를 가리므로 방 아래에 단다(2026-11-10 사용자 목업 승인).
                bool below = _battle.IsRaid && HasVerticalLink(i, true) && !HasVerticalLink(i, false);
                Place(panel.Header, new Vector3(rect.center.x - (i == _battle.EntryRoom ? 2.7f : 0f), below ? rect.yMin - 0.15f : rect.yMax + 1.2f, 0f), rect.width);
            }
            session.LayoutCrisis(worldCamera, _grid);
            // 함정 조작은 아래 띠 대신 함정 방 오른쪽 위에 붙인다(2026-11-10 사용자 C 목업 승인).
            if (session.TrapPanel != null && session.TrapRoom >= 0 && session.TrapRoom < _battle.Rooms.Count
                && _battle.Rooms[session.TrapRoom].Floor == _grid.Floor)
            {
                Rect trap = _grid.RoomRect(session.TrapRoom);
                PlaceCorner(session.TrapPanel, new Vector3(trap.xMax + 0.25f, trap.yMax, 0f));
            }
            Place(hud.EntryWaitingRect, _grid.EntranceOutside + new Vector3(2.1f, 0.5f, 0f), 3.8f);
            // "밖에서 대기"는 굴 입구가 있는 층을 볼 때만 보인다(2026-12-01 사용자 결정).
            if (hud.EntryWaitingRect != null)
                hud.EntryWaitingRect.gameObject.SetActive(_battle.Rooms[_battle.EntryRoom].Floor == _grid.Floor);
        }

        /// <summary>월드 점에 패널의 왼쪽 위 모서리를 맞춘다. 크기는 그대로 둔다.</summary>
        private void PlaceCorner(RectTransform rect, Vector3 world)
        {
            Vector2 screen = worldCamera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hudCanvas, screen, null, out Vector2 local);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = local;
        }

        private bool HasVerticalLink(int room, bool above)
        {
            float y = _grid.RoomRect(room).center.y;
            foreach (RunLink link in _battle.Links)
            {
                int other = link.From == room ? link.To : link.To == room ? link.From : -1;
                if (other < 0 || _battle.Rooms[other].Floor != _battle.Rooms[room].Floor) continue;
                float otherY = _grid.RoomRect(other).center.y;
                if (above ? otherY > y + 0.01f : otherY < y - 0.01f) return true;
            }
            return false;
        }

        /// <summary>월드 점을 HUD 좌표로 옮겨 띠의 위 가장자리를 맞추고, 너비를 방 너비에 맞춘다.</summary>
        private void Place(RectTransform rect, Vector3 world, float width)
        {
            if (rect == null) return;
            Vector2 screen = worldCamera.WorldToScreenPoint(world);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hudCanvas, screen, null, out Vector2 local);
            Vector2 edge = worldCamera.WorldToScreenPoint(world + new Vector3(width * 0.5f - 0.1f, 0f, 0f));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(hudCanvas, edge, null, out Vector2 localEdge);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = local;
            rect.sizeDelta = new Vector2((localEdge.x - local.x) * 2f, rect.sizeDelta.y);
        }

        // ── 매 프레임 ──

        /// <summary>
        /// 같은 자리에 선 인물이 겹치지 않게 번호로 조금씩 비켜 세운다. 입구 밖에서 기다리는 적은 굴 옆에 간격을 두고 줄을 선다.
        /// </summary>
        private RunPosition DisplayPosition(RunCombatant actor) => session.IsPreparing && actor.Side == RunSide.Minion
            ? _battle.CenterOf(session.Deployment.RoomOf(actor.Id)) : actor.Position;

        private Vector3 ActorPosition(RunCombatant combatant)
        {
            if (combatant.IsActive && !combatant.HasEntered)
            {
                int waiting = 0;
                for (int i = 0; i < _battle.Combatants.Count; i++)
                {
                    RunCombatant other = _battle.Combatants[i];
                    if (other.Id < combatant.Id && other.IsActive && !other.HasEntered && !other.IsInfiltrator) waiting++;
                }
                return _grid.EntranceOutside + new Vector3(-0.7f - waiting * 0.7f, 1.1f, 0f);
            }
            Vector3 world = PathToWorld(DisplayPosition(combatant));
            int rank = 0;
            int neighbors = 1;
            for (int i = 0; i < _battle.Combatants.Count; i++)
            {
                RunCombatant other = _battle.Combatants[i];
                if (other == combatant || !other.IsOnField || ActorFloor(other) != ActorFloor(combatant)) continue;
                if ((PathToWorld(DisplayPosition(other)) - world).sqrMagnitude > 0.12f) continue;
                neighbors++;
                if (other.Id < combatant.Id) rank++;
            }
            float spread = neighbors > 1 ? (rank / (float)(neighbors - 1) - 0.5f) * 0.8f : 0f;
            RunPosition position = DisplayPosition(combatant);
            bool vertical = position.IsAtEntrance || (position.IsInRoom ? position.Axis == RunAxis.Vertical : _battle.Links[position.Link].IsVertical);
            if (position.IsInRoom)
                return world + new Vector3(spread, neighbors > 1 ? (rank % 2 == 0 ? -0.22f : 0.22f) : 0f, 0f);
            return world + (vertical ? Vector3.right : Vector3.up) * spread;
        }

        private void RefreshActors()
        {
            IReadOnlyList<RunCombatant> all = _battle.Combatants;
            for (int i = 0; i < all.Count; i++) _targeted[i] = false;

            for (int i = 0; i < all.Count; i++)
            {
                RunCombatant c = all[i];
                RunActor actor = _actors[i];
                RunActorOverlay overlay = _overlays[i];

                if (c.IsDown && _downSince[i] == -1f) _downSince[i] = Time.time;
                // 심장 침투 적은 입구 줄에 서지 않고 나타날 때까지 숨긴다.
                bool shownFloor = session.IsPreparing && c.Side == RunSide.Minion ? PreparationFloor(c) == _grid.Floor : OnShownFloor(c);
                bool visible = (!session.IsPreparing || c.Side == RunSide.Minion) && shownFloor && (c.IsActive || (c.IsDown && Time.time - _downSince[i] < DownVisibleSeconds))
                    && !(c.IsInfiltrator && !c.HasEntered) && !IsFoggedIntruder(c);
                if (actor.gameObject.activeSelf != visible) actor.gameObject.SetActive(visible);

                int change = c.Health - _lastHealth[i];
                if (change != 0)
                {
                    // 감옥에서 잡힌 적은 피해 숫자 대신 "포획"을 띄운다.
                    if (c.IsCaptured && c.Health <= 0) overlay.PopText(CaptureText, HudPalette.Info);
                    else overlay.PopNumber(change);
                    actor.ShowHealth(c.Health);
                    overlay.SetHealth(c.Health / (float)c.MaxHealth);
                    _lastHealth[i] = c.Health;
                }
                if (!visible)
                {
                    HideTargetLine(i);
                    continue;
                }

                Vector3 position = ActorPosition(c);
                actor.transform.position = position;
                actor.FaceTowards(c.Facing);

                if (c.StrikeCount != _lastStrikes[i])
                {
                    _lastStrikes[i] = c.StrikeCount;
                    actor.PlayAttack();
                }
                TickBarrierFx(c, i);

                SkillReadiness(c, overlay);
                overlay.SetSelected(c == _selected);
                if (c.Side == RunSide.Intruder)
                {
                    // 목표 글은 마우스를 올린 적에만 단다(2026-11-12 사용자 목업 승인 "전투 중 고정 글" 줄이기).
                    int goal = c == _hovered && c.IsOnField ? (c.IsEscaping ? -2 : _battle.GoalRoomOf(c)) : -1;
                    if (goal != _lastGoal[i])
                    {
                        _lastGoal[i] = goal;
                        overlay.SetIntent(goal >= 0 ? $"→ {RunBattleText.RoomName(_battle.Rooms[goal].Kind)}" : goal == -2 ? "→ 굴 출구" : string.Empty, c.Id % 2 == 1);
                    }
                }
                ShowTargetLine(c, i);
            }
            for (int i = 0; i < all.Count; i++) _overlays[i].SetTargeted(_targeted[i]);
        }

        private static void SkillReadiness(RunCombatant c, RunActorOverlay overlay)
        {
            if (c.Definition.Skill == null || !c.IsOnField)
            {
                overlay.SetSkill(-1f);
                return;
            }
            float ratio = c.SkillCooldownTotal > 0f ? 1f - c.SkillCooldownLeft / c.SkillCooldownTotal : 1f;
            overlay.SetSkill(ratio);
        }

        /// <summary>적이 노리는 부하에 붉은 선과 표시를 단다.</summary>
        private void ShowTargetLine(RunCombatant c, int index)
        {
            RunCombatant target = c.Target;
            bool show = c.Side == RunSide.Intruder && c.IsOnField && target != null && target.IsOnField
                && OnShownFloor(c) && OnShownFloor(target)
                && (c.Activity == RunActionKind.Attack || c.Activity == RunActionKind.Skill);
            if (!show)
            {
                HideTargetLine(index);
                return;
            }
            _targeted[target.Id] = true;
            float lift = headHeight * actorScale * 0.75f;
            Vector3 from = _actors[index].transform.position + Vector3.up * lift;
            Vector3 to = _actors[target.Id].transform.position + Vector3.up * lift;
            for (int dash = 0; dash < 6; dash++)
            {
                SpriteRenderer line = _targetLines[index * 6 + dash];
                if (!line.gameObject.activeSelf) line.gameObject.SetActive(true);
                RunWorldPrimitives.Stretch(line.transform, Vector3.Lerp(from, to, dash / 6f), Vector3.Lerp(from, to, (dash + 0.55f) / 6f), 0.035f);
            }
        }

        private void HideTargetLine(int index)
        {
            for (int dash = 0; dash < 6; dash++)
            {
                GameObject line = _targetLines[index * 6 + dash].gameObject;
                if (line.activeSelf) line.SetActive(false);
            }
        }

        /// <summary>값이 바뀐 것만 다시 쓴다(장부·목표 막대·시계·결과·정보 창 자리).</summary>
        private void RefreshFast()
        {
            int manaUse = _battle.ManaInUse;
            if (_battle.VaultGold != _shownGold || _battle.HeartHealth != _shownHeart || manaUse != _shownManaUse
                || _battle.ManaCapacity != _shownManaCap)
            {
                if (_shownHeart >= 0 && _battle.HeartHealth < _shownHeart && worldCamera != null)
                    worldCamera.transform.DOShakePosition(0.25f, new Vector3(0.15f, 0.1f, 0f)).SetUpdate(true).SetLink(worldCamera.gameObject);
                _shownGold = _battle.VaultGold;
                _shownHeart = _battle.HeartHealth;
                _shownManaUse = manaUse;
                _shownManaCap = _battle.ManaCapacity;
                // 방 수·"다 못 켬"은 준비 화면이 이미 알려 줘서 전투 중 위 띠에서는 뺀다(2026-11-10 사용자 목업 승인).
                // 심장은 2/3·1/3 아래에서 색이 바뀐다(2026-11-25 UI 점검). 숫자는 그대로라 색만으로 읽지 않아도 된다.
                string heart = RunSessionController.TintHealth($"심장 {_shownHeart}/{_battle.Settings.HeartHealth}", _shownHeart, _battle.Settings.HeartHealth);
                hud.ShowLedger($"금화 {_shownGold}   {heart}   마력 {_shownManaUse}/{_shownManaCap}");
            }

            int total = 0, remaining = 0, waiting = 0;
            if (_floorEnemies.Length != _battle.FloorCount)
            {
                _floorEnemies = new int[_battle.FloorCount];
                _shownFloorCounts = new int[_battle.FloorCount];
                _floorLabels = new string[_battle.FloorCount];
                _floorTrapReady = new bool[_battle.FloorCount];
                _shownTrapReady = new bool[_battle.FloorCount];
                _floorMinions = new int[_battle.FloorCount];
                _noFloorAlerts = new int[_battle.FloorCount];
                _shownFloorEnemies = -1;
            }
            System.Array.Clear(_floorEnemies, 0, _floorEnemies.Length);
            // 보지 않는 층의 함정이 지금 쏠 수 있으면 그 층 탭에 알린다(2026-12-01 사용자 결정 "보는 층 함정만").
            System.Array.Clear(_floorTrapReady, 0, _floorTrapReady.Length);
            if (_battle.FloorCount > 1)
                for (int r = 0; r < _battle.Rooms.Count; r++)
                    if (_battle.Rooms[r].Kind == RunRoomKind.Trap && _battle.Rooms[r].Floor != _grid.Floor && _battle.CanActivateTrap(r))
                        _floorTrapReady[_battle.Rooms[r].Floor] = true;
            for (int i = 0; i < _battle.Combatants.Count; i++)
            {
                RunCombatant c = _battle.Combatants[i];
                if (c.Side != RunSide.Intruder) continue;
                total++;
                if (c.IsActive && !c.HasEntered && !c.IsInfiltrator) waiting++;
                if (c.IsActive) remaining++;
                if (c.IsOnField) _floorEnemies[ActorFloor(c)]++;
            }
            int onFloor = _floorEnemies[_grid.Floor];
            _grid.RefreshFloorLinks();
            if (waiting != _shownWaiting)
            {
                _shownWaiting = waiting;
                hud.ShowEntryWaiting($"밖에서 대기 {waiting}");
            }
            if (remaining != _shownRemaining)
            {
                _shownRemaining = remaining;
                hud.ShowGoal(_battle.IsRaid ? $"원정 · 진지 대장 처치 · 남은 적 {remaining}/{total}"
                    : $"침입 파티 · 남은 적 {remaining}/{total}", total > 0 ? remaining / (float)total : 0f);
            }

            if (session.IsPreparing)
            {
                if (!_battle.IsRaid) RefreshPreparationFloors();
            }
            else if (_battle.IsRaid)
            {
                if (onFloor != _shownFloorEnemies)
                {
                    _shownFloorEnemies = onFloor;
                    // 원정 진지는 본진의 층이 아니라 "진지"로 적는다.
                    hud.ShowFloor($"진지 · 적 {onFloor}", _grid.Floor, _battle.FloorCount);
                }
            }
            else if (onFloor != _shownFloorEnemies || FloorCountsChanged())
            {
                _shownFloorEnemies = onFloor;
                // 모든 층 탭에 적 수를 보인다(2026-12-01 사용자 결정 "모든 층에 적 수").
                for (int f = 0; f < _floorEnemies.Length; f++)
                {
                    _shownFloorCounts[f] = _floorEnemies[f];
                    _shownTrapReady[f] = _floorTrapReady[f];
                    _floorLabels[f] = _floorTrapReady[f] ? $"{f + 1}층 · 적 {_floorEnemies[f]} · 함정" : $"{f + 1}층 · 적 {_floorEnemies[f]}";
                }
                hud.ShowFloors(_floorLabels, _floorEnemies, _grid.Floor, _battle.FloorCount);
            }
            int second = Mathf.FloorToInt(_battle.Elapsed);
            if (second != _shownSecond)
            {
                _shownSecond = second;
                float seconds = _battle.Settings.TimeLimitSeconds;
                int limit = float.IsInfinity(seconds) ? 0 : Mathf.RoundToInt(seconds);
                hud.ShowClock(limit == 0 ? $"{second / 60:00}:{second % 60:00}"
                    : $"{second / 60:00}:{second % 60:00} / {limit / 60:00}:{limit % 60:00}");
            }

            // 버튼 글이 바뀌어도(구역을 넘기면 "2구역으로" → "구역 지도") 결과 띠를 다시 그린다. 글은 고정 문자열이다.
            if (_battle.Outcome != _shownOutcome || _shownCanContinue != session.CanPrepareNext || !ReferenceEquals(_shownNextLabel, session.NextLabel))
            {
                _shownOutcome = _battle.Outcome;
                _shownCanContinue = session.CanPrepareNext;
                _shownNextLabel = session.NextLabel;
                hud.ShowBanner(BuildResultText(), _shownCanContinue, _shownNextLabel, session.NextBlocked);
            }

            if (_selected != null && !_selected.IsActive) _selected = null;
            Vector2 anchor = Vector2.zero;
            if (_selected != null && !session.IsPreparing)
                anchor = worldCamera.WorldToScreenPoint(_actors[_selected.Id].transform.position + new Vector3(0.4f, headHeight * actorScale, 0f));
            else if (_infoRoom >= 0)
                anchor = worldCamera.WorldToScreenPoint(new Vector3(_grid.RoomRect(_infoRoom).xMax, RoomTopY(_infoRoom), 0f));
            float health = _selected != null ? _selected.Health / (float)_selected.MaxHealth : -1f;
            float skill = -1f;
            if (_selected != null && _selected.Definition.Skill != null)
                skill = _selected.SkillCooldownTotal > 0f ? 1f - _selected.SkillCooldownLeft / _selected.SkillCooldownTotal : 1f;
            hud.ShowInfo(!session.IsPreparing && (_selected != null || _infoRoom >= 0) ? _infoTitle : null, _infoBody, health, skill, anchor);
        }

        // ── 가려진 원정(2026-12-02 사용자 결정 "감시실", 목업 "가") ──
        // 감시실이 고장 난 채 시작한 원정은 부하가 있는 방과 옆방만 보인다. 안 보이는 방은 검은 막·이름 "?"이고 그 안과 복도의 적을 숨긴다.
        private const string HiddenRoomTitle = "?";

        private bool IsRoomHidden(int room) => _battle.RaidFogged && !_battle.IsRaidRoomVisible(room);

        private bool IsFoggedIntruder(RunCombatant c)
        {
            if (!_battle.RaidFogged || c.Side != RunSide.Intruder) return false;
            int room = _battle.RoomOf(c);
            if (room >= 0) return IsRoomHidden(room);
            int link = c.Position.Link;
            if (link < 0 || link >= _battle.Links.Count) return false;
            return IsRoomHidden(_battle.Links[link].From) && IsRoomHidden(_battle.Links[link].To);
        }

        // 방 이름판 제목: 2레벨 이상이면 이름 뒤에 금빛 레벨 숫자(2026-12-02 사용자 목업 "가"). 방·레벨이 바뀔 때만 글을 만든다.
        private string[] _plateTitle;
        private int[] _plateTitleKey;

        private string PlateTitle(int index)
        {
            if (IsRoomHidden(index)) return HiddenRoomTitle;
            if (_plateTitle == null || _plateTitle.Length != _battle.Rooms.Count)
            {
                _plateTitle = new string[_battle.Rooms.Count];
                _plateTitleKey = new int[_battle.Rooms.Count];
            }
            int level = _battle.IsRaid ? 1 : _battle.Rooms[index].Level;
            int key = (_battle.IsRaid ? 1000 : 0) + (int)_battle.Rooms[index].Kind * 10 + level;
            if (_plateTitle[index] == null || _plateTitleKey[index] != key)
            {
                string name = session.RoomName(index);
                _plateTitle[index] = level > 1 ? $"{name} {HudPalette.Paint(level.ToString(), HudPalette.Accent)}" : name;
                _plateTitleKey[index] = key;
            }
            return _plateTitle[index];
        }

        /// <summary>글이 많이 드는 표시(방 이름판·부하 목록·정보 창 글·설명 카드)는 0.2초마다 다시 쓴다.</summary>
        private void RefreshSlow()
        {
            for (int i = 0; i < _battle.Rooms.Count && i < roomPanels.Length; i++)
            {
                if (roomPanels[i] == null) continue;
                RunRoom room = _battle.Rooms[i];
                (string status, Color color) = IsRoomHidden(i) ? (string.Empty, HudPalette.TextMuted) : PlateStatus(room);
                float fill = room.HasSystem ? room.Durability / room.MaxDurability
                    : room.Kind == RunRoomKind.Heart ? _battle.HeartHealth / (float)_battle.Settings.HeartHealth : 1f;
                bool showBar = room.HasSystem || room.Kind == RunRoomKind.Heart;
                // 방벽의 찬 칸. 준비 중에 넣은 칸은 전투를 시작할 때 가득 차므로 마력 칸 수로 보인다.
                int charged = room.Kind != RunRoomKind.MagicBarrier || _battle.IsRaid ? -1
                    : session.IsPreparing ? room.Mana : room.BarrierCharges;
                roomPanels[i].Show(PlateTitle(i), status, color, fill, showBar, room.Mana, room.MaxMana, charged);
            }

            _visibleMinions.Clear();
            for (int i = 0; i < _minions.Count; i++)
                if (ActorFloor(_minions[i]) == _grid.Floor) _visibleMinions.Add(_minions[i]);
            for (int i = 0; i < hud.RosterCapacity; i++)
            {
                if (i >= _visibleMinions.Count)
                {
                    hud.ShowRosterCard(i, false, null, null, null, 0f, false, false, HudPalette.TextMuted);
                    continue;
                }
                RunCombatant m = _visibleMinions[i];
                string danger = session.DangerLabel(m.Id);
                // 자리는 평면도에서 보이므로 카드에는 위험·쓰러짐일 때만 적는다(2026-11-12 사용자 목업 승인).
                string place = danger ?? (m.IsDown ? "쓰러짐" : string.Empty);
                hud.ShowRosterCard(i, true, _faces[m.Id], m.Definition.DisplayName, place, m.Health / (float)m.MaxHealth,
                    m == _selected || danger != null, m.IsDown, RunVisualPalette.Affinity(m.Affinity));
            }

            if (_selected != null)
            {
                _infoTitle = _selected.Definition.DisplayName;
                _infoBody = MinionInfo(_selected);
            }
            else if (_infoRoom >= 0)
            {
                _infoTitle = session.RoomName(_infoRoom);
                _infoBody = RoomInfo(_infoRoom);
            }
            if (_hovered != null || _hoveredRoom >= 0) _tooltipText = Describe(_hovered, _hoveredRoom);
            RefreshCoach();
        }

        /// <summary>첫 판 안내 하나를 골라 누를 곳에 띄운다(2026-11-12 사용자 목업 승인, 한 번 해 보면 다시 안 뜸).</summary>
        private void RefreshCoach()
        {
            // 튜토리얼은 본편 첫 판 안내 기록을 건드리지 않고 자기 단계만 보인다.
            if (coach != null && session.Tutorial != null)
            {
                RefreshTutorialCoach(session.Tutorial);
                return;
            }
            if (coach == null || _coachMemory == null) return;
            // 함정 안내는 버튼을 누를 때가 아니라 실제로 터졌을 때 끝낸다. 예약이 재개 때 취소되면 안내가 남는다(2026-11-25 사용자 결정 A).
            if (_battle != null && _battle.TrapActivations > 0 && !_coachDone(RunCoachStep.FireTrap)) _coachMemory.MarkDone(RunCoachStep.FireTrap);
            RunCoachHint hint = RunCoachRules.Pick(_battle, session.IsPreparing, session.TrapRoom, _coachDone, _coachRevived, _paused);
            bool roomShown = hint.Room >= 0 && _battle.Rooms[hint.Room].Floor == _grid.Floor;
            switch (hint.Step)
            {
                case RunCoachStep.PowerTrap when roomShown && hint.Room < roomPanels.Length && roomPanels[hint.Room] != null
                    && roomPanels[hint.Room].TryGetManaScreenRect(out Rect pips):
                    coach.Show("구슬 눌러 함정 켜기", pips);
                    return;
                // 예약해 둔 동안에는 다시 누르라고 하지 않는다.
                case RunCoachStep.FireTrap when roomShown && trapControl != null && !session.IsTrapQueued:
                    coach.Show("지금 누르기", trapControl.ActivateRect);
                    return;
                case RunCoachStep.SendMinion when roomShown:
                    // 부하를 고르기 전에는 가장 가까운 부하 카드를, 고른 뒤에는 보낼 방을 가리킨다.
                    if (_selected != null && _selected.IsActive)
                    {
                        coach.Show(session.RoomName(hint.Room) + " 누르기", ScreenRectOf(_grid.RoomRect(hint.Room)));
                        return;
                    }
                    int card = _visibleMinions.IndexOf(hint.Minion);
                    if (card < 0) break;
                    coach.Show("부하 누르고 → " + session.RoomName(hint.Room) + " 누르기", hud.RosterCardRect(card));
                    return;
                case RunCoachStep.MoveMinion when hint.Minion != null:
                    coach.Show("끌어서 자리 옮기기", session.PreparationCard(hint.Minion.Id));
                    return;
                case RunCoachStep.Pause:
                    coach.Show("급하면 멈추고 명령", hud.PauseRect);
                    return;
            }
            coach.Hide();
        }

        // 본편 첫 판 안내 기록. 튜토리얼에서 한 조작은 본편 안내를 끝내지 않는다(기록이 따로다).
        private void MarkCoach(RunCoachStep step)
        {
            if (session.Tutorial == null) _coachMemory?.MarkDone(step);
        }

        /// <summary>튜토리얼 단계 안내(2026-11-25 사용자 승인 안). 아직 하지 않은 첫 조작 하나를 누를 곳에 띄운다.</summary>
        private void RefreshTutorialCoach(RunTutorialProgress tutorial)
        {
            // 전투가 끝나면 결과 창이 할 일을 대신 보인다. 멈춤 안내가 결과 위에 남았다(2026-11-26 플레이 확인).
            if (_battle == null || session.IsResult)
            {
                coach.Hide();
                return;
            }
            int trap = session.TrapRoom;
            int vault = _battle.VaultRoom;
            tutorial.Observe(_battle, session.IsPreparing, _paused, trap, vault);
            switch (tutorial.Current)
            {
                case RunTutorialStep.PowerTrap when trap >= 0 && trap < roomPanels.Length && roomPanels[trap] != null
                    && roomPanels[trap].TryGetManaScreenRect(out Rect pips):
                    coach.Show("구슬 눌러 함정 켜기", pips);
                    return;
                case RunTutorialStep.StartBattle when session.PreparationStartRect != null:
                    // 화면 오른쪽 끝 버튼이라 길면 잘렸다(2026-11-25 플레이 확인).
                    coach.Show("전투 시작 누르기", session.PreparationStartRect);
                    return;
                case RunTutorialStep.Pause when _battle.Elapsed >= RunTutorialProgress.PauseHintSeconds:
                    coach.Show("도적이 곧 옵니다 · Space로 멈추기", hud.PauseRect);
                    return;
                case RunTutorialStep.SendToVault when vault >= 0:
                    // 부하를 고르기 전에는 금고에 가장 가까운 근접 부하 카드를, 고른 뒤에는 금고를 가리킨다.
                    if (_selected != null && _selected.IsActive)
                    {
                        coach.Show("금고 누르기", ScreenRectOf(_grid.RoomRect(vault)));
                        return;
                    }
                    RunCombatant guard = TutorialVaultGuard(vault);
                    int card = guard != null ? _visibleMinions.IndexOf(guard) : -1;
                    if (card < 0) break;
                    coach.Show(guard.Definition.DisplayName + " 누르고 → 금고 누르기", hud.RosterCardRect(card));
                    return;
                case RunTutorialStep.Resume:
                    coach.Show("Space로 다시 흐르게", hud.PauseRect);
                    return;
                case RunTutorialStep.FireTrap when trapControl != null && !session.IsTrapQueued && !session.IsPreparing:
                    if (_battle.CanActivateTrap(trap) && _battle.TrapInboundThiefCount(trap) > 0)
                        coach.Show("금고 가는 도적 · 지금 누르기", trapControl.ActivateRect);
                    else
                        coach.Show("도적이 함정 방에 오면 발동", trapControl.Panel);
                    return;
            }
            coach.Hide();
        }

        // 금고로 보낼 부하: 금고에 가장 가까운 근접 부하(기본 배치에서는 가운데의 해골 검사).
        private RunCombatant TutorialVaultGuard(int vault)
        {
            RunCombatant best = null;
            float bestDistance = float.PositiveInfinity;
            RunPosition center = _battle.CenterOf(vault);
            foreach (RunCombatant minion in _battle.Combatants)
            {
                if (minion.Side != RunSide.Minion || !minion.IsOnField || minion.Definition.IsRanged) continue;
                float distance = _battle.Distance(minion.Position, center);
                if (distance >= bestDistance) continue;
                best = minion;
                bestDistance = distance;
            }
            return best;
        }

        private Rect ScreenRectOf(Rect world)
        {
            Vector2 min = worldCamera.WorldToScreenPoint(new Vector3(world.xMin, world.yMin, 0f));
            Vector2 max = worldCamera.WorldToScreenPoint(new Vector3(world.xMax, world.yMax, 0f));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private string BuildResultText()
        {
            // 원정 결과도 침입 결과처럼 큰 제목과 작은 줄로 나눈다. 한 줄로 두면 결과 띠 폭을 넘었다(2026-11-16 한 판 점검 3번).
            if (session.IsRaidNode)
                return session.RaidResult switch
                {
                    RunDemoRoute.Result.Victory => "<size=24>원정 성공</size>\n<size=18>생존 부하 귀환·모두 회복 · 정예전 마력 +1</size>",
                    RunDemoRoute.Result.Retreat => "<size=24>원정 후퇴</size>\n<size=18>귀환 완료</size>",
                    RunDemoRoute.Result.Defeat => "<size=24>원정 실패</size>",
                    _ when !_battle.IsRaid => "원정 준비",
                    _ => _battle.IsRaidRetreating ? "원정 · 입구로 후퇴 중" : "원정 · 진지 대장 처치",
                };
            if (_battle.Outcome == RunBattleOutcome.Ongoing) return null;
            string title = session.Tutorial != null ? "튜토리얼 끝"
                : _battle.Outcome == RunBattleOutcome.Defeat ? "심장이 무너졌습니다"
                : $"침입 {session.EncounterNumber}/{RunBattleFlow.EncounterLimit} 방어 성공";
            // 금고 밖에서 쓰러진 도적과 함께 잃은 금화도 미회수로 센다(2026-11-23).
            int unrecoveredGold = _battle.LostThiefGold;
            int survivors = 0, downed = 0;
            foreach (RunCombatant actor in _battle.Combatants)
            {
                if (actor.Side == RunSide.Intruder) unrecoveredGold += actor.CarriedGold;
                else if (actor.IsActive) survivors++;
                else if (actor.IsDown) downed++;
            }
            string result = $"<size=24>{title}</size>\n<size=18>미회수 금화 {unrecoveredGold} · 심장 {_battle.HeartHealth}/{_battle.Settings.HeartHealth} · 생존 부하 {survivors}</size>";
            // 첫 판 보호로 쓰러진 부하가 돌아온다는 것을 결과에서 바로 알린다(2026-11-23).
            if (_battle.Outcome == RunBattleOutcome.Victory && downed > 0 && session.FirstBattleProtected && session.Tutorial == null)
                result += $"\n<size=18>첫 판 보호 · 쓰러진 부하 {downed}명은 체력 1로 돌아옴</size>";
            return result;
        }

        private string MinionInfo(RunCombatant m)
        {
            RunCombatantSO d = m.Definition;
            _text.Clear();
            _text.Append(RunBattleText.Activity(_battle, m)).Append('\n');
            _text.Append($"체력 {m.Health}/{m.MaxHealth} · 공격 {d.Attack} · {_battle.AttackInterval(m):0.#}초마다");
            if (d.Skill != null)
                _text.Append('\n').Append(m.IsSkillReady ? $"{d.Skill.DisplayName} 준비됨" : $"{d.Skill.DisplayName} {m.SkillCooldownLeft:0.0}초 뒤");
            // 사용법 줄은 뺐다(2026-11-12 사용자 선택 "같이 줄이기").
            return _text.ToString();
        }

        /// <summary>정보 창의 방 글: 상태 한 줄과 내구·마력 한 줄(사용법·함정 피해 줄은 2026-11-12 사용자 선택으로 뺐다).</summary>
        private string RoomInfo(int index)
        {
            RunRoom room = _battle.Rooms[index];
            (string status, Color _) = RoomStatus(room);
            _text.Clear();
            _text.Append(status);
            if (room.HasSystem) _text.Append($"\n내구 {Mathf.CeilToInt(room.Durability)}/{room.MaxDurability} · 마력 {room.Mana}/{room.MaxMana}");
            return _text.ToString();
        }

        /// <summary>마우스 설명 카드: 두 줄(2026-11-12 사용자 선택 "두 줄짜리 작은 카드").</summary>
        private string Describe(RunCombatant combatant, int room)
        {
            if (combatant != null)
            {
                _text.Clear();
                _text.Append($"<b>{combatant.Definition.DisplayName}</b> · 체력 {combatant.Health}/{combatant.MaxHealth}\n");
                _text.Append(RunBattleText.Activity(_battle, combatant));
                return _text.ToString();
            }
            if (room < 0) return null;
            RunRoom r = _battle.Rooms[room];
            (string status, Color _) = RoomStatus(r);
            _text.Clear();
            _text.Append("<b>").Append(session.RoomName(room)).Append("</b>");
            if (!string.IsNullOrEmpty(status)) _text.Append(" · ").Append(status);
            if (r.HasSystem) _text.Append($"\n내구 {Mathf.CeilToInt(r.Durability)}/{r.MaxDurability} · 마력 {r.Mana}/{r.MaxMana}");
            return _text.ToString();
        }

        private bool ControlledDoorBroken(int room)
        {
            foreach (RunDoor door in _battle.Doors)
            {
                if (door.ControllerRoom == room && door.IsBrokenOpen) return true;
            }
            return false;
        }

        // 방을 치는 적(공병·방 목표 적)이 있으면 이름판에 붉게 보인다(2026-11-11 목업 A안 승인).
        private bool IsRoomUnderAttack(int roomIndex)
        {
            foreach (RunCombatant actor in _battle.Combatants)
                if (actor.IsOnField && actor.Side == RunSide.Intruder && actor.Activity == RunActionKind.AttackRoom && _battle.RoomOf(actor) == roomIndex)
                    return true;
            return false;
        }

        /// <summary>
        /// 방 이름판에는 이상할 때만 상태를 단다(고장·공격·끊김·꺼짐·문 부서짐). 켜짐·쿨·심장 체력·금고 금화·입구 안내는
        /// 막대·위 장부·함정 판이 이미 보여 줘서 뺐다(2026-11-12 사용자 목업 승인). 자세한 상태는 방을 눌러 본다.
        /// </summary>
        private (string, Color) PlateStatus(RunRoom room)
        {
            if (_battle.IsRaid) return (string.Empty, HudPalette.TextMuted);
            if (room.HasSystem && room.IsBroken) return ("고장", HudPalette.Danger);
            if (room.HasSystem && IsRoomUnderAttack(room.Index)) return ("공격받는 중", HudPalette.Danger);
            if (room.Index == _battle.EntryRoom && TryEntryGuardStatus(out string guard, out Color guardColor))
                return (guard, guardColor);
            if (!room.HasSystem) return (string.Empty, HudPalette.TextMuted);
            if (room.Kind == RunRoomKind.Prison) return PrisonStatus();
            // 마력 칸이 없는 시설(감시실·전송 방)은 꺼지지 않는다.
            if (!room.UsesMana) return (string.Empty, HudPalette.TextMuted);
            if (room.Mana > 0 && !_battle.IsConnected(room.Index)) return ("끊김", HudPalette.Warn);
            if (room.Mana == 0) return ("꺼짐", HudPalette.TextMuted);
            if (room.Kind == RunRoomKind.DoorControl && ControlledDoorBroken(room.Index)) return ("문 부서짐", HudPalette.Warn);
            if (room.Kind == RunRoomKind.MagicBarrier) return (BarrierStatus(room), HudPalette.Info);
            return (string.Empty, HudPalette.TextMuted);
        }

        // ── 마법 방벽 방패 거품(2026-12-01 사용자 결정 "방패 거품") ──
        // 부하마다 하나를 미리 만들어 두고, 방벽이 그 부하의 피격을 막을 때마다 장면을 처음부터 한 번 돈다. 멈춤 중에는 멈춘다.
        private const float BarrierFxLift = 0.45f;
        private const int BarrierFxOrder = 40;
        private Sprite[] _barrierFrames;
        private int[] _barrierSeen;
        private SpriteRenderer[] _barrierFx;
        private float[] _barrierFxTime;

        private SpriteRenderer BuildBarrierFx(RunActor actor)
        {
            SpriteRenderer fx = new GameObject("BarrierFx").AddComponent<SpriteRenderer>();
            fx.transform.SetParent(actor.transform, false);
            fx.transform.position = actor.transform.position + Vector3.up * BarrierFxLift;
            fx.transform.localScale = Vector3.one * (_floorArt.Data.BarrierBlockScale / Mathf.Max(0.01f, actorScale));
            fx.sprite = _barrierFrames[0];
            fx.sortingOrder = BarrierFxOrder;
            fx.gameObject.SetActive(false);
            return fx;
        }

        private void TickBarrierFx(RunCombatant c, int i)
        {
            SpriteRenderer fx = _barrierFx[i];
            if (fx == null) return;
            if (c.BarrierBlockCount != _barrierSeen[i])
            {
                _barrierSeen[i] = c.BarrierBlockCount;
                _barrierFxTime[i] = 0f;
                fx.gameObject.SetActive(true);
            }
            if (!fx.gameObject.activeSelf) return;
            int frame = (int)(_barrierFxTime[i] / _floorArt.Data.BarrierBlockFrameSeconds);
            if (frame >= _barrierFrames.Length)
            {
                fx.gameObject.SetActive(false);
                return;
            }
            fx.sprite = _barrierFrames[frame];
            _barrierFxTime[i] += Time.deltaTime;
        }

        // ── 굴 감옥 이름판(2026-12-02 사용자 결정 "가"): "포로 n/2", 가득이면 노란 "포로 가득" ──
        // 목업의 "포로 2/2 · 가득"은 이름판 글 칸(75px)보다 길어(96px) 잘려서 줄였다.
        // 정원은 감옥 레벨로 2~4다(2026-12-02 방 레벨). 글은 [정원][포로 수]로 한 번만 만든다.
        private string[][] _prisonText;
        private const string CaptureText = "포획";

        private (string, Color) PrisonStatus()
        {
            int capacity = _battle.PrisonCapacity;
            _prisonText ??= new string[RunBattleSettings.MaxPrisonCapacity + 1][];
            if (_prisonText[capacity] == null)
            {
                _prisonText[capacity] = new string[capacity + 1];
                for (int n = 0; n < capacity; n++) _prisonText[capacity][n] = $"포로 {n}/{capacity}";
                _prisonText[capacity][capacity] = "포로 가득";
            }
            int prisoners = Mathf.Clamp(_battle.Prisoners, 0, capacity);
            return (_prisonText[capacity][prisoners], prisoners >= capacity ? HudPalette.Warn : HudPalette.TextMuted);
        }

        // 우리 안 포로 그림(2026-12-02 사용자 결정 "잡힌 적 그대로"): 이번 전투 인물 → 구역 자산의 침입자 순으로 이름을 찾는다.
        // 이름이 없는(예전 저장) 포로와 못 찾은 이름은 도적 그림으로 그린다.
        private Sprite PrisonerSprite(string displayName)
        {
            if (!string.IsNullOrEmpty(displayName))
            {
                foreach (RunCombatant c in _battle.Combatants)
                    if (c.Side == RunSide.Intruder && c.Definition.DisplayName == displayName) return IdleSprite(c.Definition);
                for (RunEncounterSO sector = encounter; sector != null; sector = sector.NextSector)
                    foreach (RunIntruderEntry entry in sector.Party)
                        if (entry.Combatant != null && entry.Combatant.DisplayName == displayName) return IdleSprite(entry.Combatant);
            }
            RunCombatantSO fallback = null;
            foreach (RunIntruderEntry entry in encounter.Party)
            {
                if (entry.Combatant == null) continue;
                if (fallback == null || entry.Combatant.IntruderRole == RunIntruderRole.Thief) fallback = entry.Combatant;
                if (entry.Combatant.IntruderRole == RunIntruderRole.Thief) break;
            }
            return fallback != null ? IdleSprite(fallback) : null;
        }

        private static Sprite IdleSprite(RunCombatantSO definition) => definition.ResolveAnimationSet()?.FirstIdleFrame;

        // ── 마법 방벽 이름판(2026-12-01 사용자 결정 "글 + 점 색") ──
        // "방벽 1 · 4초"(다음 칸까지 남은 초, 올림), 가득이면 "방벽 2". 준비 중에는 넣은 칸이 차서 시작하므로 마력 칸 수다.
        private string[] _barrierText;
        private int[] _barrierKey;

        private string BarrierStatus(RunRoom room)
        {
            int i = room.Index;
            if (_barrierText == null || _barrierText.Length != _battle.Rooms.Count)
            {
                _barrierText = new string[_battle.Rooms.Count];
                _barrierKey = new int[_battle.Rooms.Count];
                for (int k = 0; k < _barrierKey.Length; k++) _barrierKey[k] = -1;
            }
            int charges = session.IsPreparing ? room.Mana : room.BarrierCharges;
            int seconds = charges >= room.Mana ? 0 : Mathf.CeilToInt(_battle.BarrierRechargeSeconds(room) - room.BarrierProgress);
            int key = charges * 1000 + seconds;
            if (_barrierKey[i] != key)
            {
                _barrierKey[i] = key;
                _barrierText[i] = seconds > 0 ? $"방벽 {charges} · {seconds}초" : $"방벽 {charges}";
            }
            return _barrierText[i];
        }

        /// <summary>
        /// 입구 첫 방 이름판 글. 준비 화면에서는 늘 규칙을 알리고, 전투 중에는 방이 빌 때만 경고한다
        /// (2026-11-17 사용자 목업 승인 "A + B", 이 방을 비우면 적이 함정 방에 묶이지 않는다).
        /// </summary>
        private bool TryEntryGuardStatus(out string text, out Color color)
        {
            // 준비 중에는 옮긴 자리가 배치에만 있다(2026-11-19 화면 확인에서 비워도 "적을 막는 방"으로 나옴).
            bool held = session.IsPreparing
                ? RunEntryGuardRules.IsHeld(session.Deployment, _battle, _battle.EntryRoom)
                : RunEntryGuardRules.IsHeld(_battle, _battle.EntryRoom);
            if (session.IsPreparing)
            {
                // 이름판 한 줄은 한글 6~7자까지 들어간다. 자세한 말은 비우는 순간의 한 줄 알림이 한다(2026-11-17 플레이 확인 뒤 "짧은 문구로").
                text = held ? "적을 막는 방" : "빔 · 적 통과";
                color = held ? HudPalette.TextMuted : HudPalette.Warn;
                return true;
            }
            text = null;
            color = HudPalette.TextMuted;
            if (held || _battle.Outcome != RunBattleOutcome.Ongoing) return false;
            text = "빔 · 적 통과";
            color = HudPalette.Warn;
            return true;
        }

        private (string, Color) RoomStatus(RunRoom room)
        {
            switch (room.Kind)
            {
                case RunRoomKind.Entrance: return ("적이 들어오는 곳", HudPalette.TextMuted);
                case RunRoomKind.Heart: return ($"체력 {_battle.HeartHealth}", HudPalette.Danger);
                case RunRoomKind.Vault: return ($"금화 {_battle.VaultGold}", HudPalette.Accent);
            }
            if (room.IsBroken) return ("고장", HudPalette.Danger);
            if (IsRoomUnderAttack(room.Index)) return ("공격받는 중", HudPalette.Danger);
            if (room.Kind == RunRoomKind.Prison) return PrisonStatus();
            if (!room.UsesMana) return ("켜짐", HudPalette.Gain);
            if (room.Mana > 0 && !_battle.IsConnected(room.Index)) return ("끊김", HudPalette.Warn);
            if (room.Mana == 0) return ("꺼짐", HudPalette.TextMuted);
            if (room.Kind == RunRoomKind.Trap && room.TrapCooldown > 0f)
                return ($"쿨 {Mathf.CeilToInt(room.TrapCooldown)}초", HudPalette.Warn);
            if (room.Kind == RunRoomKind.Trap) return ("켜짐", HudPalette.Gain);
            if (room.Kind == RunRoomKind.DoorControl && ControlledDoorBroken(room.Index))
                return ("문 부서짐", HudPalette.Warn);
            return ("켜짐", HudPalette.Gain);
        }
    }
}
