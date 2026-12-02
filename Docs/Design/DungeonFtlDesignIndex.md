# 던전 FTL 기획 문서 목록

던전 FTL의 핵심은 **위기를 보고 부하·마력·함정 중 무엇을 움직일지 고르고, 그 결과로 다음 전투를 준비하는 것**이다. 1구역 시연에서 이 흐름을 확인한 뒤, 같은 선택이 두 층의 배치로 이어지는지 본다. [전투 재미의 기준](DungeonFtlDesign.md#1-게임-정체성)

## 먼저 읽을 곳

| 지금 하려는 일 | 확인할 문서 |
| --- | --- |
| 현재 규칙과 구현을 확인 | 지금 규칙만 모은 표는 [기준 기획 0장](DungeonFtlDesign.md#0-지금-시연-규칙-한눈에-2026-12-02-정리)이다. [기준 기획](DungeonFtlDesign.md) 본문에서 두 구역의 사용자 결정과 구현 상태를 본다. [1구역 구현 요약](DungeonFtlImplementationDesign.md#0-현재-시연-규칙-요약-2026-11-26-11-30-점검)에는 11월 30일까지의 수치와 동작이 있다. |
| 현재 배치의 문제와 고치는 순서를 봄 | [12월 2일 균형 조정 뒤의 우선순위](DungeonFtlDecisionQualityDesign.md#16-다음에-적용할-순서와-채택-기준)에서 새 2구역 첫 배치, 어려움의 정예전, 돌아온 샘과 정비 선택을 본다. [앞선 전투와 원정 개선안](DungeonFtlCoreLoopTuningDesign.md#11-지금-바꿀-순서와-채택-조건)에는 저장·폭파 예고·원정 안내의 재현 조건이 있다. |
| 다음에 볼 장면을 고름 | [시연판 작업 순서](DungeonFtlRoadmapDesign.md#시연판-작업-순서)에서 첫 시작부터 정산까지 확인할 결정과 문제 재현 순서를 본다. |
| 이번 대조의 기획과 목업을 봄 | [지킬 선택과 고칠 신호](DungeonFtlDesignReview.md#2026-12-01-새-기능을-더하기-전에-지킬-선택과-고칠-신호) · [방어 명령과 정비 종이 목업](Mockups/DungeonFtlInterventionPaperMockup.md) |
| 2구역의 첫 비교를 준비 | [두 층의 첫 방어](DungeonFtlRoadmapDesign.md#2026-11-30-두-층의-첫-방어에서-확인할-순서)에서 방·부하 이월, 준비 배치, 첫 위협의 순서를 본다. |
| 후보가 왜 남거나 빠졌는지 확인 | [후보 최신 상태](DungeonFtlCandidateAudit.md#0-지금-상태-2026-11-30-정리)에서 사용자 결정과 비교 근거를 본다. |

게임 규칙의 기준은 `DungeonFtlDesign.md`다. 구현 요약은 현재 코드에 들어간 동작을, 시연 기록은 해당 시점의 실험과 결정 내용을 설명한다. 후보 문서의 종이 계산과 목업은 채택 전 비교 자료로 읽는다.

## 1. 기준과 지금 상태

| 문서 | 상태 | 내용 |
|---|---|---|
| [DungeonFtlDesign](DungeonFtlDesign.md) | 기준 | 게임 정체성, 런·지도, 방·자원, 부하, 적, 보상·메타, 전투. 최종 8구역 구조 |
| [DungeonFtlImplementationDesign](DungeonFtlImplementationDesign.md) | 구현 참조 | 0장에 11월 30일까지의 1구역 수치와 동작이 있다. 이후 절은 당시 구현 설계와 변경 이력이다. |
| [DungeonFtlDemoRunDesign](DungeonFtlDemoRunDesign.md) | 시연 기록 | 1구역 시연의 목표·범위와 날짜별 실험 및 결정. |
| [DungeonFtlRoadmapDesign](DungeonFtlRoadmapDesign.md) | 작업 순서 | 시연 점검, 2구역 첫 방어 비교, 3구역 검증과 최종 공성까지의 관계. |
| [DungeonFtlThreeEncounterDesign](DungeonFtlThreeEncounterDesign.md) | 반영 | 연속 침입 3판(손실 이월). 시연 런의 바탕 |
| [DungeonFtlPresentationDesign](DungeonFtlPresentationDesign.md) | 반영 | 연출·HUD·첫 판 안내. 알림 우선순위·심장 침투 초읽기·폭파 경고 반영 |
| [DungeonFtlGameComparison](DungeonFtlGameComparison.md) | 비교 근거 | 참고작에서 확인한 동작과 적용 조건. [12월 1일 비교](DungeonFtlGameComparison.md#2026-12-01-회복과-수리를-배치로-이어-가는-방법)는 정비 후 첫 배치와 회복·복귀의 이익과 부담을 다룬다. [11월 30일 비교](DungeonFtlGameComparison.md#2026-11-30-두-층에서-살린-것이-다음-방어까지-남는가)는 같은 판단을 두 층으로 이어 본다. |
| [DungeonFtlMetaProgressionDesign](DungeonFtlMetaProgressionDesign.md) | 반영 | 영구 강화. 부하 체력 +2×2·시작 금화 +10×3·가격 15/50/75 적용(첫 단계 15는 사용자 결정, 나머지는 제안 값), 그 밖의 후보는 미정 |
| [DungeonFtlTutorialDesign](DungeonFtlTutorialDesign.md) | 반영 | 별도 튜토리얼 전투. 단계별 여섯 조작·도적 2명·질 수 없음(2026-11-25 사용자 결정, 구현) |
| [DungeonFtlDesignReview](DungeonFtlDesignReview.md) | 점검 | 기획과 코드의 차이, 첫 도적전의 함정 기회와 실제 발동, 다음 정비에서 볼 것 |
| [DungeonFtlDecisionQualityDesign](DungeonFtlDecisionQualityDesign.md) | 후보 | 샘 복구와 두 무리 조정 이후, 첫 양층 배치와 어려움에서 바꿀 판단. 준비·정비 종이 화면과 비교할 입력 |
| [DungeonFtlCandidateAudit](DungeonFtlCandidateAudit.md) | 점검 | 11-27~11-30 후보의 비교 기준과 실험 기록. 시연 전투 후보 24개의 최종 결정은 남김 1 · 보류 16 · 뺌 7이다. 시뮬레이션 기준 함정 정책은 기다림이며 0절에 최신 상태가 있다. |
| [첫 방어에서 2구역까지의 선택 비교](DungeonFtlFirstTwoSectorsComparisonDesign.md) | 후보 | 첫 함정·금고 회수 뒤 달라진 구매, 2구역의 첫 충전과 수리 분담, 두 층 연결과 손실 이월 |

## 2. 시연 개선 후보 (지금 1구역 시연에 바로 닿는 것)

현재 규칙 설명과 개선 후보가 함께 있는 문서다. 적용된 범위는 각 문서의 날짜별 결정과 [후보 최신 상태](DungeonFtlCandidateAudit.md#0-지금-상태-2026-11-30-정리)에서 확인한다.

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

## 4. 정식판 시스템 검토

영입·유물·글 사건·원정은 시연에 적용된 부분이 있다. 각 문서에서 같은 시스템을 다음 구역으로 늘릴 때의 조건을 확인한다. 현재 시연 범위는 [구현 요약](DungeonFtlImplementationDesign.md#0-현재-시연-규칙-요약-2026-11-26-11-30-점검)에 있다.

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
| [SecondSectorPrototype](DungeonFtlSecondSectorPrototypeDesign.md) | 두 층의 첫 방어와 정비. [두 번째 방어](DungeonFtlSecondSectorPrototypeDesign.md#2026-11-30-두-번째-방어-전에-살-수-있는-수리가-달라질-때)에서 같은 손실로 어떤 수리를 할 수 있는지 비교한다. |
| [SectorSiege](DungeonFtlSectorSiegeDesign.md) | 층 추가와 공성 |
| [SectorProgression](DungeonFtlSectorProgressionDesign.md) | 8구역 경로와 전투 변주, 3구역 검증판 |
| [FloorHazards](DungeonFtlFloorHazardsDesign.md) | 두 층의 기본 배치를 확인한 뒤 침수·낙석·마력 약화·회전 통로·어둠을 비교한다. |
| [FinalCommander](DungeonFtlFinalCommanderDesign.md) | 최종 기사단장과 공성 증원 |
| [DungeonLayouts](DungeonFtlDungeonLayoutsDesign.md) | 시작 던전 형태 3개 |

## 6. 목업

| 파일 | 연결 문서 |
|---|---|
| [방어 명령과 정비 종이 목업](Mockups/DungeonFtlInterventionPaperMockup.md) | 1구역의 증원 클릭·배속 재개·마지막 30금화, 두 층의 시전 차단·대피 비교 |
| [DungeonFtlEliteHudMockup.html](Mockups/DungeonFtlEliteHudMockup.html) | Presentation. 정예전 알림·함정 문구(일부 반영) |
| [DungeonFtlDecisionLoop.html](Mockups/DungeonFtlDecisionLoop.html) | DecisionLoop |
| [DungeonFtlPriorityPrototype.html](Mockups/DungeonFtlPriorityPrototype.html) | PriorityPrototype |
