using System.Reflection;
using Code.Habitat;
using Code.UI.Habitat;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>같은 손님 슬롯의 상태 갱신 누락과 시설 상태 표시로 인한 매 프레임 개체 생성을 막는다.</summary>
public sealed class HabitatFieldViewTests
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private Scene _scene;
    private GameObject _host;
    private HabitatFieldView _field;
    private HabitatWorld _world;

    [SetUp]
    public void SetUp()
    {
        _scene = EditorSceneManager.NewPreviewScene();
        _host = new GameObject("IsolatedFieldViewTest");
        SceneManager.MoveGameObjectToScene(_host, _scene);
        HabitatSettings settings = new HabitatSettings();
        HabitatWorldState state = HabitatWorld.CreateNewState(settings, HabitatDefaultMap.CreatePresets(), 54);
        _world = new HabitatWorld(settings, HabitatDefaultMap.Create(), state);
        HabitatDirector director = _host.AddComponent<HabitatDirector>();
        SetField(director, "_world", _world);
        HabitatPlayController controller = _host.AddComponent<HabitatPlayController>();
        SetField(controller, "director", director);
        _field = _host.AddComponent<HabitatFieldView>();
        SetField(_field, "controller", controller);
        Invoke("Build");
    }

    [TearDown]
    public void TearDown()
    {
        if (_field != null) Invoke("OnDestroy");
        if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
    }

    [Test]
    public void Guest_PhaseChangesAndReusedSlotsRefreshLabels()
    {
        HabitatGuest guest = new HabitatGuest { Id = _world.State.NextId++, Purpose = HabitatGuestPurpose.Mine };
        _world.State.Guests.Add(guest);
        Invoke("LateUpdate");
        Assert.That(GuestText(), Is.Empty);
        guest.Phase = HabitatGuestPhase.Using;
        Invoke("LateUpdate");
        Assert.That(GuestText(), Is.EqualTo("채굴 중"));
        guest.Phase = HabitatGuestPhase.Waiting;
        guest.WaitRemaining = 2.4f;
        Invoke("LateUpdate");
        Assert.That(GuestText(), Does.Contain("기다림 3"));
        guest.Phase = HabitatGuestPhase.Leaving;
        Invoke("LateUpdate");
        Assert.That(GuestText(), Is.EqualTo("귀환"));
        _world.State.Guests[0] = new HabitatGuest
        {
            Id = _world.State.NextId++, Purpose = HabitatGuestPurpose.Gather, Phase = HabitatGuestPhase.Using
        };
        Invoke("LateUpdate");
        Assert.That(GuestText(), Is.EqualTo("채집 중"));
        _world.State.Guests[0] = new HabitatGuest
        {
            Id = _world.State.NextId++, Purpose = HabitatGuestPurpose.Fight, Phase = HabitatGuestPhase.Leaving,
            Strength = 10, Health = 5, MaxHealth = 20
        };
        Invoke("LateUpdate");
        Assert.That(GuestText(), Does.Contain("귀환").And.Contain("힘 10").And.Contain("체력 5"));
    }

    [Test]
    public void Facility_StockAndRegenBarsReuseObjectsWithoutChangingState()
    {
        HabitatFacility facility = _world.State.Facilities[0];
        facility.Stock = 2;
        Invoke("LateUpdate");
        SpriteRenderer fill = null;
        foreach (SpriteRenderer renderer in _host.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (renderer.name == "StockFill" && renderer.transform.parent.name == "Facility_0") fill = renderer;
        }
        Assert.That(fill, Is.Not.Null);
        Assert.That(fill.transform.localScale.x, Is.EqualTo(0.7f).Within(0.0001f));
        facility.Stock = 0;
        facility.RegenRemaining = 15f;
        Invoke("LateUpdate");
        Assert.That(fill.transform.localScale.x, Is.EqualTo(0.35f).Within(0.0001f));
        int count = _host.GetComponentsInChildren<Transform>(true).Length;
        string before = JsonUtility.ToJson(_world.State);
        for (int i = 0; i < 5; i++) Invoke("LateUpdate");
        Assert.That(_host.GetComponentsInChildren<Transform>(true).Length, Is.EqualTo(count));
        Assert.That(JsonUtility.ToJson(_world.State), Is.EqualTo(before));
        facility.RegenRemaining = 0f;
        Invoke("LateUpdate");
        Assert.That(fill.enabled, Is.False);
    }

    [Test]
    public void Controller_WindowsAndFieldActionsDoNotOverlap()
    {
        HabitatPlayController controller = _host.GetComponent<HabitatPlayController>();
        controller.BeginPlace(HabitatFacilityKind.Ore);
        SetField(controller, "_selectedNode", _world.Map.NodeOf(_world.State.Facilities[0].Cell));
        controller.OpenInstall();
        Assert.That(controller.Mode, Is.EqualTo(HabitatPlayMode.None));
        Assert.That(controller.Window, Is.EqualTo(HabitatSideWindow.Install));
        controller.BeginPlace(HabitatFacilityKind.Plant);
        Assert.That(controller.Window, Is.EqualTo(HabitatSideWindow.None));
        controller.OpenInstall();
        _world.State.Mana = 500;
        Assert.That(HabitatCommands.HireWorker(_world), Is.EqualTo(HabitatCommandResult.Ok));
        controller.BeginMoveWorker(_world.State.Workers[0].Id);
        Assert.That(controller.Window, Is.EqualTo(HabitatSideWindow.None));
        Assert.That(controller.Mode, Is.EqualTo(HabitatPlayMode.MoveWorker));
        Assert.That(controller.SelectedFacility, Is.Null);
        controller.CancelMode();
        Assert.That(controller.Mode, Is.EqualTo(HabitatPlayMode.None));
    }

    [Test]
    public void Controller_MovePreviewRechecksWhenMovingFacilityChanges()
    {
        HabitatPlayController controller = _host.GetComponent<HabitatPlayController>();
        HabitatFacility original = _world.State.Facilities[1];
        // 현재 시작 시 열린 수정 동굴 안의 유효한 자리여야 캐시만 검증할 수 있다.
        Vector2Int otherCell = default;
        bool found = false;
        for (int y = 0; y < _world.Map.Height && !found; y++)
        {
            for (int x = 0; x < _world.Map.Width && !found; x++)
            {
                Vector2Int cell = new Vector2Int(x, y);
                if (_world.Map.NodeOf(cell) != _world.Map.NodeOf(original.Cell)) continue;
                if (!HabitatGridRules.CanPlace(_world.Map, _world.State.Facilities, _world.State.Decorations, HabitatFacilityKind.Ore, cell)) continue;
                otherCell = cell;
                found = true;
            }
        }
        Assert.That(found, Is.True, "현재 시작 노드에 검증용 빈자리가 필요합니다.");
        HabitatFacility other = new HabitatFacility
        {
            Id = _world.State.NextId++, Kind = HabitatFacilityKind.Ore, Cell = otherCell, Stock = 4
        };
        _world.State.Facilities.Add(other);
        SetField(controller, "_selectedFacilityId", original.Id);
        SetField(controller, "_hoverOrigin", original.Cell);
        controller.BeginMoveSelected();
        MethodInfo check = typeof(HabitatPlayController).GetMethod("IsHoverPlaceable", Private);
        Assert.That(check, Is.Not.Null);
        Assert.That((bool)check.Invoke(controller, null), Is.True, "시설 자신의 칸은 이동 미리보기에서 제외한다.");
        SetField(controller, "_selectedFacilityId", other.Id);
        controller.BeginMoveSelected();
        Assert.That((bool)check.Invoke(controller, null), Is.False, "다른 시설에는 이전 시설의 자기 칸 제외 결과를 재사용하면 안 된다.");
    }

    [Test]
    public void Controller_MoveWorkerGridExcludesCurrentAndFullFacilities()
    {
        HabitatPlayController controller = _host.GetComponent<HabitatPlayController>();
        _world.State.Mana = 1000;
        for (int i = 0; i < 4; i++) Assert.That(HabitatCommands.HireWorker(_world), Is.EqualTo(HabitatCommandResult.Ok));
        HabitatFacility first = _world.State.Facilities[0];
        HabitatFacility second = _world.State.Facilities[1];
        HabitatWorker worker = _world.State.Workers[0];
        controller.BeginMoveWorker(worker.Id);
        Assert.That(controller.IsGridCellOpen(first.Cell), Is.True);
        Assert.That(HabitatCommands.AssignWorker(_world, worker.Id, first.Id), Is.EqualTo(HabitatCommandResult.Ok));
        Assert.That(controller.IsGridCellOpen(first.Cell), Is.False, "지금 붙은 시설 하나뿐인 노드로는 옮길 곳이 없다.");
        for (int i = 1; i < 4; i++) Assert.That(HabitatCommands.AssignWorker(_world, _world.State.Workers[i].Id, second.Id), Is.EqualTo(HabitatCommandResult.Ok));
        Assert.That(controller.IsGridCellOpen(second.Cell), Is.False, "가득 찬 시설뿐인 노드는 어둡다.");
        controller.CancelMode();
        Assert.That(controller.IsGridCellOpen(first.Cell), Is.False);
    }

    [Test]
    public void Facility_WorkerLineHidesWithoutWorkersAndTracksLevelAndRest()
    {
        Invoke("LateUpdate");
        Assert.That(FacilityWorkerLabel().gameObject.activeInHierarchy, Is.False);
        _world.State.Mana = 1000;
        Assert.That(HabitatCommands.HireWorker(_world), Is.EqualTo(HabitatCommandResult.Ok));
        HabitatWorker worker = _world.State.Workers[0];
        Assert.That(HabitatCommands.AssignWorker(_world, worker.Id, _world.State.Facilities[0].Id), Is.EqualTo(HabitatCommandResult.Ok));
        worker.RestRemaining = 0;
        Invoke("LateUpdate");
        Assert.That(FacilityWorkerText(), Does.Contain("힘 10"));
        Assert.That(HabitatCommands.LevelUpWorker(_world, worker.Id), Is.EqualTo(HabitatCommandResult.Ok));
        Invoke("LateUpdate");
        Assert.That(FacilityWorkerText(), Does.Contain("힘 12"));
        worker.RestRemaining = 5;
        Invoke("LateUpdate");
        Assert.That(FacilityWorkerText(), Does.Contain("힘 0").And.Contain("쉼 1"));
    }

    [Test]
    public void Guest_DuelHidesDuplicateLabelAndRetainsHealthAfterward()
    {
        HabitatGuest guest = new HabitatGuest
        {
            Id = _world.State.NextId++, Purpose = HabitatGuestPurpose.Fight, Phase = HabitatGuestPhase.Dueling,
            Strength = 13, Health = 26, MaxHealth = 26, LastDuelPower = 20, LastDuelWorkersWon = true
        };
        _world.State.Guests.Add(guest);
        Invoke("LateUpdate");
        Assert.That(GuestText(), Is.Empty, "대결 결과는 시설 위에서 보여 주므로 머리 위에 중복하지 않는다.");
        guest.LastDuelPower = 21;
        guest.Strength = 14;
        Invoke("LateUpdate");
        Assert.That(GuestText(), Is.Empty);
        guest.LastDuelWorkersWon = false;
        Invoke("LateUpdate");
        Assert.That(GuestText(), Is.Empty);
        guest.Phase = HabitatGuestPhase.Walking;
        Invoke("LateUpdate");
        Assert.That(GuestText(), Does.Contain("힘 14").And.Contain("체력 26"));
        guest.Phase = HabitatGuestPhase.Leaving;
        Invoke("LateUpdate");
        Assert.That(GuestText(), Does.Contain("귀환").And.Contain("체력 26"));
        guest.Purpose = HabitatGuestPurpose.Gather;
        guest.Phase = HabitatGuestPhase.Using;
        Invoke("LateUpdate");
        Assert.That(GuestText(), Is.EqualTo("채집 중"));
    }

    [Test]
    public void Hire_SingleOfferKeepsPricesStatsAndLegacySaveCounters()
    {
        _world.State.Mana = 50;
        _world.State.RerollsSinceHire = 3;
        _world.State.CandidateRound = 7;
        Assert.That(HabitatCommands.HireWorker(_world), Is.EqualTo(HabitatCommandResult.Ok));
        Assert.That(_world.State.Mana, Is.Zero);
        Assert.That(_world.State.Workers.Count, Is.EqualTo(1));
        HabitatWorker worker = _world.State.Workers[0];
        Assert.That(worker.Level, Is.EqualTo(1));
        Assert.That(worker.FacilityId, Is.EqualTo(-1));
        Assert.That(HabitatWorkerRules.Strength(_world.Settings, worker), Is.EqualTo(10));
        Assert.That(HabitatWorkerRules.RegenEffect(_world.Settings, worker), Is.EqualTo(0.1f).Within(0.0001f));
        Assert.That(_world.State.RerollsSinceHire, Is.EqualTo(3));
        Assert.That(_world.State.CandidateRound, Is.EqualTo(7));
        string before = JsonUtility.ToJson(_world.State);
        Assert.That(HabitatCommands.HireWorker(_world), Is.EqualTo(HabitatCommandResult.NotEnoughMana));
        Assert.That(JsonUtility.ToJson(_world.State), Is.EqualTo(before));
        _world.State.Mana = 60;
        Assert.That(HabitatCommands.HireWorker(_world), Is.EqualTo(HabitatCommandResult.Ok));
        Assert.That(_world.State.Workers.Count, Is.EqualTo(2));
        Assert.That(_world.State.Mana, Is.Zero);
        Assert.That(HabitatWorkerRules.HireCost(_world.Settings, _world.State.HiredCount), Is.EqualTo(70));
    }

    private string FacilityWorkerText()
    {
        Component label = FacilityWorkerLabel();
        Assert.That(label.gameObject.activeInHierarchy, Is.True);
        return (string)label.GetType().GetProperty("text").GetValue(label);
    }

    private Component FacilityWorkerLabel()
    {
        foreach (Component label in _host.GetComponentsInChildren<Component>(true))
        {
            if (label == null || label.GetType().FullName != "TMPro.TextMeshPro" || label.name != "WorkerLabel") continue;
            if (label.transform.parent.parent.name != "Facility_0") continue;
            return label;
        }
        Assert.Fail("Facility_0.WorkerLabel을 찾지 못했습니다.");
        return null;
    }

    private string GuestText()
    {
        foreach (Component label in _host.GetComponentsInChildren<Component>(true))
        {
            if (label != null && label.GetType().FullName == "TMPro.TextMeshPro"
                && label.name == "Label" && label.transform.parent.name == "Guest_0")
            {
                return (string)label.GetType().GetProperty("text").GetValue(label);
            }
        }
        Assert.Fail("Guest_0.Label을 찾지 못했습니다.");
        return null;
    }

    private static void SetField(object target, string name, object value)
    {
        FieldInfo field = target.GetType().GetField(name, Private);
        Assert.That(field, Is.Not.Null, target.GetType().Name + "." + name);
        field.SetValue(target, value);
    }

    private void Invoke(string method)
    {
        MethodInfo info = typeof(HabitatFieldView).GetMethod(method, Private);
        Assert.That(info, Is.Not.Null, "HabitatFieldView." + method);
        info.Invoke(_field, null);
    }
}
