using System.Collections.Generic;
using Code.Audio;
using Code.Habitat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 채집 던전 화면의 판단(프레젠터). 필드 클릭을 노드 · 시설 고르기, 놓기 · 옮기기, 슬라임 들이기 · 옮기기로 바꾸고 창 버튼이 부를 조작을 모은다.
    /// 노드를 누르면 설치 버튼 쪽지가, 야영지를 누르면 야영지 패널이 뜬다(R9). 오른쪽 창은 하나만 열리고 열려 있어도 시간은 흐른다(K2-1).
    /// 뷰는 여기 값을 그리고 공개 함수만 부른다. 조작 자체는 HabitatCommands가 검사 · 적용한다.
    /// </summary>
    public sealed class HabitatPlayController : MonoBehaviour
    {
        [SerializeField] private HabitatDirector director;
        [SerializeField] private Camera fieldCamera;
        [SerializeField] private HabitatCameraController cameraController;

        private HabitatPlayMode _mode;
        private HabitatFacilityKind _placeKind;
        private HabitatWorkerKind _hireKind;
        private HabitatDecorationKind _decorationKind;
        private int _selectedFacilityId = -1;
        private int _selectedNode = -1;
        private int _movingWorkerId = -1;
        private HabitatSideWindow _window;
        private bool _settingsOpen;
        private bool _pressStartedOverUi;
        private bool _hasHover;
        private Vector2Int _hoverCell;
        private Vector2Int _hoverOrigin;
        private bool _hoverValid;
        private int _validatedStamp;
        private Vector2Int _validatedOrigin = new Vector2Int(int.MinValue, int.MinValue);
        private HabitatPlayMode _validatedMode;
        private HabitatFacilityKind _validatedKind;
        private bool _validatedResult;
        private int _validatedMovingId = -1;
        private string _notice = string.Empty;
        private int _noticeVersion;
        private readonly List<HabitatFacility> _route = new List<HabitatFacility>();
        private readonly List<int> _routeVisited = new List<int>();
        private int _routeKey = int.MinValue;
        private int _routeRequestedFrame = -10;
        private readonly HabitatSoundCues _sounds = new HabitatSoundCues();

        public HabitatDirector Director => director;
        public HabitatWorld World => director.World;
        public HabitatPlayMode Mode => _mode;
        public Camera FieldCamera => fieldCamera;
        public HabitatCameraController CameraController => cameraController;

        /// <summary>놓거나 옮기려는 시설 종류.</summary>
        public HabitatFacilityKind PlaceKind => _placeKind;

        /// <summary>들이기 모드에서 들일 일꾼 종류.</summary>
        public HabitatWorkerKind HireKind => _hireKind;

        public bool SettingsOpen => _settingsOpen;
        public HabitatSideWindow Window => _window;

        /// <summary>고른 노드(설치 쪽지 · 설치 패널 · 야영지 패널의 대상). 없으면 -1.</summary>
        public int SelectedNode => _selectedNode;

        /// <summary>야영지 노드(입구가 있는 노드).</summary>
        public int CampNode => World.Map.NodeOf(World.Map.Entry);

        /// <summary>설치 쪽지를 띄울 노드. 모드 · 창 · 시설 고르기 중에는 -1이다.</summary>
        public int PopupNode => _mode == HabitatPlayMode.None && _window == HabitatSideWindow.None && _selectedFacilityId < 0 && !_settingsOpen
            && _selectedNode >= 0 && _selectedNode != CampNode ? _selectedNode : -1;

        /// <summary>옮길 칸을 고르는 중인 일꾼. 아니면 -1.</summary>
        public int MovingWorkerId => _mode == HabitatPlayMode.MoveWorker ? _movingWorkerId : -1;

        /// <summary>칸 그리드를 그리는 모드인가(R9).</summary>
        public bool ShowsGrid => _mode != HabitatPlayMode.None;

        /// <summary>놓기 · 옮기기처럼 2×2 판정이 필요한 모드인가.</summary>
        public bool IsPlacing => _mode == HabitatPlayMode.Place || _mode == HabitatPlayMode.Move;

        /// <summary>장식을 놓거나 치우는 모드인가. 한 칸 판정이다.</summary>
        public bool IsDecorating => _mode == HabitatPlayMode.PlaceDecoration || _mode == HabitatPlayMode.ClearDecoration;

        /// <summary>놓으려는 장식 종류.</summary>
        public HabitatDecorationKind DecorationKind => _decorationKind;
        public bool HasHover => _hasHover;
        public Vector2Int HoverCell => _hoverCell;
        public Vector2Int HoverOrigin => _hoverOrigin;
        public bool HoverValid => _hoverValid;

        /// <summary>조작이 막혔을 때 한 줄 알림(R10, 2026-12-10 사용자 "아무것도 바뀌지 않고 한 줄 알림"). 알림 뷰가 판 번호로 새 글을 안다.</summary>
        public string Notice => _notice;
        public int NoticeVersion => _noticeVersion;

        /// <summary>고른 시설. 치워졌거나 고르지 않았으면 null.</summary>
        public HabitatFacility SelectedFacility => World.FindFacility(_selectedFacilityId);

        /// <summary>옮기는 중인 시설(판정에서 빼고 본다). 옮기기가 아니면 -1.</summary>
        public int MovingFacilityId => _mode == HabitatPlayMode.Move ? _selectedFacilityId : -1;

        public bool CanAfford(int cost) => HabitatCommands.CanAfford(World, cost);

        /// <summary>설치 패널에서 버섯밭 · 수정 광맥을 고른다. 칸 그리드가 그려진다.</summary>
        public void BeginPlace(HabitatFacilityKind kind)
        {
            if (_settingsOpen) return;
            _window = HabitatSideWindow.None;
            _hasHover = false;
            _mode = HabitatPlayMode.Place;
            _placeKind = kind;
            _selectedFacilityId = -1;
        }

        /// <summary>설치 패널에서 일꾼 종류를 고른다. 노드 칸을 누르면 들이면서 가장 가까운 시설에 붙인다(R10).</summary>
        public void BeginHireSlime(HabitatWorkerKind kind = HabitatWorkerKind.Slime)
        {
            if (_settingsOpen) return;
            _hireKind = kind;
            _window = HabitatSideWindow.None;
            _hasHover = false;
            _mode = HabitatPlayMode.HireSlime;
            _selectedFacilityId = -1;
        }

        /// <summary>설치 창 장식 탭에서 장식을 고른다. 빈 바닥 칸을 누르면 결제하고 놓는다.</summary>
        public void BeginPlaceDecoration(HabitatDecorationKind kind)
        {
            if (_settingsOpen) return;
            _decorationKind = kind;
            _window = HabitatSideWindow.None;
            _hasHover = false;
            _mode = HabitatPlayMode.PlaceDecoration;
            _selectedFacilityId = -1;
        }

        /// <summary>설치 창 장식 탭의 치우기. 필드의 장식을 누르면 치운다(환불 없음).</summary>
        public void BeginClearDecoration()
        {
            if (_settingsOpen) return;
            _window = HabitatSideWindow.None;
            _hasHover = false;
            _mode = HabitatPlayMode.ClearDecoration;
            _selectedFacilityId = -1;
        }

        public void BeginMoveSelected()
        {
            HabitatFacility facility = SelectedFacility;
            if (_settingsOpen || facility == null || World.IsInUse(facility) || World.IsChallengeLocked(facility.Id)) return;
            _window = HabitatSideWindow.None;
            _hasHover = false;
            _mode = HabitatPlayMode.Move;
            _placeKind = facility.Kind;
        }

        /// <summary>일꾼을 옮길 노드 칸을 필드에서 고르게 한다(시설 패널 · 야영지 일꾼 목록의 옮기기).</summary>
        public void BeginMoveWorker(int workerId)
        {
            if (_settingsOpen || World.FindWorker(workerId) == null) return;
            _window = HabitatSideWindow.None;
            _selectedFacilityId = -1;
            _hasHover = false;
            _mode = HabitatPlayMode.MoveWorker;
            _movingWorkerId = workerId;
        }

        public void CancelMode()
        {
            _mode = HabitatPlayMode.None;
            _hasHover = false;
        }

        /// <summary>고른 노드의 설치 패널을 연다.</summary>
        public void OpenInstall()
        {
            if (_settingsOpen || _selectedNode < 0) return;
            CancelMode();
            _selectedFacilityId = -1;
            _window = HabitatSideWindow.Install;
        }

        public void CloseWindow() => _window = HabitatSideWindow.None;

        /// <summary>쪽지 · 창을 모두 접고 노드 고르기를 푼다.</summary>
        public void ClearNode()
        {
            _selectedNode = -1;
            _window = HabitatSideWindow.None;
        }

        /// <summary>잠긴 노드를 마력으로 연다(R6).</summary>
        public HabitatCommandResult OpenNode(int node)
        {
            HabitatCommandResult result = HabitatCommands.OpenNode(World, node);
            HabitatSoundCues.Command(result, GameSfxCue.OpenNode);
            if (result == HabitatCommandResult.NotEnoughMana) Tell("마력이 모자랍니다");
            else if (result == HabitatCommandResult.NodeLocked) Tell("앞 노드를 먼저 여세요");
            return result;
        }

        public int NodeOpenCost => HabitatCommands.NodeOpenCost(World.Settings, World.State.NodesOpened);

        public HabitatCommandResult CallGuests()
        {
            HabitatCommandResult result = HabitatCommands.CallGuests(World);
            HabitatSoundCues.Command(result, GameSfxCue.CallGuests);
            return result;
        }

        /// <summary>손님 유치 방침을 바꾼다(무료 · 즉시). 단추 소리는 공통 딸깍으로 충분해 따로 내지 않는다.</summary>
        public HabitatCommandResult SetGuestPolicy(HabitatGuestPolicy policy) => HabitatCommands.SetGuestPolicy(World, policy);

        public HabitatCommandResult LevelUp(int workerId)
        {
            HabitatCommandResult result = HabitatCommands.LevelUpWorker(World, workerId);
            HabitatSoundCues.Command(result, GameSfxCue.WorkerLevelUp);
            return result;
        }

        /// <summary>시설에서 뗀다. 무료이고 10초 쉰다(K1-4).</summary>
        public HabitatCommandResult Unassign(int workerId)
        {
            HabitatCommandResult result = HabitatCommands.AssignWorker(World, workerId, -1);
            HabitatSoundCues.Command(result, GameSfxCue.WorkerMove);
            return result;
        }

        public void ClearSelection()
        {
            _selectedFacilityId = -1;
            if (_mode == HabitatPlayMode.Move) _mode = HabitatPlayMode.None;
        }

        public HabitatCommandResult UpgradeSelected()
        {
            HabitatFacility facility = SelectedFacility;
            HabitatCommandResult result = facility == null ? HabitatCommandResult.NotFound : HabitatCommands.UpgradeFacility(World, facility.Id);
            HabitatSoundCues.Command(result, GameSfxCue.FacilityUpgrade);
            return result;
        }

        /// <summary>도전 탭이 용사 2회차 이상을 보이는 동안 매 프레임 부른다. 탭과 지도가 같은 길을 쓴다(2026-12-10 사용자 "가장 약한 곳 + 지도 번호").</summary>
        public void RequestRoutePreview() => _routeRequestedFrame = Time.frameCount;

        /// <summary>고른 시설에서 다음 용사 회차를 부르면 갈 시설 순서. 미리 보기를 요청하지 않으면 비어 있다.</summary>
        public IReadOnlyList<HabitatFacility> RoutePreview
        {
            get
            {
                HabitatFacility start = SelectedFacility;
                if (Time.frameCount - _routeRequestedFrame > 1 || start == null)
                {
                    _route.Clear();
                    _routeKey = int.MinValue;
                    return _route;
                }

                RefreshRoute(start);
                return _route;
            }
        }

        /// <summary>고른 시설로 도전을 부른다. 최종 버튼에서만 결제한다(C11). 막히면 이유를 알린다.</summary>
        public HabitatCommandResult CallChallengeSelected(int stage)
        {
            HabitatFacility facility = SelectedFacility;
            if (facility == null) return HabitatCommandResult.NotFound;

            HabitatCommandResult result = HabitatCommands.CallChallenge(World, facility.Id, stage);
            HabitatSoundCues.Command(result, GameSfxCue.UiConfirm);
            if (result == HabitatCommandResult.NotEnoughMana) Tell("마력이 모자랍니다");
            else if (result == HabitatCommandResult.NoPath) Tell("입구에서 이 시설까지 길이 없습니다");
            else if (result != HabitatCommandResult.Ok) Tell("지금은 도전을 부를 수 없습니다");
            return result;
        }

        public HabitatCommandResult RemoveSelected()
        {
            HabitatFacility facility = SelectedFacility;
            if (facility == null) return HabitatCommandResult.NotFound;

            HabitatCommandResult result = HabitatCommands.RemoveFacility(World, facility.Id);
            HabitatSoundCues.Command(result, GameSfxCue.FacilityRemove);
            if (result == HabitatCommandResult.Ok) ClearSelection();
            return result;
        }

        public void SetSpeed(int speed)
        {
            int before = director.Speed;
            director.SetSpeed(speed);
            int after = director.Speed;
            if (after != before) GameSfxPlayer.Play(after > before ? GameSfxCue.SpeedUp : GameSfxCue.SpeedDown);
        }

        /// <summary>배속 1 → 2 → 3 → 1(둥근 버튼 하나).</summary>
        public void CycleSpeed() => SetSpeed(director.Speed % HabitatDirector.MaxSpeed + 1);

        /// <summary>설정 창을 열면 시간이 멈춘다(K2-1). 하던 놓기 · 옮기기는 접는다.</summary>
        public void OpenSettings()
        {
            _settingsOpen = true;
            _mode = HabitatPlayMode.None;
            director.SetPaused(true);
            if (cameraController != null) cameraController.InputBlocked = true;
        }

        /// <summary>저장한 뒤 타이틀로 간다. 저장이 막힌 판이면 쓰지 않고 간다(원본 보존).</summary>
        public void ReturnToTitle()
        {
            if (!director.SaveBlocked && !director.SaveNow()) return;
            UnityEngine.SceneManagement.SceneManager.LoadScene(TitleMenuActions.TitleSceneName);
        }

        /// <summary>안내 카드를 닫는다. 그 판에서는 다시 보이지 않는다.</summary>
        public void CloseTutorial() => HabitatTutorialRules.Close(World.State);

        /// <summary>소식 일지에 한 줄 남긴다(2026-12-14 사용자, 케주얼 전환 15장).</summary>
        public void AddNews(string text) => HabitatNewsRules.Add(World.State, text);

        /// <summary>설정 창에서 닫아 둔 안내를 다시 켜고 설정 창을 닫는다.</summary>
        public void ReopenTutorial()
        {
            if (!HabitatTutorialRules.CanReopen(World.State)) return;
            HabitatTutorialRules.Reopen(World.State);
            CloseSettings();
        }

        public void CloseSettings()
        {
            _settingsOpen = false;
            director.SetPaused(false);
            if (cameraController != null) cameraController.InputBlocked = false;
        }

        /// <summary>칸 그리드에서 그 칸이 밝은가(지금 모드로 누를 수 있는가). 놓기 · 옮기기는 칸을 왼쪽 위로 삼은 2×2 판정이다.</summary>
        public bool IsGridCellOpen(Vector2Int cell)
        {
            HabitatWorld world = World;
            switch (_mode)
            {
                case HabitatPlayMode.Place:
                case HabitatPlayMode.Move:
                    return HabitatGridRules.CanPlace(world.Map, world.State.Facilities, world.State.Decorations, _placeKind, cell, MovingFacilityId);
                case HabitatPlayMode.HireSlime:
                    return world.Map.IsWalkable(cell.x, cell.y) && HabitatWorkerRules.NearestOpenFacility(world, cell, -1) != null;
                case HabitatPlayMode.MoveWorker:
                    HabitatWorker worker = world.FindWorker(_movingWorkerId);
                    return worker != null && world.Map.IsWalkable(cell.x, cell.y) && HabitatWorkerRules.NearestOpenFacility(world, cell, worker.FacilityId) != null;
                case HabitatPlayMode.PlaceDecoration:
                    return HabitatGridRules.CanPlaceDecoration(world.Map, world.State.Facilities, world.State.Decorations, cell);
                case HabitatPlayMode.ClearDecoration:
                    return HasDecorationAt(cell);
                default:
                    return false;
            }
        }

        /// <summary>칸 그리드에서 그 노드가 지금 모드와 맞는 구역인가. 아니면 노드 통째로 어둡게 한다(R9).</summary>
        public bool IsGridNodeRelevant(int node)
        {
            HabitatMap map = World.Map;
            if (!map.IsNodeOpen(node)) return false;
            if (IsPlacing) return map.NodeTile(node) == HabitatGridRules.ZoneTile(_placeKind);
            // 장식은 열린 노드 어디에나 놓는다(야영지 포함).
            if (IsDecorating) return true;
            return node != CampNode;
        }

        private void Update()
        {
            _sounds.Tick(World, fieldCamera);
            if (HabitatTutorialRules.IsVisible(World.State)) HabitatTutorialRules.Advance(World);

            Mouse mouse = Mouse.current;
            if (mouse == null || fieldCamera == null || _settingsOpen)
            {
                _hasHover = false;
                return;
            }

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            UpdateHover(mouse, overUi);

            if (mouse.rightButton.wasPressedThisFrame)
            {
                if (_mode != HabitatPlayMode.None) _mode = HabitatPlayMode.None;
                else
                {
                    _selectedFacilityId = -1;
                    ClearNode();
                }
            }

            if (mouse.leftButton.wasPressedThisFrame) _pressStartedOverUi = overUi;
            if (!mouse.leftButton.wasReleasedThisFrame || overUi || _pressStartedOverUi) return;
            if (cameraController != null && cameraController.DraggedThisPress) return;

            HandleClick();
        }

        // 길은 배치 · 일꾼 힘 · 출발 시설 · 회차가 바뀔 때만 다시 잰다.
        private void RefreshRoute(HabitatFacility start)
        {
            HabitatWorldState state = World.State;
            int lap = HabitatChallengeRules.NextLap(state, HabitatChallengeRules.FinalStage);
            int key = (start.Id * 64 + lap) * 31 + state.Decorations.Count;
            List<HabitatFacility> facilities = state.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                HabitatFacility facility = facilities[i];
                int power = HabitatDuelRules.FacilityPower(World.Settings, state.Workers, facility);
                key = key * 31 + ((facility.Id * 128 + power) * 4096 + World.Map.ToIndex(facility.Cell));
            }

            List<HabitatDecoration> decorations = state.Decorations;
            for (int i = 0; i < decorations.Count; i++) key = key * 31 + World.Map.ToIndex(decorations[i].Cell);
            if (key == _routeKey) return;

            _routeKey = key;
            HabitatChallengeRules.PredictRoute(World, start, lap, _route, _routeVisited);
        }

        private void UpdateHover(Mouse mouse, bool overUi)
        {
            if (overUi)
            {
                _hasHover = false;
                return;
            }

            Vector3 world = fieldCamera.ScreenToWorldPoint(mouse.position.ReadValue());
            _hasHover = true;
            _hoverCell = HabitatFieldMath.WorldToCell(world);
            _hoverOrigin = HabitatFieldMath.WorldToFacilityOrigin(world);
            _hoverValid = IsPlacing ? IsHoverPlaceable() : _mode == HabitatPlayMode.PlaceDecoration ? IsHoverDecorationPlaceable() : _mode == HabitatPlayMode.ClearDecoration && HasDecorationAt(_hoverCell);
        }

        // 장식 판정도 경로 계산이라, 칸 · 배치가 바뀔 때만 다시 센다.
        private bool IsHoverDecorationPlaceable()
        {
            int stamp = HabitatLayoutStamp.Compute(World.State.Facilities, World.State.Decorations);
            bool same = stamp == _validatedStamp && _hoverCell == _validatedOrigin && _mode == _validatedMode;
            if (same) return _validatedResult;

            _validatedStamp = stamp;
            _validatedOrigin = _hoverCell;
            _validatedMode = _mode;
            _validatedMovingId = -1;
            _validatedResult = HabitatGridRules.CanPlaceDecoration(World.Map, World.State.Facilities, World.State.Decorations, _hoverCell);
            return _validatedResult;
        }

        // 놓기 판정은 경로 계산이라, 자리 · 배치 · 모드가 바뀔 때만 다시 센다.
        private bool IsHoverPlaceable()
        {
            int stamp = HabitatLayoutStamp.Compute(World.State.Facilities, World.State.Decorations);
            bool same = stamp == _validatedStamp && _hoverOrigin == _validatedOrigin && _mode == _validatedMode && _placeKind == _validatedKind && MovingFacilityId == _validatedMovingId;
            if (same) return _validatedResult;

            _validatedStamp = stamp;
            _validatedOrigin = _hoverOrigin;
            _validatedMode = _mode;
            _validatedKind = _placeKind;
            _validatedMovingId = MovingFacilityId;
            _validatedResult = HabitatGridRules.CanPlace(World.Map, World.State.Facilities, World.State.Decorations, _placeKind, _hoverOrigin, MovingFacilityId);
            return _validatedResult;
        }

        private void HandleClick()
        {
            if (!_hasHover) return;

            switch (_mode)
            {
                case HabitatPlayMode.Place:
                    PlaceAt(_hoverOrigin);
                    break;
                case HabitatPlayMode.Move:
                    MoveFacilityAt(_hoverOrigin);
                    break;
                case HabitatPlayMode.HireSlime:
                    HireSlimeAt(_hoverCell);
                    break;
                case HabitatPlayMode.MoveWorker:
                    MoveWorkerAt(_hoverCell);
                    break;
                case HabitatPlayMode.PlaceDecoration:
                    PlaceDecorationAt(_hoverCell);
                    break;
                case HabitatPlayMode.ClearDecoration:
                    ClearDecorationAt(_hoverCell);
                    break;
                default:
                    SelectAt(_hoverCell);
                    break;
            }
        }

        // 시설을 누르면 시설 패널, 열린 노드의 다른 칸을 누르면 그 노드(야영지면 야영지 패널), 바깥 · 잠긴 노드면 모두 접는다.
        private void SelectAt(Vector2Int cell)
        {
            _selectedFacilityId = FacilityAt(cell);
            int node = World.Map.NodeOf(cell);
            if (_selectedFacilityId >= 0)
            {
                _selectedNode = node;
                _window = HabitatSideWindow.None;
                return;
            }

            if (node < 0 || !World.Map.IsNodeOpen(node))
            {
                // 앞 노드가 안 열린 노드는 띠가 없으니 누르면 까닭을 알린다(케주얼 전환 19장).
                if (node >= 0 && !World.Map.CanOpenNode(node)) Tell("앞 노드를 먼저 여세요");
                ClearNode();
                return;
            }

            _selectedNode = node;
            _window = node == CampNode ? HabitatSideWindow.Camp : HabitatSideWindow.None;
        }

        private void PlaceAt(Vector2Int origin)
        {
            HabitatCommandResult result = HabitatCommands.PlaceFacility(World, _placeKind, origin);
            HabitatSoundCues.Command(result, GameSfxCue.BuildInstall);
            if (result == HabitatCommandResult.Ok) _mode = HabitatPlayMode.None;
            else Tell(result == HabitatCommandResult.NotEnoughMana ? "마력이 모자랍니다" : "여기에는 놓을 수 없습니다");
        }

        private void HireSlimeAt(Vector2Int cell)
        {
            HabitatCommandResult result = HabitatCommands.HireWorkerAt(World, cell, _hireKind);
            HabitatSoundCues.Command(result, GameSfxCue.UnitPlace);
            if (result == HabitatCommandResult.Ok) _mode = HabitatPlayMode.None;
            else Tell(result == HabitatCommandResult.NotEnoughMana ? "마력이 모자랍니다" : "자리가 남은 시설이 있는 굴 안을 누르세요");
        }

        private void MoveWorkerAt(Vector2Int cell)
        {
            HabitatCommandResult result = HabitatCommands.MoveWorkerTo(World, _movingWorkerId, cell);
            HabitatSoundCues.Command(result, GameSfxCue.WorkerMove);
            if (result == HabitatCommandResult.Ok) _mode = HabitatPlayMode.None;
            else Tell("자리가 남은 시설이 있는 굴 안을 누르세요");
        }

        private void PlaceDecorationAt(Vector2Int cell)
        {
            HabitatCommandResult result = HabitatCommands.PlaceDecoration(World, _decorationKind, cell);
            HabitatSoundCues.Command(result, GameSfxCue.DecorationPlace);
            if (result == HabitatCommandResult.Ok) _mode = HabitatPlayMode.None;
            else Tell(result == HabitatCommandResult.NotEnoughMana ? "마력이 모자랍니다" : "여기에는 놓을 수 없습니다");
        }

        private void MoveFacilityAt(Vector2Int origin)
        {
            HabitatCommandResult result = HabitatCommands.MoveFacility(World, _selectedFacilityId, origin);
            HabitatSoundCues.Command(result, GameSfxCue.FacilityMove);
            if (result == HabitatCommandResult.Ok) _mode = HabitatPlayMode.None;
            else Tell("여기에는 옮길 수 없습니다");
        }

        // 빈 칸을 누른 것(대상 없음)은 막힘 소리 없이 안내만 한다.
        private void ClearDecorationAt(Vector2Int cell)
        {
            HabitatCommandResult result = HabitatCommands.RemoveDecoration(World, cell);
            HabitatSoundCues.Command(result, GameSfxCue.DecorationRemove);
            if (result == HabitatCommandResult.Ok) _mode = HabitatPlayMode.None;
            else Tell("장식을 누르세요");
        }

        private bool HasDecorationAt(Vector2Int cell)
        {
            List<HabitatDecoration> decorations = World.State.Decorations;
            for (int i = 0; i < decorations.Count; i++)
            {
                if (decorations[i].Cell == cell) return true;
            }

            return false;
        }

        private void Tell(string notice)
        {
            _notice = notice;
            _noticeVersion++;
        }

        private int FacilityAt(Vector2Int cell)
        {
            List<HabitatFacility> facilities = World.State.Facilities;
            for (int i = 0; i < facilities.Count; i++)
            {
                if (HabitatGridRules.Covers(facilities[i].Cell, cell.x, cell.y)) return facilities[i].Id;
            }

            return -1;
        }
    }
}
