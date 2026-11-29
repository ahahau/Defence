# 던전 FTL 기획 문서 목록

2026-11-25 작성(사용자 "기획 목록 먼저"). 던전 FTL 기획 문서를 상태별로 찾을 수 있는 목록이다. 규칙이 서로 다르면 **기준 문서 → 구현 요약 → 시연 런 기록** 순으로 따른다. 2026-11-29에 구체화한 후보는 아래 후보 묶음과 로드맵에서 볼 수 있다. [최근 비교 순서](DungeonFtlRoadmapDesign.md#2026-11-29-후보를-함께-보기-전에-확인할-것) · [첫 투자부터 원정과 공성까지의 비교](DungeonFtlRoadmapDesign.md#2026-11-29-같은-선택을-원정과-공성까지-따라간다)

상태 표시:
- **기준**: 사용자가 정한 규칙. 다른 문서가 이것과 다르면 이것이 맞다.
- **반영**: 일부 또는 전부가 지금 코드에 들어갔다. 들어간 범위는 해당 문서와 `Sequences.md`에 있다.
- **후보**: 비교안. 수치와 채택은 미정이다. 문서의 수치는 계산·가정 입력이며, 사용자가 정한 값이 아니다.

## 1. 기준과 지금 상태

| 문서 | 상태 | 내용 |
|---|---|---|
| [DungeonFtlDesign](DungeonFtlDesign.md) | 기준 | 게임 정체성, 런·지도, 방·자원, 부하, 적, 보상·메타, 전투. 최종 8구역 구조 |
| [DungeonFtlImplementationDesign](DungeonFtlImplementationDesign.md) | 기준 | "0. 현재 시연 규칙 요약"이 지금 코드의 수치표. 나머지는 변경 이력 |
| [DungeonFtlDemoRunDesign](DungeonFtlDemoRunDesign.md) | 기준 | 1구역 시연 런. 맨 위 "미정 항목 현황"과 "지금 상태"가 요약, 아래는 날짜별 실험·결정 기록 |
| [DungeonFtlRoadmapDesign](DungeonFtlRoadmapDesign.md) | 기준 | 시연 이후 3구역 확장과 왕국 공성까지의 순서 |
| [DungeonFtlThreeEncounterDesign](DungeonFtlThreeEncounterDesign.md) | 반영 | 연속 침입 3판(손실 이월). 시연 런의 바탕 |
| [DungeonFtlPresentationDesign](DungeonFtlPresentationDesign.md) | 반영 | 연출·HUD·첫 판 안내. 알림 우선순위·심장 침투 초읽기·폭파 경고 반영 |
| [DungeonFtlGameComparison](DungeonFtlGameComparison.md) | 기준(근거) | 비슷한 게임과의 비교. 11-29의 다음 전투·소리·상인·깊은 층 비교와 이전 결정의 근거 |
| [DungeonFtlMetaProgressionDesign](DungeonFtlMetaProgressionDesign.md) | 반영 | 영구 강화. 부하 체력 +2×2·시작 금화 +10×3·가격 15/50/75 적용(첫 단계 15는 사용자 결정, 나머지는 제안 값), 그 밖의 후보는 미정 |
| [DungeonFtlTutorialDesign](DungeonFtlTutorialDesign.md) | 반영 | 별도 튜토리얼 전투. 단계별 여섯 조작·도적 2명·질 수 없음(2026-11-25 사용자 결정, 구현) |
| [DungeonFtlDesignReview](DungeonFtlDesignReview.md) | 점검 | 기획과 코드의 차이, 첫 도적전의 함정 기회와 실제 발동, 다음 정비에서 볼 것 |
| [DungeonFtlCandidateAudit](DungeonFtlCandidateAudit.md) | 점검 | 11-27~11-29 후보 106건의 묶음과 문제점, 거르는 문턱(사용자 결정), 시연 전투 후보 48판 비교(보류 11 · 뺌 6 · 남은 7), 시뮬레이션 기준 정책 "기다림". 맨 위 0절이 지금 상태 |
| [첫 방어에서 2구역까지의 선택 비교](DungeonFtlFirstTwoSectorsComparisonDesign.md) | 후보 | 첫 함정·금고 회수 뒤 달라진 구매, 2구역의 첫 충전과 수리 분담, 두 층 연결과 손실 이월 |

## 2. 시연 개선 후보 (지금 1구역 시연에 바로 닿는 것)

모두 후보이고 채택은 미정이다. 첫 사람 플레이에서 막힌 곳(공병전 전 정비, 첫 함정)과 관련된 것을 위에 뒀다.

| 문서 | 다루는 질문 |
|---|---|
| [FirstDefenseFeedback](DungeonFtlFirstDefenseFeedbackDesign.md) | 첫 도적전에서 함정을 쓰는 이유, 공병전 전 정비를 읽게 하기 |
| [DecisionReadability](DungeonFtlDecisionReadabilityDesign.md) | 정예 위기 읽기, 둘째 갈림길에서 지금 할 수 있는 거래 보이기 |
| [DecisionLoop](DungeonFtlDecisionLoopDesign.md) | 무엇을 먼저 지키나. 지휘 재미 검토와 클릭 목업 |
| [PriorityPrototype](DungeonFtlPriorityPrototypeDesign.md) | 우선 후보 다섯 장면의 화면·입력 순서와 목업 |
| [CombatDecisions](DungeonFtlCombatDecisionsDesign.md) | 공병 폭파 대응(차단·대피), 방 연결 |
| [EliteFinalWave](DungeonFtlEliteFinalWaveDesign.md) | 정예전 마지막 무리에서 심장 방어와 길목 유지 |
| [WaveSequencing](DungeonFtlWaveSequencingDesign.md) | 공병전 둘째 무리의 입장 순서만 바꾸기 |
| [RaidPreparationHandoff](DungeonFtlRaidPreparationHandoffDesign.md) | 공병전 손실이 원정 명단·정예전 마력에 닿는지 |
| [BattleRecap](DungeonFtlBattleRecapDesign.md) | 정산에서 마지막 심장 위기 한 장면 돌아보기 |
| [Difficulty](DungeonFtlDifficultyDesign.md) | 어려움 손잡이, 정예전 간격 |
| [RepairAndRecovery](DungeonFtlRepairAndRecoveryDesign.md) | 방 고장·수리와 전투 사이 정비 |
| [PowerAllocation](DungeonFtlPowerAllocationDesign.md) | 마력 배정·재배분·이월 |
| [PausedCommands](DungeonFtlPausedCommandsDesign.md) | 멈춤 중 명령과 함정 예약 |
| [Engagement](DungeonFtlEngagementDesign.md) | 자동 교전과 증원 명령 |
| [RetreatAndRelief](DungeonFtlRetreatAndReliefDesign.md) | 부하 교대, 샘까지 후퇴 |
| [VaultDefense](DungeonFtlVaultDefenseDesign.md) | 금고 방어와 도적의 탈취금 |
| [IntruderRouting](DungeonFtlIntruderRoutingDesign.md) | 침입 경로와 길목 방어 |
| [DefenseClock](DungeonFtlDefenseClockDesign.md) | 제한 시간 승리와 마지막 적 |
| [DamageAffinity](DungeonFtlDamageAffinityDesign.md) | 상성이 처치·예고 대응을 바꾸는 장면 |
| [DoorControl](DungeonFtlDoorControlDesign.md) | 문 제어와 화염구 차단 |
| [RunEdgeCases](DungeonFtlRunEdgeCasesDesign.md) | 선택이 사라지는 구간 여덟 장면 |
| [CrossSystem](DungeonFtlCrossSystemDesign.md) | 전투·정비·경로를 잇는 비교. 같은 심장 수리로 들어오는 후보와 차단 타이밍이 겹치는 경우 |

## 3. 후보 묶음 (여러 안을 한데 모은 것)

| 문서 | 내용 |
|---|---|
| [CandidatePortfolio](DungeonFtlCandidatePortfolioDesign.md) | 함정 충전·경유 명령·원정·정비·출발 보정 등 10가지의 대조 장면과 보류 기준 |
| [EncounterAndRouteCandidates](DungeonFtlEncounterAndRouteCandidatesDesign.md) | 침입·원정·경로 후보 9가지 |
| [RosterAndRewardCandidates](DungeonFtlRosterAndRewardCandidatesDesign.md) | 자리 지키기·복도 협공·치료 분배·유물 진열·장비 등 9가지의 대조 장면 |
| [SystemsAndRunCandidates](DungeonFtlSystemsAndRunCandidatesDesign.md) | 시설·적 행동·런 운영 18가지. 표에서 각 후보의 시간·비용과 대조 조건으로 이동 |

## 4. 정식판 시스템 후보 (기준 문서에 방향만 있고 시연에는 없는 것)

| 문서 | 기준 문서의 항목 |
|---|---|
| [RoomLevels](DungeonFtlRoomLevelsDesign.md) | 방 레벨과 방별 마력 상한 |
| [TrapModules](DungeonFtlTrapModulesDesign.md) | 함정 교체 |
| [MagicBarrier](DungeonFtlMagicBarrierDesign.md) | 마법 방벽 |
| [Prison](DungeonFtlPrisonDesign.md) | 굴 감옥과 포로 전환 |
| [WatchRoom](DungeonFtlWatchRoomDesign.md) | 감시실과 원정 정찰 |
| [Teleporter](DungeonFtlTeleporterDesign.md) | 전송 방과 귀환 |
| [MinionEquipment](DungeonFtlMinionEquipmentDesign.md) | 부하 장비 두 칸 |
| [MinionProgression](DungeonFtlMinionProgressionDesign.md) | 부하 레벨·스킬·방 숙련 |
| [RosterAndGrowth](DungeonFtlRosterAndGrowthDesign.md) | 부하 역할과 런 중 성장 |
| [RelicBuilds](DungeonFtlRelicBuildsDesign.md) | 유물 조합 |
| [RelicOffers](DungeonFtlRelicOffersDesign.md) | 유물 제안과 구입 시점 |
| [StoryEvents](DungeonFtlStoryEventsDesign.md) | 사건 선택과 후속 결과 |
| [EventCatalog](DungeonFtlEventCatalogDesign.md) | 사건 배치와 콘텐츠 범위(목표 100개) |
| [RestNode](DungeonFtlRestNodeDesign.md) | 휴식·수리 칸 |
| [RoutePressure](DungeonFtlRoutePressureDesign.md) | 지도 분기와 수배도 |
| [IntruderParties](DungeonFtlIntruderPartiesDesign.md) | 침입 파티 구성과 역할 |
| [RaidAndReturn](DungeonFtlRaidAndReturnDesign.md) | 원정 경로와 귀환 |
| [TreasureRaid](DungeonFtlTreasureRaidDesign.md) | 마을 원정과 보물 목표 |
| [RivalDungeon](DungeonFtlRivalDungeonDesign.md) | 경쟁 던전 원정 |

## 5. 구역 확장 후보 (2구역 이후)

| 문서 | 내용 |
|---|---|
| [SecondSectorPrototype](DungeonFtlSecondSectorPrototypeDesign.md) | 2구역 검증: 두 층 전투 한 판과 앞뒤 지도 |
| [SectorSiege](DungeonFtlSectorSiegeDesign.md) | 층 추가와 공성 |
| [SectorProgression](DungeonFtlSectorProgressionDesign.md) | 8구역 경로와 전투 변주, 3구역 검증판 |
| [FinalCommander](DungeonFtlFinalCommanderDesign.md) | 최종 기사단장과 공성 증원 |
| [DungeonLayouts](DungeonFtlDungeonLayoutsDesign.md) | 시작 던전 형태 3개 |

## 6. 목업

| 파일 | 연결 문서 |
|---|---|
| [DungeonFtlEliteHudMockup.html](Mockups/DungeonFtlEliteHudMockup.html) | Presentation. 정예전 알림·함정 문구(일부 반영) |
| [DungeonFtlDecisionLoop.html](Mockups/DungeonFtlDecisionLoop.html) | DecisionLoop |
| [DungeonFtlPriorityPrototype.html](Mockups/DungeonFtlPriorityPrototype.html) | PriorityPrototype |

## 읽는 순서 제안 (사용자 결정 전)

- 지금 규칙을 알려면 1장의 기준 셋(기준 기획 → 구현 요약 0장 → 시연 런 맨 위)만 읽는다.
- 2장 후보는 기본 마력을 켠 뒤의 첫 사람 플레이 결과를 보고 고르는 것을 제안한다. 지금까지 사람 플레이 두 판은 모두 공병전에서 끝났다.
- 4·5장은 시연 범위 밖이다. 시연을 한 번 확인할 때까지 새 확장 기획을 늘리지 않는 것을 제안한다. 채택 여부는 사용자가 정한다.
