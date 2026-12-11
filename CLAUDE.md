# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

# 던전키퍼 (Dungeon Keeper)

2D 던전 방어 로그라이트 Unity 게임(졸업작품, 개발 중).
Unity 6000.6.3f1 · URP 2D · New Input System · Unity Behavior · Feel · DOTween

**2026-12-08 최신 기획 방향:** 모험가의 채굴·채집과 마력 성장, 타일에 설치하는 광맥·식물, 시설에 붙인 일꾼과의 자동 힘 비교 대결로 전환했다. [채굴·채집 던전 기획](Docs/Design/DungeonHabitatDesign.md)의 확정·제안·미정을 구분해서 읽는다. 2026-12-09 현재 별도 Habitat 씬에서 A ~ D · 안내 · 알림까지 구현돼 있다. 아래 FTL 규칙은 기존 구현의 기록이다. 기존 심장 방어·전력 배분·폭약 대피를 새 요구사항으로 자동 계승하지 않는다. **기준 기획은 `Docs/Design/DungeonHabitatCasualDesign.md`(케주얼 · 켜 두고 구경하는 경영, 우선)와 `Docs/Design/DungeonHabitatDesign.md`(2장 확정 표 · 38장 남은 판정)다. 둘이 어긋나면 케주얼 전환 문서가 우선이다(2026-12-08 사용자).** `DungeonFtlDesign.md`와 FTL 문서는 지금 FTL 시연 빌드의 기록·참조로 남긴다.

**2026-11-05 기획 전환:** 타워 디펜스에 가까운 함정 본편을 **던전 FTL** 방식으로 바꾼다. 기준 문서는 `Docs/Design/DungeonFtlDesign.md` 하나다. 이전 기획 문서는 모두 지웠다. 새 방식은 1구역 시연 런까지 구현했고(2026-11-06), 타이틀의 새 게임·이어하기는 Start(타이틀) → DungeonRun(시연 런)으로 갔다. **2026-12-09부터 Habitat(채집 던전) 씬이 빌드에 있으면 새 게임·이어하기는 Habitat으로 가고 튜토리얼 버튼은 잠긴다(`TitleMenuActions`, 저장 `defence-habitat-v1.json`·`HabitatSave`).** 함정 본편(TrapCampaign)은 빌드에 남아 있지만 `DungeonRun`이 빌드 설정에 있으면 타이틀에서 가지 않는다(`TitleMenuActions`).

**2026-12-10 현재 구현:** 전체 읽기 기준은 `Docs/Design/DungeonHabitatFirstVersionDesign.md` 통합 기획서다. 케주얼 전환 11장 R1~R10의 7노드·사다리·해금·패널 UI·슬라임 첫 배정은 목업 6 기준으로 구현했다. 노드는 곧은 벽의 다양한 모양이며 면적은 48~136칸이다. 저장은 `defence-habitat-v2.json`이고 v1은 읽거나 변환하지 않고 보존한다(2026-12-11 노드 4개를 더해 전체 11개가 되며 저장은 `defence-habitat-v3.json`, v3가 없으면 v2를 옮겨 읽고 v2 파일은 둔다). 목표 8개·도전 7단계(마지막 용사, 이긴 뒤 끝없는 용사 회차, C1~C12)와 필드 효과, 남는 마력을 쓰는 꾸미기 장식 5종(설치 창 장식 탭, 케주얼 전환 14장)도 구현돼 있으며 2026-12-10 플레이 확인 기록은 `Sequences.md`에 있다. 아래 기본판 완료·일꾼 그림 미정 표현은 후속 변경 전 기록으로 읽는다. 게임 규칙 충돌은 최신 사용자 결정을 따른다.

## 작업 규칙

새 채집 던전 작업은 `Docs/Design/DungeonHabitatCasualRules.md`와 `Docs/Design/DungeonHabitatCasualDesign.md`, `Docs/Design/DungeonHabitatImplementationDesign.md` 10-1·10-2를 먼저 읽는다. 케주얼 A ~ D · 안내 · 알림 · 단일 영입 · F1/F2/F3(성장 목표 줄 · 힘 64 상한 · 마지막 시설 보호), R1~R10, 목표 사슬·도전은 구현됐다. 기본판과 후속 기능의 확인 범위는 구현 설계와 `Sequences.md`에서 구분한다. 남는 마력은 손님 부르기(끝없는 단계, 300부터 300씩 오름)에 쓴다(구현 · 플레이 확인). 일꾼은 슬라임 · 돌 골렘 · 꽃눈 3종이고 시설 궁합(골렘 = 수정 광맥, 꽃눈 = 버섯밭, ×1.5 / ×0.75)이 있다(2026-12-10, 케주얼 전환 13장). 앞 파티 기획 `DungeonHabitatDesign.md` 2장·38장은 기록·참조이며 케주얼 규칙과 충돌하면 계승하지 않는다.

1. **모든 변경사항은 `Sequences.md`에 기록한다.** 작업마다 날짜별로, 새 항목을 맨 위에 쌓는다. git 활동(커밋·푸시)은 적지 않는다.
2. **코드를 고치기 전에 사용자 승인을 받는다.** 무엇을 어떻게 고칠지 먼저 설명한다.
3. **작업 전에 해당 규칙 파일을 읽는다.** (`.claude/rules/`, 아래 표)
4. **기획에 빈 곳이나 이해 안 되는 부분이 있으면 추론하지 말고 사용자에게 묻는다.** 기획 문서에 없는 게임 규칙·수치·내용을 짐작으로 채우지 않는다. 기획 문서를 쓸 때도 사용자가 정하지 않은 것은 "미정"으로 두고 질문한다(2026-11-05 사용자 지시).
5. **모호하면 질문하고, 선택이 필요하면 옵션을 2개 이상 제시한다.** 코드베이스로 확정할 수 있는 기술 사실은 묻지 않는다.
6. **Unity 연결이 필요한 작업은 Unity CLI로 한다.**
   * 가능한 명령은 `unity --help`, `unity cmd`로 확인한다.
   * `unity status`로 서버가 꺼져 있으면 반드시 사용자에게 알린다.
   * 플레이 모드 실측은 `/playtest` 스킬을 따른다.
7. **플레이와 기존 테스트는 사용자가 요청할 때만 실행한다.** 예외: 던전 FTL의 새 규칙 클래스용으로 새로 쓴 EditMode 테스트는 실행해도 된다(2026-11-05 사용자 허락). 플레이 전에는 사용자 저장(`AppData/LocalLow/DefaultCompany/DungeonKeeper`)을 백업하고, 끝나면 해시로 대조해 되돌린다. 사용자가 그 사이 직접 플레이해 저장이 바뀌었을 수 있으니, 지우기 전에 항상 백업과 대조한다. 검증용 프로젝트 복제 방식은 쓰지 않는다.
   * **2026-11-09 사용자 지시:** 던전 FTL 전체 루프가 끝나기 전까지 테스트는 실행하지도 새로 쓰지도 않는다. 기존 `RunBattleTests`·`RunPreparationTests`에는 지금 규칙과 맞지 않는 실패가 남아 있다(수동 함정, 처치 마력 삭제, 입장 순서, 심장 도달, 1층 자리 변경). 루프가 끝나면 함께 정리한다.
   * 밸런스 확인은 Unity 에디터 시뮬레이션(`unity cmd eval_file`로 `RunBattle`을 직접 돌림, 플레이 모드 없음)으로 해 왔다. 수치는 메모리에서만 바꾸고 되돌린다.
8. 새 작업의 기획서는 `Docs/Design/DungeonHabitatCasualRules.md`·`Docs/Design/DungeonHabitatCasualDesign.md`, 구현 설계는 `Docs/Design/DungeonHabitatImplementationDesign.md`를 먼저 읽는다. 지금 FTL 시연 코드를 고칠 때만 `Docs/Design/DungeonFtlDesign.md`·`DungeonFtlImplementationDesign.md`를 본다. 새 기능 문서는 `Docs/Design/`에 둔다.

| 작업 | 먼저 읽을 규칙 |
|---|---|
| C# 스크립트 작성·수정 (항상) | `csharp-style.md` |
| UI (uGUI) | `ui-rules.md` + 스킬 `ui-ugui`·`game-ui-frontend`·`gaming-ui-state-management`의 `SKILL.md` |
| 플레이어 유닛(부하) | `unit-rules.md` |
| 적(모험가)·파티·보스 | `enemy-rules.md` |
| 건물·시설·함정 | `building-rules.md` |
| 스킬·상태이상 | `skill-rules.md` |
| 유물·물약 | `artifact-rules.md` |
| 대화·글 사건 | `dialogue-rules.md` |
| 효과음·음악 | `audio-rules.md` |
| 테스트 작성·실행 | `test-rules.md` |
| 전투 시스템·엔티티·스탯·연출 (`GameLib`, `BT`, `Combat`) | `combat-rules.md` |
| 매니저·던전 그래프·진행 (`Manager`, `MapCreateSystem`, `Progression`) | `wave-economy-rules.md` |
| 저장·복원 (`Persistence`) | `persistence-rules.md` |

규칙 파일은 `paths:` 머리말에 적힌 경로를 건드릴 때만 자동으로 읽힌다. 경로 밖에서 같은 시스템을 다루면 표를 보고 직접 읽는다. 규칙 파일은 지금 코드의 기술 규칙만 담는다. 게임 규칙은 기획 문서가 기준이다.

프로젝트 스킬:
- `/playtest`: Unity CLI로 플레이 모드를 실측한다.
- `/cs-review`: 커밋 전 C# 변경을 규칙에 맞춰 리뷰한다.
- `/game-ui-frontend`: HUD·메뉴·오버레이 설계 지침. UI 작업 전에 읽는다.
- `/gaming-ui-state-management`: 체력·마력·경험치 막대처럼 상태가 그림을 정하는 게임 UI 패턴. UI 작업 전에 읽는다.
- `/ui-ugui`: Unity uGUI(Canvas·RectTransform·Layout Group·프리팹 UI) 작업 지침. UI 작업 전에 읽는다.

## 기존 FTL 게임 방향 (2026-11-05 이후 기록, 최신 전환 기획은 상단 참조)

**한 문장 정체성(2026-12-03 사용자 확정):** 던전 주인이 되어, 쳐들어오는 모험가에게서 심장을 지키도록 부하를 방에서 방으로 옮겨 지휘한다.

**2026-12-03 좁히기 A안(사용자 결정, 아래 항목보다 우선):** 지킬 것은 심장 하나다(도적도 금고를 노리지 않고 심장으로 간다). 큰 기술은 공병 폭파 하나이고 끊을 수 없으며 방에서 나가야 피한다. 다른 적은 평타만 친다. 함정은 한 단계(충전되면 쏨)다. 런은 1구역의 도적 → 갈래 → 공병 → 갈래 → 정예 → 정산이며, 원정·2구역·수배도·습격은 쓰지 않는다. 옛 규칙 코드는 스위치로 꺼 두었다(`RunBattleSettings.WithFocusedRules`, `RunDemoRoute.SkipsRaid`, `RunDemoCampaign.SectorOneOnly`·`UsesWanted`). 기준 기획 0장이 지금 규칙이다.

- **구도:** 한자리에 고정된 던전을 지키며, 노드 지도를 따라 침입 방어와 원정 공격을 오가는 로그라이트다. 런은 1시간 안팎이고, 실패하면 포인트로 영구 강화를 산다.
- **던전:** FTL처럼 위에서 내려다본 평면도다. 한 층은 가운데 방과 동·서·남·북 방의 5방 십자이고, 층은 버튼으로 바꿔 본다. 방 종류는 심장·금고·함정 방·치유 샘·마법 방벽·문 제어실·감시실·굴 감옥·전송 방이다. 구역을 넘을 때마다 한 층씩 파 내려간다(층 사이 연결은 미정). 지금 1층은 북 함정 방·가운데 문 제어실·서 치유 샘·동 금고·남 심장이고, 입구는 북 방 위 굴이다(2026-11-09 북 함정 방으로 바꿈).
- **자원:** 마력 용량은 기본 3이고 전투 중에는 바뀌지 않으며, 심장에서 이어진 방에만 흐른다. 처치로 마력이 늘지 않는다. 시연판에서는 상인 용량 구매(최대 +2)·마력 결정 유물·원정 승리(정예전만 +1)로 늘어난다. 방에 넣을 수 있는 칸은 합 4(함정 2·샘 1·문 1)이고, 넘친 용량은 그 침입의 함정 충전 3.5초로 바뀐다(`RunDemoCampaign.DefenseSettings`). 금고의 금화가 곧 쓰는 금화다.
- **부하:** 지금 그림을 다시 쓰고 역할은 새로 짠다. 데이터 파일 이름과 그림이 다르다(예: `SlimeBlueUnitData` = 해골 검사, `ShroomUnitData` = 오크 주술사). 부를 때는 데이터의 `Name`을 확인한다. 방 단위로 명령하고, 쓰러지면 그 런에서 잃는다.
- **전투:** 실시간 + 일시정지다(FTL·로보토미식, 2026-11-05 턴제에서 전환). 인물이 복도를 걸어 다니다 마주치면 자동으로 싸운다. 조작은 부하 이동 명령·방 마력·일시정지·배속이다. 규칙은 `Assets/01.Code/Run/RunBattle`(시간 단위 시뮬레이션, EditMode 테스트 `RunBattleTests`)이다. 함정은 전력이 공급되는 동안 충전하고, 차 있고 범위에 적이 있으면 저절로 방 안 적 전원에게 발동한다(2026-12-08 Z1, `RunBattleSettings.AutomaticTraps`, 수동 버튼·예약 없음). 자동 멈춤은 없다(2026-11-12). 위기는 한 줄 알림으로 뜨고 멈춤은 플레이어가 Space로 한다. 심장에 닿은 적은 머물며 계속 친다.
- **함정:** 방 시스템(함정 방)이고 그림 대신 이펙트로 보여 준다. **아이템처럼 보이는 그림을 함정·장치 그림으로 쓰지 않는다.**
- **시연(2026-11-06 범위 확정):** 1구역 시연 런이다. 도적 침입 → 상인 또는 글 사건 → 공병 침입 → 모험가 진지 원정 → 정예 침입 → 정산으로 이어지고, 던전 형태 1개·부하 4종이다. 상세는 `Docs/Design/DungeonFtlDemoRunDesign.md`다. 3구역 확장과 왕국 공성 진지(최종 보스)는 후속 목표다(`Docs/Design/Archive/Old/DungeonFtlRoadmapDesign.md`, 보관).
- **지금 본편 처리:** 새 방식은 새 씬(DungeonRun)에서 만든다. 시연 저장은 본편과 분리된 `defence-dungeon-demo-v1.json`(`RunDemoSave`)이다. 함정 본편(TrapCampaign)은 쓸 코드를 옮긴 뒤 정리한다. SampleScene(예전 경영 판)은 보존돼 있지만 타이틀에서 가지 않는다.

## 코드 구조

- **채집 던전(현재):** 규칙·명령·상태·저장은 `Assets/01.Code/Habitat/`, 입력·표시는 `Assets/01.Code/UI/Habitat/`, 데이터는 `Assets/07.SO/Habitat/`다. `HabitatDirector`가 `HabitatWorld.Tick`과 저장 주기를 돌리고, `HabitatCommands`가 조작을 검사한다. 지도는 `HabitatDefaultMap`, 도전은 별도 `HabitatChallenge` 상태이며 일반 손님 목록과 섞지 않는다. `HabitatSave`는 v2 파일을 독립적으로 저장한다.
- **구성:** 씬에 놓인 MonoBehaviour를 직렬화 참조로 잇는다. 매니저 참조는 `GameScope` 주입으로 이전 중이며 정적 `Current`와 검색 폴백도 남아 있다. 시스템 사이는 `GameEventChannelSO`(`Assets/01.Code/Core/GameEventChannelSO.cs`)와 이벤트 타입(`Assets/01.Code/Events`)으로 잇는다. 데이터는 SO, 진행 중 변하는 값은 런타임 상태에 둔다.
- **엔티티:** `Unit`/`Enemy`는 GameLib `Entity`(`ModuleOwner`)를 상속하고, 모듈은 `Initialize` → `AfterInitialize` 순으로 깨어난다. Unity Behavior 그래프 액션이 `BattleAgent`를 호출해 움직이고, 모든 피해는 `HealthModule.TakeDamage`를 지난다.
- **던전 FTL(이전 시연):** 규칙은 `Assets/01.Code/Run/`이다. `RunBattle`(dt 시뮬레이션, Unity 오브젝트 없음)·`RunNavigation`·`RunTelegraphRules`가 맡고, 데이터는 `Assets/07.SO/Run/`(`RunEncounter_Stage1`·`RunCombatantSO`·스킬 효과 SO)다. 런 진행은 `RunDemoCampaign`·`RunDemoRoute`·`RunDemoSave`, 화면은 `RunBattleDirector`와 `Assets/01.Code/UI/Run/`(`RunSessionController`가 준비·전투·지도·상인·정산을 잇는다)이다. 행동 트리(`BattleAgent`)는 쓰지 않는다. 함정 버튼·화면은 방 번호가 아니라 방 종류로 방을 찾는다.
- **함정 본편:** `Assets/01.Code/Stages/`(StageSession·StagePlacement·StageActor 등)와 `Assets/01.Code/UI/Stages/`. 저장은 프로필(`StageProfile`)과 준비 저장(`StageCheckpointStore`)이다.
- **돈의 두 경로(경영 판):** 즉시 결제(`CostManager`)와 웨이브 후 정산(`ManagementSettlementManager`)을 섞지 않는다. 이중 차감 사고가 있었다.
- **저장:** `SaveAgentRegistry` 인스펙터 배열 순서가 곧 복원 순서다. 복원이 불완전하면 그 판의 이후 저장을 막는다. 다시 불러도 같아야 하는 난수는 전역 `Random` 대신 `RunRandom`으로 뽑는다.

## 폴더 구조

| 경로 | 내용 |
|---|---|
| `Assets/01.Code/` | 게임 코드 (`Code.<Feature>`, asmdef `DungeonKeeper.Runtime`) |
| `Assets/GameLib/Entity/` | 모듈·스탯·센서 기반 (asmdef `DungeonKeeper.GameLib`, 게임 코드 참조 금지) |
| `Assets/07.SO/` | 데이터 SO (유닛·적·건물·웨이브·스킬·유물·대화·스테이지) |
| `Assets/03.Prefabs/` | 프리팹 |
| `Assets/09.UI/` | UI 그림 |
| `Assets/00.Scenes/` | Start(타이틀) → Habitat(현재 경영판). DungeonRun(FTL 시연)·TrapCampaign·SampleScene은 이전 구현이며 빌드에 보존돼 있다 |
| `Assets/04.Sprites/` · `05.Materials/` · `08.Fonts/` | 그림(`Characters`·`Tilesets`·`UI`·`Effects`, 외부 팩 포함)·재질·셰이더·폰트 |
| `Assets/Resources/` | 옛 uGUI 프리팹·스킨(`UI/<이름>`)과 `DOTweenSettings`만. 옮기면 코드의 문자열 경로도 고친다 |
| `Assets/Tests/EditMode/Reflected/` | EditMode 테스트 (asmdef `Defence.EditMode.Tests`) |
| `Docs/Design/` | 기획 문서(2026-12-08 합침, 목록은 `DungeonFtlDesignIndex.md`). 기준 `DungeonFtlDesign.md`, 구현 설계 `DungeonFtlImplementationDesign.md`, 시연 런 `DungeonFtlDemoRunDesign.md`(시뮬레이션·실측 기록 포함), 1구역 재미 묶음 `DungeonFtlLoopBundlesDesign.md`, 1구역 문턱 점검 `DungeonFtlThresholdAuditDesign.md`, 1구역 지휘 후보 `DungeonFtlCommandCandidatesDesign.md`, 발표 준비 `DungeonFtlPresentationPrepDesign.md`, 연출 `DungeonFtlPresentationDesign.md`, 비슷한 게임 비교 `DungeonFtlGameComparison.md`. `Archive/Later/`는 정식판·2구역 이후에 다시 볼 시스템, `Archive/Old/`는 A안 전 후보와 기록(로드맵 · 연속 침입 포함)이다 |
| `Docs/AI/` | 기술 문서(코딩 스타일·GameScope 설계·프로젝트 정적 분석 요약) |

## 빌드·검증

순서: 수정 → `dotnet build` → `unity cmd recompile` → (사용자 요청 시) 테스트 → `/playtest`.
에디터가 보통 열려 있어서 배치모드는 막힌다.

```bash
dotnet build DungeonKeeper.Runtime.csproj -v:q
dotnet build Defence.EditMode.Tests.csproj -v:q
unity cmd recompile
unity cmd run_tests --mode EditMode --filter <테스트 이름 또는 클래스>
unity cmd console --level error --tail 50
```

- 경고 수백 개는 정상이다. **오류 0**이 기준이다.
- 새 .cs 파일은 리프레시 전까지 csproj에 없어서 CS0103/CS0246이 난다. `recompile`을 먼저 돌린다.
- 루트의 `Assembly-CSharp.csproj`, `Defence.PlayMode.Tests.csproj`는 잔재다. 쓰지 않는다.
- 테스트 이름은 `Feature_Behavior` 형식이다. asmdef 경계를 넘는 검증은 기존 리플렉션 패턴을 따른다.
- `Docs/AI/UnityProjectContext.md`는 정적 분석 요약이다. CLAUDE.md와 어긋나면 CLAUDE.md가 맞다.

## 커밋·PR

- 커밋 접두사: `feat:` / `fix:` / `refactor:` / `test:` / `chore:`. 메시지는 영어로 쓴다.
- 다른 세션이 같은 파일을 동시에 고친다. 파일을 통째로 add하지 말고 내 변경만 커밋한다.
- PR에는 목적, 핵심 변경, 실행한 검증과 결과를 적고, UI·씬 변경에는 스크린샷을 붙인다. 민감 영역(아래)은 영향 범위와 회귀 위험을 적는다.

## 하지 말 것

- 외부 에셋(`Feel`, `Plugins`, `csiimnida`, `vHierarchy`, `TextMesh Pro`)을 수정하지 않는다.
- 씬(`.unity`)·프리팹 YAML을 직접 편집하지 않는다. Unity CLI나 에디터 스크립트로 다루고, 어려우면 사용자에게 순서대로 된 배선 작업을 요청한다.
- `ExpeditionMapPrefabInstaller`는 호출처가 없어 보여도 지우지 않는다.
- 한글이 깨지지 않게 UTF-8을 유지한다(CP949로 깨진 적이 있다). PowerShell 5.1에서 한글이 든 스크립트 파일을 실행하지 않는다.
- 민감 영역(`WaveManager`, `DungeonGraphController`, `BattleAgent`, `NodePanelView`, `StageSession`, 정산·복원 순서)은 영향 범위부터 확인한다.
