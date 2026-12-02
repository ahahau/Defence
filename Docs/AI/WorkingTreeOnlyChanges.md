# 작업 폴더에만 있는 던전 FTL 변경 (2026-11-26 정리)

다른 작업이 아직 커밋하지 않은 코드 위에 올라가 있어 따로 커밋하지 못한 변경 목록이다. 그 작업이 해당 파일을 커밋할 때 **아래 줄을 지우거나 되돌리지 말고 함께 커밋**해야 한다. 각 변경은 플레이 모드로 확인했고 빌드 오류는 0이다. 결정·확인 기록은 `Sequences.md`와 `Docs/Design/DungeonFtlDemoRunDesign.md`에 있다.

## 코드

| 파일 · 위치 | 내 변경 | 기대는 다른 작업의 커밋 전 코드 | 결정 |
|---|---|---|---|
| `Assets/01.Code/UI/Run/RunTrapControlView.cs` · `ReadyStatus`, `_readyStatus`, `MaxShownCount`, `Render`의 `ready ?` 줄 | 함정 패널 "발동 가능 · 범위에 N명", 금고로 가는 도적이 있으면 "(금고 가는 도적 N)" | 문자열 상태로 바꾼 `Render`(`_shownStatus`, `ResolveReservation`, `BlockedStatus`) | 2026-11-25 "첫 함정 안내 B", "범위 줄에 도적 표시" |
| `Assets/01.Code/UI/Run/RunSessionController.cs` · `ShowUpkeep`의 `upkeepFirst` | 살 수 있는 정비가 없으면 "지도로"가 주 버튼 | `canAffordUpkeep`와 경고 "금화가 모자랍니다" | 2026-11-25 "정비 첫 화면 버튼" |
| `Assets/01.Code/UI/Run/RunSessionController.cs` · `ShowUpkeep`의 `warning` 줄 끝 `: RetreatWarning(state)`, 새 함수 `RetreatWarning` | 치료할 금화가 있고 30% 아래 부하가 있으면 경고 줄 "오크 주술사 바로 후퇴"(여럿이면 "부하 N명 바로 후퇴") | 같은 `warning` 줄(`canAffordUpkeep`) | 2026-11-26 "B 첫 화면 경고 줄" |
| `Assets/01.Code/UI/Run/RunSessionController.cs` · `ShowUpkeep`의 `warning` 줄 `BeforeRaid ? (hurt > 0 ? RaidHealNotice : null)` | 공병전 뒤 정비 경고 줄 "원정 승리 시 모두 회복"(`BeforeRaid`·`RaidHealNotice`와 치료 상세 효과 줄은 커밋함) | 같은 `warning` 줄(`canAffordUpkeep`, `RetreatWarning`) | 2026-11-26 "정비 화면에 한 줄 · 둘 다 고침" |
| `Assets/01.Code/UI/Run/RunSessionController.cs` · `ShowPreparation`의 "앞 칸 결과" 묶음(`_text`) | "원정 승리 · 부하 회복 · 마력 +1" 글, "마력 넘침 · 함정 충전 3.5초" 줄, 첫 판 보호 줄과 그 튜토리얼 조건(`&& _tutorial == null`), 요약 머리 `{heading}\n{_text}{detail}` | 준비 화면 "앞 칸 결과" 묶음(원정 결과·잃은 부하 줄) | 2026-11-23 "D 적용"·"첫 판 보호"·원정 보상, 2026-11-26 튜토리얼 글 |
| `Assets/01.Code/UI/Run/RunRouteMapPresenter.cs` · `AppendGuaranteedExchanges`와 사건 칸의 호출 한 줄, 원정 칸 글 "승리 시 부하 모두 회복·정예전 마력 +1 · 후퇴해도 런 계속" | 사건 칸 "꼭 나옴 · 부하 체력 → 심장 +10 · 심장 5 → 부하 복귀"(낼 수 없으면 "(부족)") | `Body(node, canEnter)`, `AppendMerchant`, 사건 두 줄 설명, 부상자 수(2026-11-12 지도 변경) | 2026-11-25 "갈림길 거래 한 줄", 원정 보상 |
| `Assets/01.Code/Run/RunTelegraphRules.cs` · 폭파의 이웃 방 피해 반복 안 `if (link.IsFloorLink) continue;` | 층간 복도 건너 다른 층 방은 폭파 이웃으로 치지 않음 | 이웃 시설 피해(`NeighborSystemDamage`) 반복 | 2026-12-01 "층간 복도 구현", "이대로 둠" |
| `Assets/01.Code/UI/Run/RunSessionController.cs` · `Advance`의 `if (trapControl != null && _queuedTrap == _trapRoom) trapControl.ResolveReservation(activated);`와 `Render(..., _queuedTrap >= 0 && _queuedTrap == _trapRoom)` | 다른 층 함정의 예약 결과를 지금 패널에 쓰지 않음 | 예약 취소 이유 표시(`ResolveReservation`)와 두 인자 `Render` | 2026-12-01 "함정 패널 구현" |
| `Assets/01.Code/Run/RunBattleDirector.cs` · `TryBlastStatus`, `PredictBlasts`, `ReachFromHeart`, `PlateStatus`의 첫 폭파 줄 | 폭파 예고 중 이름판 "폭파 · 16→8", "폭파 · 고장", "폭파 · 전력 끊김". 앞선 `HasNeighborBlastRisk`("폭파 · 시설 피해")를 대신한다 | `RunTelegraphSkillEffectSO.NeighborSystemDamage`, `RunTelegraphRules`의 이웃 시설 피해, `RunEffect_PowderBlast.asset` 값 | 2026-11-26 "폭파 피해 구분" |

| `Assets/00.Scenes/DungeonRun.unity` · RunHud의 `Ledger` 폭 460, `Goal` x 490, `FloorTabs` x 1014 | 층 탭이 멈춤 버튼에 가리지 않게 위 막대를 왼쪽으로 당김. `RunTopBarLayoutBuilder.Apply()`(커밋함)로 다시 만들 수 있다 | 씬의 다른 미커밋 변경(약 3700줄) | 2026-12-01 "장부·목표 막대를 왼쪽으로" |
| `Assets/00.Scenes/DungeonRun.unity` · RunHud의 `RoomPanel_8`·`RoomPanel_9`와 `RunBattleDirector.roomPanels` 10칸 | 방이 10개인 2구역에서 2층 금고·심장 이름판이 없던 것을 채움. `RunRoomPanelBuilder.Apply()`(커밋 대상)로 다시 만들 수 있다 | 씬의 다른 미커밋 변경 | 2026-12-01 "이름판 늘리기" |
| `Assets/00.Scenes/DungeonRun.unity` · `RunRoomUpgrade` 프리팹 인스턴스, `RunSessionController.roomUpgradeWindow`, ESC 라우터 `windows`에 방 강화 창 | 정비의 "방 강화" 버튼이 여는 창. `RunRoomUpgradeBuilder.BuildAll()`(커밋함)로 다시 놓을 수 있다. 비어 있으면 정비에 방 강화 버튼이 없다 | 씬의 다른 미커밋 변경 | 2026-12-02 "방 레벨" |

## 문서

| 파일 | 내 변경 | 사정 |
|---|---|---|
| `CLAUDE.md` · 게임 방향의 자원 줄 | 기본 용량 3, 늘리는 길(상인 최대 +2·마력 결정·원정 승리 정예전 +1), 방 칸 합 4와 넘친 용량의 함정 충전 3.5초 | 다른 작업이 CLAUDE.md를 다시 쓰는 중이라 그 안에만 있다 |
| `Docs/Design/DungeonFtlMetaProgressionDesign.md` · 지금 적용 표 | 가격 15 / 50 / 75 | 다른 작업이 만든 아직 추적하지 않는 문서다 |
| `Docs/Design/DungeonFtlTutorialDesign.md` · 머리와 "지금 구현" 절 | 2026-11-25 구현한 튜토리얼 구성(단계 여섯, 도적 2명, 함정 마력 0 시작) | 다른 작업이 만든 아직 추적하지 않는 문서다 |
| `Docs/Design/DungeonFtlDesignReview.md` · 맨 위 "2026-11-27 결정 반영과 남은 것" 절, 충전 5초 되돌림 줄과 첫 구매 25점 줄 끝 괄호 | 2026-11-25 우선순위 항목별 지금 상태 표 | 다른 작업이 만든 아직 추적하지 않는 문서다 |
| `Docs/Design/DungeonFtlDesignIndex.md`가 가리키는 기획 문서 53개 | (내 변경 아님) | 아직 추적하지 않아 목록의 링크는 로컬에서만 열린다 |

## 커밋할 때 확인

- 위 파일을 커밋한 뒤 `dotnet build DungeonKeeper.Runtime.csproj`가 오류 0인지 본다.
- 화면으로는 도적전 함정 패널, 정비 첫 화면(금화 10), 지도 사건 칸(심장 15·부하 잃음), 정예전 가운데 폭파 예고의 이름판을 보면 된다.
- 이 목록의 줄이 모두 커밋되면 이 문서를 지운다.
- 마지막 점검(2026-11-26 저녁): 코드 여섯 줄과 문서 셋 모두 작업 폴더에 있고 HEAD에는 아직 없다. `dotnet build DungeonKeeper.Runtime.csproj` 오류 0.
- 마지막 점검(2026-11-30): 위 코드 여섯 줄은 모두 작업 폴더에만 있다(HEAD에 없음). 2026-11-29~30에 커밋한 내 변경은 작업 폴더와 HEAD 양쪽에 있다. 확인한 것은 정산 적립 `SettleMeta`, 어려움 충전 5.5초, 정예 궁수 목표 고르기(`EliteArcherTarget`·`ShowEliteArcherChoice`·`SelectedArcherChoice`)다. 작업 폴더 빌드는 오류 0이다.
- **HEAD 단독 빌드 틈(2026-11-30 발견):** HEAD의 `Assets/01.Code`만 따로 풀어 빌드하면 오류 26개가 난다. 모두 `HudPalette`에 없는 색 이름이다(`DoorLocked`·`DungeonFloor`·`RoomTrap`·`TelegraphBand`·`TargetLine`·`AffinityMagic` 등). 이 색을 쓰는 `RunGridView`·`RunTelegraphView`·`RunVisualPalette`·`RunBattleDirector`는 예전에 커밋됐다. 그런데 색을 정의한 `Assets/01.Code/UI/Hud/HudPalette.cs`의 28줄 추가는 아직 작업 폴더에만 있다. 작업 폴더의 `HudPalette.cs`를 넣으면 HEAD도 오류 0이다. → 사용자 결정 "Commit those lines"로 이 28줄(색 정의 26줄 + 머리 주석·빈 줄)을 커밋했다. 이 파일의 작업 폴더 변경은 그것뿐이었다.
- HEAD 단독 빌드 재확인(2026-11-30, HudPalette와 알림 보강 커밋 뒤): HEAD의 `Assets/01.Code` 593개 파일만 따로 풀어 빌드하면 오류 0이다. 작업 폴더에만 있는 새 파일 12개는 뺐다.
- 마지막 점검(2026-11-30 저녁):
  - 위 코드 여섯 줄(함정 패널 상태, 정비 첫 화면 버튼·경고 줄, 준비 화면 앞 칸 결과, 지도 사건 칸 거래, 폭파 이름판)은 여전히 작업 폴더에만 있다.
  - 이날 내가 같은 파일(`RunSessionController`·`RunRouteMapPresenter`·`RunCrisisMonitor`·`RunCrisisKind`)에 넣은 변경은 HEAD 위에 내 줄만 얹어 커밋했고, 작업 폴더에도 같은 줄이 있다. 해당 변경은 정예 궁수 목표 고르기(지도·정비 창 단추), 알림 A·B·C와 C의 4초 고정, 팝업 문구 줄바꿈이다. 그래서 다른 작업이 이 파일들을 커밋할 때 작업 폴더 판을 그대로 커밋해도 내 줄이 빠지지 않는다.
  - 작업 폴더 빌드 오류 0, HEAD 단독 빌드(593개 파일) 오류 0이다.
- 마지막 점검(2026-11-30 밤):
  - 위 코드 여섯 줄은 여전히 작업 폴더에만 있다(`MaxShownCount`·`upkeepFirst`·`RetreatWarning`·`RaidHealNotice` 경고 줄·"함정 충전 3.5초"·`AppendGuaranteedExchanges`·`PredictBlasts` 모두 HEAD 0곳).
  - 저녁 점검 뒤 `Assets/01.Code`에 들어간 커밋은 없다. 그 뒤 커밋은 모두 문서다. 그래서 HEAD 코드는 저녁에 단독 빌드로 확인한 그대로다(오류 0, 다시 풀어 빌드하지는 않음).
  - 작업 폴더 빌드(`dotnet build DungeonKeeper.Runtime.csproj`)는 오류 0이다.
- 마지막 점검(2026-11-30 자정 무렵):
  - 위 코드 여섯 줄은 여전히 작업 폴더에만 있다(HEAD 0곳).
  - 밤 점검 뒤 코드 커밋은 하나다. 정예 궁수 목표 팝업의 샘 문구 "샘·금고 나눠 지킴"(`RunSessionController.EliteArcherChoiceMessage`)으로, HEAD 위에 이 한 줄만 얹어 커밋했고 작업 폴더에도 같은 줄이 있다.
  - HEAD 단독 빌드(`Assets/01.Code` 593개 파일, 작업 폴더에만 있는 새 파일 12개 제외) 오류 0, 작업 폴더 빌드 오류 0이다.
- 마지막 점검(2026-12-01 오후):
  - 위 코드 여섯 줄은 여전히 작업 폴더에만 있다(HEAD 0곳).
  - 12-01에 커밋한 내 코드 셋은 HEAD와 작업 폴더 양쪽에 있다. 알림 C 두 틈(`RunCrisisMonitor`의 시작 방 기록·`_emptiedRoom`), 튜토리얼 마지막 한 발(`RunTutorialProgress.ObserveFinish`, `RunSessionController.Advance` 한 줄), 배속 로그(`RunBattleDirector.SetSpeed` 두 줄)다. 세 파일 모두 다른 작업의 변경이 섞여 있어 HEAD 위에 내 줄만 얹어 커밋했다. `RunCrisisMonitor`의 `IsMinionLowHealth` 줄은 다른 작업 것이라 작업 폴더에만 있다.
  - HEAD 단독 빌드(593개 파일) 오류 0, 작업 폴더 빌드 오류 0이다.
