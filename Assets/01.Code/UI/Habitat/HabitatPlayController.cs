using System.Collections.Generic;
using Code.Habitat;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Code.UI.Habitat
{
    /// <summary>
    /// 채집 던전 화면의 판단(프레젠터). 필드 클릭을 시설 고르기 · 놓기 · 옮기기 · 일꾼 붙이기로 바꾸고, 창 버튼이 부를 조작을 모은다.
    /// 왼쪽 창(영입 · 일꾼)은 하나만 열리고, 열려 있어도 시간은 흐른다(K2-1).
    /// 뷰는 여기 값을 그리고 공개 함수만 부른다. 조작 자체는 HabitatCommands가 검사 · 적용한다.
    /// </summary>
    public sealed class HabitatPlayController : MonoBehaviour
    {
        [SerializeField] private HabitatDirector director;
        [SerializeField] private Camera fieldCamera;
        [SerializeField] private HabitatCameraController cameraController;

        private HabitatPlayMode _mode;
        private HabitatFacilityKind _placeKind;
        private int _selectedFacilityId = -1;
        private int _assignWorkerId = -1;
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

        public HabitatDirector Director => director;
        public HabitatWorld World => director.World;
        public HabitatPlayMode Mode => _mode;

        /// <summary>놓거나 옮기려는 시설 종류.</summary>
        public HabitatFacilityKind PlaceKind => _placeKind;

        public bool SettingsOpen => _settingsOpen;
        public HabitatSideWindow Window => _window;

        /// <summary>붙일 시설을 고르는 중인 일꾼. 아니면 -1.</summary>
        public int AssigningWorkerId => _mode == HabitatPlayMode.Assign ? _assignWorkerId : -1;

        /// <summary>놓기 · 옮기기처럼 칸 판정이 필요한 모드인가.</summary>
        public bool IsPlacing => _mode == HabitatPlayMode.Place || _mode == HabitatPlayMode.Move;
        public bool HasHover => _hasHover;
        public Vector2Int HoverCell => _hoverCell;
        public Vector2Int HoverOrigin => _hoverOrigin;
        public bool HoverValid => _hoverValid;

        /// <summary>고른 시설. 치워졌거나 고르지 않았으면 null.</summary>
        public HabitatFacility SelectedFacility => World.FindFacility(_selectedFacilityId);

        /// <summary>옮기는 중인 시설(판정에서 빼고 본다). 옮기기가 아니면 -1.</summary>
        public int MovingFacilityId => _mode == HabitatPlayMode.Move ? _selectedFacilityId : -1;

        public bool CanAfford(int cost) => HabitatCommands.CanAfford(World, cost);

        public void BeginPlace(HabitatFacilityKind kind)
        {
            if (_settingsOpen) return;
            _window = HabitatSideWindow.None;
            _hasHover = false;
            _mode = HabitatPlayMode.Place;
            _placeKind = kind;
            _selectedFacilityId = -1;
        }

        public void BeginMoveSelected()
        {
            HabitatFacility facility = SelectedFacility;
            if (_settingsOpen || facility == null || World.IsInUse(facility)) return;
            _window = HabitatSideWindow.None;
            _hasHover = false;
            _mode = HabitatPlayMode.Move;
            _placeKind = facility.Kind;
        }

        public void CancelMode()
        {
            _mode = HabitatPlayMode.None;
            _hasHover = false;
        }

        public void ToggleWindow(HabitatSideWindow window)
        {
            if (_settingsOpen) return;
            CancelMode();
            ClearSelection();
            _window = _window == window ? HabitatSideWindow.None : window;
        }

        public void CloseWindow() => _window = HabitatSideWindow.None;

        public HabitatCommandResult Hire() => HabitatCommands.HireWorker(World);

        public HabitatCommandResult CallGuests() => HabitatCommands.CallGuests(World);

        public HabitatCommandResult LevelUp(int workerId) => HabitatCommands.LevelUpWorker(World, workerId);

        /// <summary>시설에서 뗀다. 무료이고 10초 쉰다(K1-4).</summary>
        public HabitatCommandResult Unassign(int workerId) => HabitatCommands.AssignWorker(World, workerId, -1);

        /// <summary>일꾼을 붙일 시설을 필드에서 고르게 한다.</summary>
        public void BeginAssign(int workerId)
        {
            if (_settingsOpen || World.FindWorker(workerId) == null) return;
            _window = HabitatSideWindow.None;
            _selectedFacilityId = -1;
            _hasHover = false;
            _mode = HabitatPlayMode.Assign;
            _assignWorkerId = workerId;
        }

        /// <summary>지금 고른 일꾼을 붙일 수 있는 시설인가. 확정 명령의 검사는 별도로 유지한다.</summary>
        public bool CanAssignTo(int facilityId)
        {
            HabitatWorker worker = World.FindWorker(AssigningWorkerId);
            return worker != null && World.FindFacility(facilityId) != null && worker.FacilityId != facilityId
                && HabitatWorkerRules.CountAssigned(World.State.Workers, facilityId) < World.Settings.WorkersPerFacility;
        }

        public void ClearSelection()
        {
            _selectedFacilityId = -1;
            if (_mode == HabitatPlayMode.Move) _mode = HabitatPlayMode.None;
        }

        public HabitatCommandResult UpgradeSelected()
        {
            HabitatFacility facility = SelectedFacility;
            return facility == null ? HabitatCommandResult.NotFound : HabitatCommands.UpgradeFacility(World, facility.Id);
        }

        public HabitatCommandResult RemoveSelected()
        {
            HabitatFacility facility = SelectedFacility;
            if (facility == null) return HabitatCommandResult.NotFound;

            HabitatCommandResult result = HabitatCommands.RemoveFacility(World, facility.Id);
            if (result == HabitatCommandResult.Ok) ClearSelection();
            return result;
        }

        public void SetSpeed(int speed) => director.SetSpeed(speed);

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

        private void Update()
        {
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
                else _selectedFacilityId = -1;
            }

            if (mouse.leftButton.wasPressedThisFrame) _pressStartedOverUi = overUi;
            if (!mouse.leftButton.wasReleasedThisFrame || overUi || _pressStartedOverUi) return;
            if (cameraController != null && cameraController.DraggedThisPress) return;

            HandleClick();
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
            _hoverValid = IsPlacing && IsHoverPlaceable();
        }

        // 놓기 판정은 경로 계산이라, 자리 · 배치 · 모드가 바뀔 때만 다시 센다.
        private bool IsHoverPlaceable()
        {
            int stamp = HabitatLayoutStamp.Compute(World.State.Facilities);
            bool same = stamp == _validatedStamp && _hoverOrigin == _validatedOrigin && _mode == _validatedMode && _placeKind == _validatedKind && MovingFacilityId == _validatedMovingId;
            if (same) return _validatedResult;

            _validatedStamp = stamp;
            _validatedOrigin = _hoverOrigin;
            _validatedMode = _mode;
            _validatedKind = _placeKind;
            _validatedMovingId = MovingFacilityId;
            _validatedResult = HabitatGridRules.CanPlace(World.Map, World.State.Facilities, _placeKind, _hoverOrigin, MovingFacilityId);
            return _validatedResult;
        }

        private void HandleClick()
        {
            if (!_hasHover) return;

            switch (_mode)
            {
                case HabitatPlayMode.Place:
                    if (HabitatCommands.PlaceFacility(World, _placeKind, _hoverOrigin) == HabitatCommandResult.Ok) _mode = HabitatPlayMode.None;
                    break;
                case HabitatPlayMode.Move:
                    if (HabitatCommands.MoveFacility(World, _selectedFacilityId, _hoverOrigin) == HabitatCommandResult.Ok) _mode = HabitatPlayMode.None;
                    break;
                case HabitatPlayMode.Assign:
                    AssignAt(_hoverCell);
                    break;
                default:
                    _selectedFacilityId = FacilityAt(_hoverCell);
                    break;
            }
        }

        // 시설이 아닌 곳을 누르면 그대로 기다린다. 붙이면 그 시설을 골라 창으로 결과를 보인다.
        private void AssignAt(Vector2Int cell)
        {
            int facilityId = FacilityAt(cell);
            if (facilityId < 0) return;
            if (HabitatCommands.AssignWorker(World, _assignWorkerId, facilityId) != HabitatCommandResult.Ok) return;

            _mode = HabitatPlayMode.None;
            _selectedFacilityId = facilityId;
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
