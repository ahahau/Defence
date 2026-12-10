---
paths:
  - "Assets/01.Code/UI/**/*.cs"
  - "Assets/09.UI/**"
---
# UI 규칙

**UI를 설계·구현하기 전에 아래 세 스킬의 `SKILL.md`를 먼저 읽는다.** 이 파일과 부딪히면 이 파일이 우선이다.

| 스킬 | 따를 것 | 주의 |
|---|---|---|
| `.claude/skills/ui-ugui/` | uGUI 구현 규칙 전부: Canvas·CanvasScaler(1920×1080, 너비·높이 0.5), 앵커·피벗 순서, Layout Group 충돌, TMP, Raycast Target, EventSystem, "고칠 때 부수지 않기·한 번에 하나" | `references/scrollview-setup.md`는 설치 안 됨. ScrollRect 작업 때는 Unity 공식 문서를 본다 |
| `.claude/skills/game-ui-frontend/` | 화면 보호(지도 가운데·아래 가운데를 비움), HUD 정보 위계, 첫 화면 정보 밀도, 움직임 절제, 안티패턴 | 브라우저 게임용. DOM·CSS 변수는 uGUI로 바꿔 읽고, 3D 카메라·포인터 잠금 항목은 해당 없음(2D 직교 카메라). `../../references/*` 없음 |
| `.claude/skills/gaming-ui-state-management/` | 막대 하나를 기본 컴포넌트로 두고 색만 바꿔 쓰기, 색 규칙(체력 빨강·마력 파랑·경험치 노랑·기력 초록), 문턱 상태 강조(깜빡임·맥동), 색 바탕 위 글자 외곽선 | React·Tailwind 예제. uGUI의 `Image.fillAmount`·DOTween으로 옮긴다. 이 게임 팔레트(아래 3번)와 겹치면 팔레트가 우선 |

## 지금 상태 (2026-10-19)

UI Toolkit을 모두 걷어냈다. uGUI(A안)로 다시 만드는 중이다. 만든 화면: 장부·배속(`TopHudView`), 손님 브리핑·진행 막대·배너·영업 시작(`WaveHudView`), 기록판 침입 파티·최근 기록(`RecordBoardView` + `ActivityLog`, 오른쪽 열 아래), 범용 팝업(`PopupView`, 캔버스 100), 방 관리(`RoomManagementScreen`: 왼쪽 아래 행동 도크·도크 위 설치 창·오른쪽 열 방 상세 — 방 상세가 열린 동안 브리핑을 비켜 둠, 20), 부하 상태·모험가 상태·금고 창(`UnitStatusView`·`EnemyStatusView`·`TreasuryView`, 30 — 상태 창은 누른 자리 옆 `UiPlacement.PlaceNear`), 대화 상자(`DialogueUiView`, 80), 하루 정산표(`SettlementScreenView` + 칸 Pane 셋, 84), 첫날 안내 덮개(`TutorialOverlayView`, 85), 떠돌이 상인 창(`MerchantScreenView`, 40, 가운데 카드 — 생성기 `MerchantBuilder`), 고용 창(`RecruitScreenView`, 40, 가운데 카드, 지원자 목록은 정산 `SettlementShopPane` 재사용 — 생성기 `RecruitBuilder`, 도크 "고용" 버튼). 생성기 순서: `RecruitBuilder` → `RoomManagementBuilder`(도크가 고용 창을 배선). 나머지는 아직 화면이 없다. 화면 사각형 하나만 남기고 덮는 어둠은 `UiSpotlightDim`(생성기 `UiKit.SpotlightDim`)을 쓴다.

- UI Toolkit(UXML·USS·`UIDocument`·`PanelSettings`)을 새로 쓰지 않는다.
- 판단 컴포넌트는 남아 있다. 각자 표시 값과 변경 이벤트를 내보내고, 버튼이 할 일은 공개 함수로 연다. uGUI 화면은 여기에 붙는다.
- 이어하기 뒤 영업 HUD는 정상 복원 완료 시의 `DayManager.DayPreviewChanged`를 받아 갱신한다(`WaveView`). 일차 한 섹션이 복원된 시점이나 `Start` 한 번만으로 판단하지 않는다. 회귀 검증은 `IntrusionAndSaveTests.RunRestore_*`와 실제 이어하기 → 영업 시작 버튼 경로로 한다.

| 판단 컴포넌트 | 화면이 읽을 것 | 버튼이 부를 것 |
|---|---|---|
| `WaveView` (영업 시작·준비 카드·진행 막대) | `Model`(`WaveHudViewModel`), `ModelChanged`, `BannerRequested` | `RequestStart`, `ToggleObjective` |
| `DialogueView` (사건·튜토리얼 대화) | `Current`(`DialogueScreenState`), `Choices`, `IsVisible`, `Changed` | `Next`, `Close`, `Choose` |
| `PopupController` (범용 팝업) | `Current`(`PopupRequest`), `Changed` | `Choose(index)` |
| `UnitStatusPanelView` (부하 상태) | `Model`(`UnitStatusViewModel`), `Opened`, `ModelChanged`, `Closed` | `RequestRecover`, `RequestRecall`, `HidePanel` |
| `MerchantPanelView` (상인) | `Offers`, `Title`·`Subtitle`·`Detail`, `IsPanelOpen`, `Changed` | `Show`, `Buy`, `Hide` |
| `ArtifactPanelView` (유물 줄) | `Artifacts`, `IsUnlocked`, `Changed` | — |
| `EnemyStatusPanelView` (모험가 상태) | `ShowRequested`, `HideRequested` | `RequestShow`(기록판 파티 줄), `HidePanel` |
| `PlayTutorialView` (첫날 안내 덮개) | `HintHeader`·`HintText`·`IsHintVisible`, `IsSpotlightVisible`·`SpotlightHole`, `OverlayChanged` | `SkipTutorial` |
| `NodePanelView` (방 선택·설치·배치) | `SelectionChanged`, `StateChanged`, `TreasuryInspectRequested`·`TreasuryInspectClosed` | 기존 공개 함수 |
| `BossWavePresenter` | `BannerRequested`, `RunEndRequested` | — |
| 방 상세·설치 창 | `RoomDetailPresenter.Build`, `InstallPanelPresenter.Build`가 ViewModel을 만든다 | 프레젠터 공개 함수 |

- 화면 없이 멈춰 있는 흐름(정산 확인·사건 선택·방 확장 확인·영업 시작)은 위 공개 함수를 Unity CLI로 불러 넘긴다.
- 운영 방침 창(`PolicyChoiceScreenView`, 캔버스 83 — 정산표 84가 닫힌 뒤, 첫날 안내 85 아래, 생성기 `PolicyChoiceBuilder`): `MoralePolicyManager.ChoicesChanged`를 듣고 제시가 있으면 연다. 카드 3장(`PolicyCardSlot`, 값은 `PolicyChoicePresenter`), 강제 선택이라 닫기 버튼·ESC가 없고(라우터 `policyChoice`가 비켜 줌) 열린 동안 시간을 멈춘다. 금화가 모자란 카드는 " · 금화 부족"으로 잠그고, 셋 다 잠기면 "이번에는 공포하지 않음"(`DeclinePolicies`)을 연다(`PolicyChoiceRules`). 공포하면 기록판에 "방침 공포" 줄. 튜토리얼이 비출 카드는 `TryGetCardScreenRect`.
- 판 종료 결과 화면(`RunEndScreenView`, 캔버스 95 — 다른 창 위·팝업 100 아래, 생성기 `RunEndBuilder`): `BossWavePresenter.RunEndRequested`(제목·이유·이겼는가)를 듣고 연다. 전과는 `RunSummarySystem`, 진행도·최고 기록·새로 열린 것은 `MetaProfileStore.LastResult`(값은 `RunEndPresenter`). 닫기·ESC 없음(라우터 `runEnd`가 비켜 줌), 버튼은 "타이틀로"·"새 판 시작"(배속을 되돌린 뒤 씬 이동).
- 보스 배너(`BossBannerView`, 캔버스 36, 위 가운데 띠, 생성기 `BossBannerBuilder`): `BossWavePresenter.BannerRequested`(`BossBannerRequest`: 습격·증원·격노·결전)를 받아 잠깐 띄운다. 시간을 멈추지 않고 클릭을 막지 않는다. 값·색은 `BossBannerPresenter`.
- 유물 줄(`ArtifactRowView`, 캔버스 11, 장부 바로 아래, 생성기 `ArtifactRowBuilder`): `ArtifactPanelView.Changed`를 듣고 고정 12칸에 가진 유물을 놓는다. 성립한 조합은 금색 테두리, 칸에 마우스를 올리면 설명 카드(이 줄 전용, 게임에 공용 툴팁은 아직 없다). 값은 `ArtifactRowPresenter`.
- 타이틀은 아직 새 화면이 없다. 판단은 `TitleMenuActions` 쪽에 있다. 일시정지 메뉴는 따로 만들지 않고 설정 창이 맡는다(2026-10-22 사용자 결정).
- 정산은 `ManagementSettlementManager`가 `ReportOpened`·`ReportClosed`·`LatestReport`를 내고, `ForceHidePanel`로 닫는다(화면: `SettlementScreenView`). 씬에 배선된 옛 uGUI 정산 패널(`panelRoot`)은 캔버스를 잃어 깨져 그려지므로 쓰지 않는다(`_legacyPanelSuppressed` 기본값 참).
- 튜토리얼이 화면 버튼을 비추는 단계는 각 화면이 화면 사각형을 알려 준다: 영업 시작(`WaveHudView`), 팝업 확인(`PopupView`), 도크 갈래 버튼 → 카드 → 설치·상인 버튼(`RoomManagementScreen.TryGetTutorialTarget`·`TryGetMerchantButtonScreenRect`). 오버레이 요소 사각형은 `UiScreenRect.TryGet`.
- 도크에 메뉴 버튼은 없다(2026-10-21 사용자 결정으로 뺐다).
- ESC는 `UiEscapeRouter`(설정 화면 오브젝트에 붙음) 한 곳이 받는다. 위 창부터 하나만 닫고(설정 → 정산표 → 상인 → 고용 → 금고 → 부하 상태 → 모험가 상태 → 방 관리), 닫을 창이 없으면 설정을 연다. 팝업·건물 놓기·사건 대화·운영 방침 창 중에는 양보한다. 새 창은 `IEscapeClosable`을 구현하고 `SettingsBuilder`의 목록에 넣는다(화면이 따로 ESC를 받지 않는다). 목록에 든 창을 다시 놓는 생성기는 자기 배선 끝에서 `SettingsBuilder.WireEscapeRouter()`를 부른다(지금은 정산표만 — 상인·고용·상태 창·방 관리 생성기는 아직 `SettingsBuilder.BuildAll()`을 뒤에 돌려야 한다). `AssetWiringTests.SettingsScreen_IsPlacedAndEveryWindowClosesWithEscape`가 목록을 검사한다.
- 설정 화면(`SettingsScreenView`, 캔버스 90, 생성기 `SettingsBuilder`): 효과음·음악 음량, 전체 화면, 다시 시작(확인 팝업), 타이틀로. 열려 있는 동안 시간을 멈춘다. 오른쪽 위 배속 버튼 옆 톱니(`TopHudView.settingsButton`)로도 연다. 생성기 순서: `GameplayHudBuilder` → `RoomManagementBuilder` → `SettingsBuilder`(앞 둘이 다시 놓은 인스턴스를 배선한다). 타이틀 씬의 옛 설정 창(`SettingsPanelView`)은 따로 남아 있다.
- 지도 클릭(`DungeonGraphController.IsPointerOverUi`)은 화면 UI의 어떤 그림에 닿아도 막힌다(월드 공간 캔버스만 통과). 창·패널 바탕은 `UiKit.Panel(..., raycast: true)`로 클릭을 받게 만들어 뒤의 방이 눌리지 않게 한다. 글자만 있고 바탕이 없는 자리는 뒤로 통과한다.

- 2026-10-26 승인 배치: 브리핑(위 104) 바로 아래 기록판(위 288)을 고정하고 오른쪽 열·목표·영업 시작 폭을 380으로 통일한다. 긴 브리핑을 펼칠 때 기록판 전체를 숨긴다. 방 상세와 브리핑의 숨김은 별도로 관리한다. 왼쪽 아래 도크는 684×112, 버튼·글자 크기는 유지하며 설치·보유 목록·안내는 도크 위 8 간격이다. 기존 프리팹과 생성기를 함께 수정하고 씬 인스턴스는 재생성하지 않는다.

## 유지하는 원칙

1. **디자인은 목업 → 구현 순서로 진행한다.**
2. **UI 동작 코드는 `Assets/01.Code/UI/` 아래에 역할별 폴더로 나눠 만든다.**
   * God class 금지. 화면 하나를 한 클래스가 전부 처리하지 않는다.
   * 역할 분리 기준: 판단(위 표의 컴포넌트·프레젠터) / 화면 조립(Controller) / 영역 단위 뷰(View) / 표시용 데이터(ViewModel, `Assets/01.Code/UI/ViewModels/`).
   * 뷰는 판단을 하지 않는다. 판단 컴포넌트의 값을 그리고 공개 함수만 부른다.
3. **모양은 A안 "장부형"이다(2026-10-18 사용자 선택).** 검은 석판 바탕 + 금빛 테두리 + 양피지 글자, 둥근 모서리 8.
   * 색은 `HudPalette`(`Assets/01.Code/UI/Hud/HudPalette.cs`)의 의미값만 쓴다. 화면 코드에 색을 직접 적지 않는다. 수입 `Gain`·지출 `Loss`·경고 `Warn`·위험 `Danger`·마력 `Magic`은 모든 화면에서 같은 뜻이다.
   * 배치 원칙: 자원은 왼쪽 위 장부 하나, 조작(배속)·상황(브리핑·진행)은 오른쪽 위, 주 행동(영업 시작)은 오른쪽 아래. 지도 가운데와 아래 가운데는 비운다. 긴 설명은 "자세히"로 펼친다.
   * 프리팹은 손으로 만들지 않는다. 에디터 생성기(`Assets/Editor/*Builder.cs`)가 `UiKit`(바탕·테두리 그림 생성, 패널·칩·막대·글자·버튼)으로 만들고 `UiSceneInstaller`로 SampleScene에 놓아 배선한다. Unity CLI로 `XxxBuilder.BuildAll()`을 부른다. 새 화면도 같은 방식으로 만든다.
   * 테두리 있는 버튼은 `UiFrameButton`(고름·강조는 `SetSelected`로 금색 테두리, 팝업처럼 역할이 바뀌면 `SetStyle`).
   * 글자 하나뿐인 버튼은 팩 버튼 면을 색 그대로 쓴다(2026-10-20 사용자 선택 A안, `UiKit.ApplyButtonFaces`): 보통 Black·주요 Gold·위험 Red, 고르면 Gold(주요는 Green). 면이 밝아 글자는 어둡게 — 버튼 글자 색은 `Label.color`에 직접 넣지 말고 `UiFrameButton.SetLabelColor`로 넣는다(팩 면이면 어두운 쪽으로 당김). 팝업 역할은 `SetFace`. 높이 44 미만 버튼은 테두리 1배. 아이콘·둘째 줄 글자가 든 카드·목록 줄(설치 카드·침입 파티 줄·지원자)은 패널 테두리 그대로다.
   * 기본 글꼴은 `x10y12pxDenkiChipHangul SDF`(10×12 픽셀 한글, 2026-12-10, 예전 The Jamsil 5 Bold는 지움)다. `…`·`↑→`·`×`·`−`는 있고 `▾`·`▴`는 확인하지 않았다. 넘치는 한 줄은 잘린다.
   * 패널·버튼 테두리는 픽셀 UI 팩 SuperGUIBundle(`Assets/04.Sprites/UI/SuperGUIBundle`, Black 테마, 2026-10-20 사용자 선택)의 사슬 테두리·나선 모서리다. `UiKit.FrameFillSprite`·`FrameLineSprite`(`Skin/Ledger/FrameFill`·`FrameLine`, 흰 그림이라 `HudPalette` 색으로 칠함)를 2배·되풀이(`UiKit.ApplyPixelFrame`)로 그린다. 막대·칩·스크롤바·슬라이더는 둥근 그림(`RoundFill`)이다. 배속 버튼은 팩 기호(`UiKit.ButtonGlyph`), 금화 앞에는 팩 금화(`UiKit.Coin`).
   * 이미 만든 프리팹의 그림만 바꿀 때는 생성기를 다시 돌리지 말고 `UiSkinRefresher.RefreshAll()`로 프리팹 안에서 바꾼다(생성기는 씬 인스턴스를 새로 놓아 씬이 바뀐다).
   * 팩 원본의 가져오기 설정은 건드리지 않는다. 쓸 그림은 `UiKit`이 잘라 `Skin/Ledger/`에 점 필터 픽셀 그림으로 만든다.
   * 옛 Silver 테두리 그림(`Assets/09.UI/Skin/Silver/`)은 쓰지 않는다.
4. **범용 팝업은 `PopupController.Show(PopupRequest....)`로 띄운다.** 특수한 팝업이 필요하면 사용자에게 사전 설계를 묻는다.
5. **레이아웃 크기는 내용에 따라 변하지 않는다.** 텍스트 길이, 조건부 요소의 유무, 스크롤바의 유무 때문에 패널·푸터·상세창·버튼의 크기나 위치가 달라지면 안 된다.
   * 고정 영역(헤더·탭·푸터·상세창·액션 버튼)은 크기를 명시한다. 남는 공간을 쓰는 영역은 하나만 둔다.
   * 조건부 요소(경고문·배지·보조 라벨)는 자리를 예약해 두고 숨긴다. 영역 전체를 바꿀 때만 자리를 없앤다.
   * 상태에 따라 문구가 바뀌는 버튼·숫자 칸은 가장 긴 내용 기준 고정 폭이다.
   * 길이가 데이터마다 다른 텍스트는 가장 긴 실제 데이터 기준으로 영역을 정하고, 넘치면 말줄임 + 툴팁.
   * 스크롤바가 레이아웃을 흔들지 않게 거터를 항상 확보한다. 핵심 조작 영역(구매·확정 버튼 줄 등)에는 스크롤을 두지 않는다.
   * **검증:** 빈 목록/가득 찬 목록, 가장 짧은/긴 텍스트, 조건부 요소 on/off, 버튼 상태 전부를 번갈아 바꿔도 영역 경계가 움직이지 않는지 본다.

## UI 입력 초기화·재로드 (2026-10-26)
- 비직렬화 UnityAction 콜백 배열과 기록판 표시 캐시는 Awake에서만 초기화하지 않는다. OnEnable에서도 EnsureRuntimeState로 누락된 값을 복구한다. 일반 재활성화에서는 기존 콜백을 유지하고 같은 인스턴스로 구독·해제한다.
- OnDisable은 Awake 전·캐시 소실 상태도 허용한다. 단순 null 검사로 화면 전체를 중단하지 말고 활성화 때 정상 입력을 복구한다. 회귀는 AssetWiringTests.UiLifecycle_RebuildsLostCallbacksWithoutAwake(실제 프리팹 11개 컴포넌트)를 사용한다.
- UI 콜백 복구를 게임 전체 상태의 재로드 지원으로 해석하지 않는다. 2026-10-26 후속 작업에서 비용 장부·일차 참조의 재로드 보존을 검증했다(경제 규칙·EconomyReloadDesign). 다른 매니저의 런타임 상태는 별도 검증 대상이다.

- 정산표 한 화면 장부(2026-10-27 승인, `Docs/Design/SettlementLedgerUiDesign.md`): 탭 셋(오늘 정산·계약/부채·유닛 상점). 오늘 정산은 위 띠(수입·지출·낮에 이미 반영·남은 운영 자금), 왼쪽 수입·지출 한 장부, 오른쪽 전과 칩 6자리 고정, 맨 아래 해금 한 줄 + "목록". 값은 `SettlementOverviewPresenter`가 만들고 `SettlementSummaryPane`은 그리기만 한다. 위험 메모는 칩이 넘쳐도 남기고, 해금 목록은 매 정산마다 접힌다. `SettlementBuilder.BuildAll()`은 씬 인스턴스를 다시 놓으면서 ESC 라우터도 다시 잇는다(`SettingsBuilder.WireEscapeRouter`).
- 결과 정보 밀도(2026-10-26 승인, 정산 쪽은 위 한 화면 장부로 대체): 판 종료 기본 전과는 처치·보스 2줄, 전체 통계에서 기존 8줄을 보인다. 새 결과는 요약으로 초기화하고 글자 크기·금액 계산·진행도·새 해금·씬 전환은 유지한다. 설계: Docs/Design/ResultInformationDensityDesign.md.
