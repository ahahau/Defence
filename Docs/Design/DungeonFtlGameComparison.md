# 던전 FTL 시연 런: 비슷한 게임과 비교한 기록

2026-11-22~23 사용자 지시("비교하면서 시스템 계속 다듬고, 질문은 비슷한 게임과 비교해 정하기")로 만든 정리다. 결정·수치·시뮬레이션 결과의 자세한 기록은 [시연 런 기획](DungeonFtlDemoRunDesign.md)의 2026-11-22 이후 절에 있다.

## 방어 제한 시간과 마지막 적 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [Dome Keeper](https://rawfury.com/games/dome-keeper/) · [They Are Billions](https://www.numantiangames.com/TheyAreBillions/) · [Risk of Rain 2 개발 공지](https://store.steampowered.com/oldnews/?appgroupname=Risk+of+Rain+2&appids=632360&enddate=1609488000&feed=steam_community_announcements) — 다음 습격, 생존 완료, 시간에 따른 위협을 서로 다르게 다룬다. | 도적전·공병전의 120초를 100초와 종이 비교하고, 마지막 갱신에서 심장 피해·처치·시간 철수가 어느 순서인지 확인한다. 정예전은 마지막 적이 끝날 때까지 이어진다. [방어 제한 시간](DungeonFtlDefenseClockDesign.md) |

## 일시정지 중 명령과 재개 순서 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [Transistor](https://store.steampowered.com/app/237930/Transistor/) · [Frozen Synapse](https://store.steampowered.com/app/98200/Frozen_Synapse/) · [Desperados III](https://desperados3.thqnordic.com/) — 시간을 멈춰 세운 계획을 언제 어떤 순서로 실행하는지 다룬다. | 예약 함정은 재개 첫 갱신보다 먼저 판정하고, 마력 배정은 멈춘 동안 바로 적용한다. 같은 예고에서 함정의 전력을 유지·감소·차단할 때 결과가 바뀌는지 검증한다. [멈춤 명령과 함정 예약](DungeonFtlPausedCommandsDesign.md) |

## 부하 교대와 치유 샘으로의 후퇴 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [Aliens: Dark Descent](https://www.focus-entmt.com/en/news/focus-entertainment-and-tindalos-interactive-reveal-gripping-cinematic-trailer-for-new-squad-based-action-title-aliens-dark-descent) · [Tactical Breach Wizards](https://store.steampowered.com/app/1043810/Tactical_Breach_Wizards/) · [Wartales](https://store.steampowered.com/app/1527950/Wartales/) — 안전한 지름길, 명령 순서, 회복 준비가 다시 전투에 나갈 부하를 바꾼다. | 샘에 물러난 부하가 남긴 귀환 자리와 제삼자 교대를 대조한다. 30% 기준을 넘긴 직후와 최대 체력에서 복귀하는 시간, 같은 거리의 안전한 우회가 있어도 후퇴가 막히는 장면을 검증한다. [부하 교대와 후퇴](DungeonFtlRetreatAndReliefDesign.md) |

## 런 정산과 마지막 지출 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL_Faster_Than_Light/) · [Hades 개발 기록](https://www.supergiantgames.com/blog/hades-updates/) · [The Last Spell](https://store.steampowered.com/app/1105670/The_Last_Spell/) — 다음 도전의 해금, 성과 자원, 현재 전투의 준비가 서로 다른 결정을 만든다. | 같은 마지막 상인에서 심장 수리를 했을 때 금화 환산과 성과 점수가 달라지는지 본다. 정산 화면을 보기 전에 실행이 끝나도 미지급 결과를 찾아 지급할 수 있는지 확인한다. [정산과 마지막 지출](DungeonFtlMetaProgressionDesign.md#마지막-상인과-최종-정산의-관계-2026-11-24) |

## 침입 경로와 길목 방어 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL_Faster_Than_Light/) · [Bad North](https://www.badnorth.com/press-kit) · [Orcs Must Die! 개발사 자료](https://robotentertainment.zendesk.com/hc/en-us/articles/33700723234189-Do-Barricades-block-ALL-Enemies) — 시설 조작과 길목 배치가 적의 접근을 바꾼다. | 두 갈래 굴에서 문을 잠그는 시점과 서쪽 수비의 비용을 대조한다. 공병이 켜진 방을 고르는 조건과 현재 방에서 폭파할 수 있는 조건을 별도 입력으로 검증한다. [침입 경로](DungeonFtlIntruderRoutingDesign.md) |

## 자동 교전과 증원 명령 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [Bad North](https://www.badnorth.com/press-kit) · [FTL](https://store.steampowered.com/app/212680/FTL_Faster_Than_Light/) · [Gladiator Guild Manager 개발 공지](https://steamcommunity.com/app/1332470/allnews/) — 이동 명령과 병사의 표적 판단이 서로 다른 결과를 만든다. | 같은 방의 두 예고에서 가까운 시전자와 먼저 발동할 시전자의 차이를 확인한다. 복도에 선 시전자와 정원이 찬 목적지에서 명령이 언제 막히는지 따로 검증한다. [자동 교전과 증원](DungeonFtlEngagementDesign.md) |

## 피해 상성과 방어 배치 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL_Faster_Than_Light/) · [Fire Emblem Engage](https://www.nintendo.com/en-gb/Games/Nintendo-Switch-games/Fire-Emblem-Engage-2267157.html) · [Advance Wars](https://www.nintendo.com/en-gb/Games/Nintendo-Switch-games/Advance-Wars-1-2-Re-Boot-Camp-1987406.html) — 공격하는 상대, 반격을 끊는 조건, 길목의 배치가 다음 피해를 바꾼다. | 같은 피해 12 함정의 상성만 바꿔 보통·어려움의 처치 문턱을 확인한다. 예고 취소에 필요한 피해와 처치 피해를 따로 계산하고, 몸 상성이 바뀌어도 화염구 공격 상성이 유지되는 사례를 검증한다. [피해 상성](DungeonFtlDamageAffinityDesign.md) |

## 마력 재배분과 다음 전투의 배치 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL_Faster_Than_Light/) · [Cosmoteer](https://waltdestler.com/games/cosmoteer/) · [IXION](https://store.steampowered.com/app/1113120/IXION/) — 전력의 양, 재배분 시점, 시설에 공급되는 경로가 운용을 바꾼다. | 화염구 한 번을 문으로 끊을 때 샘을 끄는 안과 함정의 두 번째 칸을 빼는 안을 비교한다. 이전 시작 배정을 불러올 때는 용량 감소와 중앙 고장을 각각 시험한다. [마력 배치와 복원](DungeonFtlPowerAllocationDesign.md) |

## 전투 사이 정비와 원정 준비 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL_Faster_Than_Light/) · [The Last Spell](https://store.steampowered.com/app/1105670/The_Last_Spell/) · [Darkest Dungeon](https://store.steampowered.com/app/262060/Darkest_Dungeon/) — 전력과 시설 복구, 다음 전투에 나갈 부하를 준비하는 시점이 다르다. | 중앙을 고쳐 함정과 샘을 여는 경우와 파견할 부하를 치료하는 경우를 대조한다. 금화 89와 90을 기준으로 정비가 다음 상인의 60금화 용량을 닫는지 본다. [정비와 다음 구매](DungeonFtlRepairAndRecoveryDesign.md#정비-한-건이-다음-선택을-바꾸는-구간-2026-11-24) |

## 도적과 금고 방어 비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL_Faster_Than_Light/) · [Bad North](https://www.badnorth.com/press-kit) · [Invisible, Inc.](https://www.klei.com/games/invisible-inc) — 전투 중 배치, 진입·이탈, 다음 전투에 가져가는 자원이 중요하다. | 탈취량과 처치 수를 고정하고 도적을 쓰러뜨리는 방만 바꾼다. 승리 이자와 다음 상인의 구매 가능 여부까지 대조한다. [금고 방어](DungeonFtlVaultDefenseDesign.md) |
| [Cosmoteer](https://waltdestler.com/games/cosmoteer/) — 부품 피해와 담당 부하의 동선이 시설 사용을 바꾼다. | 살아 있는 문에 전력을 다시 넣는 경우와 파괴된 문이 복구되는 경우를 비교한다. 금고 잔고가 줄어 도적이 일찍 돌아설 때도 잠금이 제때 끝나는지 본다. [문이 벌어 주는 시간](DungeonFtlVaultDefenseDesign.md#문이-벌어-주는-시간) |

## 침입 편성과 무리 순서 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL__Faster_Than_Light/) · [Bad North](https://www.badnorth.com/press-kit) · [Monster Train 개발 공지](https://steamcommunity.com/games/1102190/announcements/detail/2845666883512849122) — 판마다 위협이 달라지고 무리·위협을 전장에서 읽는다. | 둘째 무리 안의 순서만 바꿔 입장과 방 도착이 어떻게 달라지는지 계산한다. 전투의 예정 입장과 현재 기술 예고를 구분한다. [등장 순서](DungeonFtlWaveSequencingDesign.md) |
| [Into the Breach](https://store.steampowered.com/app/590380/Into_The_Breach/) · [Against the Storm](https://eremitegames.com/recipes-cookbook-update/) — 적 역할·임무가 달라지고 위험 수준이 위협을 바꾼다. | 치유사 교체, 다섯 번째 전열 추가, 정예 변형을 따로 시험한다. 수배도로 편성이 바뀌는 경우는 지도 예고와 맞추고 처치 금화 변화까지 계산한다. [침입 파티](DungeonFtlIntruderPartiesDesign.md) |

## 경쟁 던전과 보물 목표 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://www.subsetgames.com/ftl.html) · [Cosmoteer 제작사 소개](https://waltdestler.com/games/cosmoteer/) · [Void War](https://tundra-interactive.itch.io/void-war) — 상대 시설을 공격해 전술을 바꾸고 부대를 직접 진입시킨다. | 상대도 마력·함정·샘·수리를 쓰게 하고, 문을 직접 부수는 경우와 제어실을 공격해 여러 시설을 끄는 경우를 같은 출발 상태로 비교한다. [경쟁 던전](DungeonFtlRivalDungeonDesign.md) |
| [Into the Breach](https://store.steampowered.com/app/590380/Into_The_Breach/) · [XCOM 2 공식 FAQ](https://support.2k.com/hc/en-us/articles/216650707-XCOM-2-FAQ) — 적 처치와 목표 달성, 철수의 가치가 달라진다. | 마을 보물 방의 점거가 방해받으면 쌓아 둔 시간을 멈춰 두는 경우와 처음부터 세는 경우를 대조한다. 목표 달성과 보상을 가지고 돌아오는 시점도 따로 비교한다. [마을 원정과 보물](DungeonFtlTreasureRaidDesign.md) |

## 방 레벨과 휴식·수리 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL__Faster_Than_Light/) · [Cosmoteer 제작사 소개](https://waltdestler.com/games/cosmoteer/) · [Against the Storm 광산 개편](https://eremitegames.com/mines-update/) — 전력 배정과 시설 투자로 전투 준비나 운영이 바뀐다. | 동일한 명목 마력에서 함정의 입력 상한, 던전 전체 용량, 기존 피해 강화를 대조한다. 명목 5에서 슬롯이 늘면서 빠른 함정이 사라지는 경우를 계산한다. [방 레벨](DungeonFtlRoomLevelsDesign.md) |
| [The Last Spell](https://store.steampowered.com/app/1105670/The_Last_Spell/) · [Slay the Spire 보드게임 공식 규칙서](https://cdn.svc.asmodee.net/production-asmodeeca/uploads/2025/12/Slay_the_Spire_-_Rulebook_v2.30_Reprint_Web.pdf) — 전투 사이 복구 또는 성장을 고른다. | 살아 있는 부하 전원 회복과 심장 10·시설 한 곳 수리 후보를 비교한다. 원정 전과 원정 승리 후에 회복할 대상이 어떻게 달라지는지 본다. [휴식·수리 칸](DungeonFtlRestNodeDesign.md) |

## 부하 성장과 개인 장비 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [Battle Brothers 개발 일지](https://battlebrothersgame.com/dev-blog-16-progress-update-game-trailer/) · [Into the Breach 업데이트](https://store.steampowered.com/app/590380/Into_The_Breach/) — 승급에서 새 특성을 얻고 역할을 나눈다. | 평타 강화와 자동 스킬 변경이 같은 방어에 어떤 차이를 만드는지 확인한다. 시연의 네 부하를 기준으로 새 레벨업과 방 숙련을 대조한다. [부하 성장](DungeonFtlMinionProgressionDesign.md) |
| [Trigon](https://store.steampowered.com/app/1226510/Trigon_Space_Story/) · [Darkest Dungeon](https://www.darkestdungeon.com/darkest-dungeon/about/) — 각기 다른 역할의 부하를 목적에 맞게 배치한다. | 같은 이동 장비가 공병 차단과 심장 방어 중 무엇을 가능하게 하는지, 보호 장비와 방패병을 겹쳐 배치했을 때 어떤 부하가 살아남는지 비교한다. [개인 장비](DungeonFtlMinionEquipmentDesign.md) |

## 유물의 조합과 구입 시점 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL__Faster_Than_Light/) · [Cobalt Core](https://braceyourselfgames.com/press/cobalt-core/) — 전력·선원 조합이 대응 방식을 바꾼다. | 현재 부하의 선호 방을 기준으로 태엽·당번표의 충전 단계와 문·금고 효과를 계산한다. 선호 부하를 옮긴 비용까지 전투에서 검증한다. [유물과 배치](DungeonFtlRelicBuildsDesign.md) |
| [Slay the Spire](https://store.steampowered.com/app/646570/Slay_the_Spire/) · [Monster Train](https://www.themonstertrain.com/) — 기존 구성과 유물의 상호작용, 획득 경로에서 대가가 달라진다. | 가격으로 살 수 있는 조합과 그 상품이 다음 전투에서 실제 효과가 있는 조합을 나눈다. 동일한 유물을 상인과 글 사건에서 얻을 때의 지출을 비교한다. [유물 제안과 구입 시점](DungeonFtlRelicOffersDesign.md) |

## 글 사건 선택과 배치 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL__Faster_Than_Light/) · [Roadwarden](https://moralanxietystudio.com/presskit/roadwarden) · [Against the Storm](https://eremitegames.com/explorers-choice-update/) — 장비·역할·자원에 따라 할 수 있는 행동이 달라진다. | 기본 교환 30개 조합에서 실제 선택이 없는 경우를 확인했다. 이유를 보여 주는 안과 실행 가능한 제안으로 빈 자리를 채우는 안을 따로 검증한다. [글 사건 선택](DungeonFtlStoryEventsDesign.md) |
| [Sunless Sea](https://www.failbettergames.com/news/sapphire-is-here) · [80 Days](https://www.inklestudios.com/80days/) — 선택 뒤의 결과를 보존하고 걸어온 경로에 따라 이후 사건이 달라진다. | 첫 거래의 기록을 원정 뒤 조건부 거래로 이어 보고, 유물 알림 전에 선택을 저장하는 안을 비교한다. 구역별로 실제 나올 수 있는 사건 수와 같은 선택의 반복도 확인한다. [후속 결과](DungeonFtlStoryEventsDesign.md#첫-후속-사건-후보--보급-기록을-남길지-판다) · [사건 배치](DungeonFtlEventCatalogDesign.md) |

## 최종 기사단장·8구역 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL 개발진 GDC 발표](https://www.gdcvault.com/play/1018034/Designing-Without-a-Pitch-FTL) · [Phantom Brigade](https://braceyourselfgames.com/phantom-brigade/) — 선원과 시설을 동시에 운영하거나 실행될 적 행동을 보고 필요한 명령을 고른다. | 원정 대장의 돌진과 본진 증원 예고를 각각 표시한다. 고정 시각과 대장 체력 절반에서 증원이 생기는 경우를 같은 편성으로 확인한다. [최종 기사단장](DungeonFtlFinalCommanderDesign.md) |
| [Monster Train 개발 공지](https://steamcommunity.com/games/1102190/announcements/detail/2845666883512849122) · [Across the Obelisk 지역 소개](https://www.paradoxinteractive.com/media/press-releases/paradox-interactive/across-the-obelisk-ascends-to-paradox-interactive-portfolio) — 일부 후반 상대를 미리 알려 주고, 지역에 따라 주된 위협이나 영입이 바뀐다. | 구역의 길과 전투 내용을 구분하고, 같은 적을 다른 위치나 시각에 쓰면 다음 준비가 달라지는지 본다. 7칸 지도에서 5칸을 방문하는 예로 8구역의 시간 예산을 비교한다. [구역 전개](DungeonFtlSectorProgressionDesign.md) |

## 전송 방·공성·굴 감옥 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL__Faster_Than_Light/) · [Void War](https://tundra-interactive.itch.io/void-war) · [XCOM 2 공식 FAQ](https://support.2k.com/hc/en-us/articles/216650707-XCOM-2-FAQ) — 파견 인원, 전력, 철수에 값을 둔다. | 전송 방 고장 중에도 부하를 귀환 지점으로 뺄 수 있게 하고, 실제 전송은 수리까지 기다리는 안을 비교한다. [전송 방](DungeonFtlTeleporterDesign.md) |
| [Heat Signature](https://store.steampowered.com/app/268130/Heat_Signature/) · [IXION](https://store.steampowered.com/app/1113120/IXION/) — 멈춰 계획하거나 여러 구역을 한 운용 문제로 살핀다. | 전장을 바꾸기 전후의 함정 예약과 예고 시각, 실제 수리·귀환 결과가 유지되는지 확인한다. [공성 시간과 전장 전환](DungeonFtlSectorSiegeDesign.md#보던-전장을-바꿔도-시간이-같은지-검증한다) |
| [Dungeons 4 공식 패치](https://www.kalypsomedia.com/post/dungeons-4-update-1-3-1) · [Bannerlord 개발 일지](https://www.taleworlds.com/en/games/bannerlord/blog/67) — 포획 편의와 포로가 주는 경제 보상에 영향을 준다. | 감옥 안 포획으로 즉시 처치 보상을 미루는 비용을 계산한다. 도난 금화는 몸값에 섞지 않고, 구역 전환에서 금화 또는 다음 방어의 마력을 한 번 지급한다. [굴 감옥](DungeonFtlPrisonDesign.md) |

## 마법 방벽과 어려움 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [FTL](https://store.steampowered.com/app/212680/FTL__Faster_Than_Light/) · [Void War](https://tundra-interactive.itch.io/void-war) — 현재 전투에 맞춰 선원과 장비를 운용한다. | 폭약을 끊어 시설을 지키거나, 부하를 빼거나, 방벽으로 자리를 지키는 세 대응을 비교한다. 새 방벽 칸이 마력 초과의 빠른 함정 효과를 바꾸는 경우도 본다. [마법 방벽](DungeonFtlMagicBarrierDesign.md) |
| [Hades](https://www.supergiantgames.com/blog/hades-updates/) · [Into the Breach](https://store.steampowered.com/oldnews/?appgroupname=Into+the+Breach&appids=590380&feed=steam_community_announcements&l=koreana) — 전투 변화와 여러 손실 사이의 선택을 난이도에 쓴다. | 현재 체력 증가와 정예전 두 번째 무리만 3.75초 일찍 오는 경우를 따로 본다. 방·부하·금화 중 무엇을 우선하는지가 달라지는지 확인한다. [난이도 비교](DungeonFtlDifficultyDesign.md) |
| [Duskers 공식 매뉴얼](https://shared.fastly.steamstatic.com/store_item_assets/steam/apps/254320/manuals/DuskersManual.pdf?t=1760114074) · [Invisible, Inc.](https://www.klei.com/games/invisible-inc) — 감지 결과와 배치 변화가 침입 계획에 영향을 준다. | 경비실 또는 보급실에 궁수 한 명을 배치한다. 준비에서 이 정보를 봤을 때 부상자 파견과 정면·우회 경로 선택이 달라지는지 확인한다. [감시실 비교](DungeonFtlWatchRoomDesign.md) |

## 수리·함정·적 편성 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL에서 먼저 비교할 것 |
|---|---|
| [Space Crew 개발 공지](https://store.steampowered.com/news/posts/?enddate=1608143221&feed=steam_community_announcements) · [Lobotomy Corporation](https://store.steampowered.com/app/568220/Lobotomy_Corporation_Monster_Management_Simulation/) — 시설 위기와 그 뒤에 이어지는 피해에 대응한다. | 중앙 고장으로 함정·샘까지 꺼지는 결과와, 어느 부하를 보내면 언제 복구되는지 읽게 한다. 수리 기준 변경은 별도로 비교한다. [수리·정비](DungeonFtlRepairAndRecoveryDesign.md) |
| [Cosmoteer 개발 기록](https://blog.cosmoteer.net/2019/08/) · [IXION](https://store.steampowered.com/app/1113120/IXION/) — 작업 우선순위와 예비 전력에 관여한다. | 전투가 수리보다 먼저인 현재 동작과 전력 우회가 있는 던전을 비교한다. 수리 역할 메뉴와 발전기 장치를 동시에 추가하지 않는다. |
| [Darkest Dungeon](https://store.steampowered.com/app/262060/Darkest_Dungeon/) — 원정 중 회복과 마을 정비에 역할 차이가 있다. | 전투 중 샘, 원정 승리 회복, 유료 치료와 수리의 목적을 구분한다. 배치 정원과 샘에 잠시 치료하러 오는 인원을 각각 보여 주는 안을 검토한다. |
| [Kingdom Rush Frontiers](https://play.kingdomrush.com/kingdom-rush-frontiers) · [Orcs Must Die! Deathtrap 개발 공지](https://store.steampowered.com/news/app/1522820/view/4590944278932571724) — 방어 장치의 역할과 조합이 달라진다. | 피해 +2가 적에 따라 필요한 충전 단계를 바꾼다. 이동 지연 후보는 부하를 보내는 새 판단을 만들 때 채택한다. [함정 교체](DungeonFtlTrapModulesDesign.md) |
| [Into the Breach Advanced Edition](https://subsetgames.com/itb_ae.html) — 적과 임무 목표를 늘려 런의 변화를 만든다. | 치유사 한 명을 한 무리에 교체하는 비교부터 한다. 체력만 늘어나는 것과 부하 배치·추격을 바꾸는 것을 구분한다. [전투 편성](DungeonFtlCombatDecisionsDesign.md#적-지원-역할-한-종류를-추가할-때) |

## 원정·지형·위기 표시 재비교 (2026-11-24)

| 참고작의 설계 | 던전 FTL 검토 결과 |
|---|---|
| [Duskers](https://store.steampowered.com/app/254320/Duskers/) · [Heat Signature](https://store.steampowered.com/app/268130/Heat_Signature/) — 감지 정보와 경비·임무 조건이 진입 판단에 영향을 준다. | 감시실은 알고 있는 적 위치를 보여 주고, 기본 화면은 목표와 귀환점을 항상 표시한다. 정면·우회의 시간 차이와 남는 인원은 따로 비교한다. [원정·귀환](DungeonFtlRaidAndReturnDesign.md) |
| [Bad North](https://www.nintendo.com/en-gb/News/2018/April/Interview-Taking-on-hordes-of-invading-Vikings-in-Bad-North-1368315.html) · [Abandon Ship](https://store.steampowered.com/app/551860/Abandon_Ship/) — 핵심 인원이 살아남았는지가 다음 진행을 바꾼다. | 후퇴는 보상을 얻는 경로보다 다음 방어에 부하를 살려 보내는 선택으로 읽게 한다. 대장 처치 즉시 승리와 실제 탈출이 필요한 후퇴는 각각 표시한다. |
| [Cobalt Core](https://store.steampowered.com/app/2179850/Cobalt_Core/) — 시작 함선·승무원 조합이 다르고, 위협을 무력화하거나 피하거나 버티는 선택이 있다. | 기존 북굴을 기준으로 첫 방을 바꾸는 샘굴과 심장 우회로가 있는 두 갈래 굴을 비교한다. 정예전에서는 차단과 대피가 각각 시설과 부하를 지킨다는 최신 측정에 맞춘다. [던전 형태](DungeonFtlDungeonLayoutsDesign.md) · [전투 판단](DungeonFtlCombatDecisionsDesign.md) |
| [Badlands Crew](https://store.steampowered.com/app/2078230/Badlands_Crew/) — 수리·치료·방어 사이에서 인원을 재배치한다. | 위기 UI는 새 지시를 늘리기 전에 대피할 부하와 보호할 시설을 구분한다. 기존 함정 예약과 공격 예고 표시는 재사용한다. [표시 검토안](DungeonFtlPresentationDesign.md#비교안-정예전에서-판단에-필요한-글만-보이기-2026-11-24) |

## 공식 자료로 다시 비교한 결과 (2026-11-23)

아래 참고작 설명은 개발사 소개와 공식 안내를 기준으로 했다. 던전 FTL에 적용하는 방안은 비교에서 도출한 제안이다. 이전 표에는 당시 비교와 실험 기록을 보존한다.

FTL 개발자 회고는 함장으로서 판단하는 경험을 중심에 두고 구조를 바꿨다는 점을 설명한다. 이번 비교도 어느 게임에 비슷한 기능이 있는지보다, 던전에서 **무엇을 지키려고 어떤 명령을 내리는지**를 먼저 확인한다. [Subset Games 개발자 회고](https://gdcvault.com/play/1019036/Designing-Without-a-Pitch-FTL)

| 참고작에서 확인한 설계 | 던전 FTL에서 비교할 문제 | 먼저 검토할 안 |
|---|---|---|
| [FTL · Subset Games](https://store.steampowered.com/app/212680/FTL__Faster_Than_Light/) — 실시간 중 멈춰 승무원과 전력을 지휘하며, 같은 위기에서 도주·화력·승선 등 다른 대응을 고른다. | 공병의 폭파를 읽어도 부하가 시간 내 닿지 않거나 다른 곳을 비우는 대가가 보이지 않으면 명령이 정해진다. | 공병전에서 `차단 / 대피 / 다른 방 유지`의 결과를 같은 전투 상태에서 비교한다. [전투 판단 설계](DungeonFtlCombatDecisionsDesign.md) |
| [Into the Breach · Subset Games](https://subsetgames.com/itb.html) — 예고된 공격을 보고 대응하며, 도시 건물이 전력에 연결된다. | 정예 궁수 예고를 읽는 정책과 기본 자동 정책의 승률 차이가 난다. 사람에게도 같은 정보가 제때 읽히는지 확인할 필요가 있다. | 대상·남은 시간·예상 피해를 한 곳에 묶고, 명령 결과가 예고에 어떻게 반영됐는지 확인한다. |
| [Dungeon of the Endless · 공식 매뉴얼](https://dlassets-ssl.xboxlive.com/public/content/6c79f08f-0bf5-4193-83bd-6ecb0803d2df/GameManual/8713c23a-35fe-4354-ae1f-d990c00cb4aa/en-US/index.html) — 수정에 연결된 방에 전력을 공급한다. [Amplitude 설계 기록](https://community.amplitude-studios.com/amplitude-studios/dungeon-of-the-endless/forums/48-archives/threads/17853-dote-gdd-2-overview)에서도 방 탐색과 전력 운영이 맞물린다. | 현재 십자에서는 중앙이 고장 나면 작동할 수 있는 방이 함께 줄어든다. | 통로 하나를 보태는 가설과 중앙 방에 덜 의존하는 방 배치를 구분해 비교한다. |
| [Slay the Spire · Mega Crit](https://store.steampowered.com/app/646570/Slay_the_Spire/) — 경로마다 위험과 보상이 다르고 유물의 가치가 현재 구성과 맞물린다. | 두 지도 분기 모두 상인과 사건이 같은 다음 전투로 합쳐진다. 갈림길의 가치가 현재 손실을 어떤 자원으로 메우는지에 집중된다. | 지도에 현재 필요한 것, 분기별로 바뀌는 것, 다음 전투가 요구하는 것을 함께 보여 준다. [지도·수배도 설계](DungeonFtlRoutePressureDesign.md) |
| [Convoy · Convoy Games](https://store.steampowered.com/app/318230/Convoy/) — 실시간 배치와 능력 사용, 신호에 대응하며 대화·전투로 갈리는 사건을 결합한다. | 글 사건 선택이 가격표 비교에 그치면 던전과 부하의 개성이 드러나기 어렵다. | 부하·방 상태가 여는 선택을 먼저 한 건으로 검토한다. 대가·효과는 선택 전에 비교 가능하게 둔다. |
| [Legend of Keepers · Goblinz Studio](https://store.steampowered.com/app/978520/Legend_of_Keepers/) — 준비 단계에서 함정과 괴물을 배치하고 침입 대응으로 넘어가는 던전 방어 로그라이트다. | 함정 방에 힘을 모으는 배치는 준비 단계에선 이해하기 쉽다. 전투 중에는 그 배치를 풀어야 할 이유가 있어야 한다. | 적이 경로를 건너뛰는 위기와 자리를 비우면 놓치는 이득을 함께 둔다. |
| [Battlestar Galactica: Scattered Hopes · Alt Shift](https://store.steampowered.com/app/2535950/Battlestar_Galactica_Scattered_Hopes/) — 제한된 준비 차례를 쓰고, 압도적인 적을 상대로 탈출할 때까지 생존하는 전투를 둔다. | 던전의 시간 제한 방어와 원정 후퇴는 둘 다 결과를 감수하고 살아남는 선택이 될 수 있다. | 시간 종료 때 전투 목표와 누적 손실을 따로 보여 주고, 원정 후퇴에서도 살아 돌아온 부하의 가치를 읽게 한다. |
| [Hades · Supergiant Games](https://store.steampowered.com/app/1145360/Hades/) — 런 사이의 영구 강화를 지원한다. [The Last Spell · Ishtar Games 개발 기록](https://store.steampowered.com/news/posts/?appids=1105670&enddate=1666188481&feed=steam_community_announcements)에서는 동시에 적용되는 강화가 많아지는 문제를 선택 한도로 다뤘다. | 남은 금화를 영구 점수로 쓰면 상점 소비가 이중 손해가 되고, 여러 영구 효과를 겹치면 배치 실험 결과가 흐려질 수 있다. | 진행과 성과를 점수로 삼는 계산을 우선 검토한다. 영구 보너스가 늘어날 때는 적용 한도를 비교한다. [영구 강화 설계](DungeonFtlMetaProgressionDesign.md) |
| [Monster Train · Shiny Shoe](https://store.steampowered.com/app/1102190/Monster_Train/) — 핵심 목표물을 세 층에서 방어하고 경로를 통해 모집·강화한다. | 층 추가가 같은 함정과 반응을 층마다 반복하게 할 수 있다. | 1층은 입구·금고, 2층은 심장·연결 역할로 먼저 나눠 본다. [다층·공성 설계](DungeonFtlSectorSiegeDesign.md) |
| [Trigon: Space Story · Sernur.tech](https://store.steampowered.com/app/1226510/Trigon_Space_Story/) — 승무원 능력과 배치가 전술에 관여한다. [Kingdom Rush 6 · Ironhide 개발 기록](https://www.ironhidegames.com/News/Details/487)은 성장 과정에서 고르는 능력을 강조한다. | 중앙에 강한 부하를 더하는 성장만 생기면 배치 선택이 줄 수 있다. | 도끼병이 늦은 지원을 맡는 후보부터 기존 4인 구성의 한 자리를 바꿔 비교한다. [부하·성장 설계](DungeonFtlRosterAndGrowthDesign.md) |

## 시스템별 비교

| 우리 시스템 | 비교한 게임과 그 방식 | 가져온 것 / 결정 |
|---|---|---|
| 공병(켜진 방 폭파) | FTL: 침입자가 사람 없는 시스템 방을 친다. 승무원을 어디 두는지가 곧 판단이다 | 공병 체력 12. "켠 방이 공병 목표 → 켠 방을 지켜라"를 의도한 판단으로 유지(문 제어실을 켜면 가운데 폭파 위기가 생김) |
| 치유 샘 강화 | FTL: 의무실이 멀쩡해야 회복한다 / Legend of Keepers: 전투 사이 회복이 런을 좌우한다 | 처음엔 "샘이 멀쩡할 때만 20%"(FTL 의무실처럼 지키면 회복). 공병이 샘을 자주 부숴 거의 터지지 않아, "이길 때마다 15%, 금화 60"으로 바꿈(강한 효과엔 큰 대가) |
| 글 사건 교환 대가 | Slay the Spire: 체력 → 유물 사건은 대가가 작고(최대 체력의 일부), 대가가 클수록 보상이 크다 | 심장 10 → 5, 부하 체력 50% → 25%, 방 고장 → 내구 4 |
| 잃은 부하 되찾기 | FTL: 승무원은 상점에서도 사건에서도 들어온다 | 글 사건 "심장 → 부하 복귀"(체력 50%). 처음엔 무작위 제안이라 정원·섞기 뒤 글 사건으로 시작하면 공병전을 부하 하나 모자란 채 치렀다(48판 28 대 상인 41). 잃은 부하가 있으면 늘 제안하고 심장 값 8 → 5로(38) |
| 약한 유물 손보기 | FTL: 예열기(무기가 충전된 채 시작), 수리 팔(돈 대신 고침) | 경보 종 → 예열 부싯돌 → 넓은 덫(함정이 이어진 복도까지, 단계 쌓기는 자동 정책으로 값이 안 잡혀 바꿈), 수리 속도 2배 → 이긴 뒤 시스템 방 수리 |
| 유물 값 | Slay the Spire: 상점 유물 값이 희귀도마다 다르다(보통 약 150, 드묾 약 300) | 보통에서는 유물 하나면 천장(44~47)이라 어려움에서 다시 쟀다. 60 = 당번표·마력 결정·넓은 덫·두꺼운 뼈, 40 = 수리 망치·빠른 태엽(3.5초). 빠른 태엽은 3초일 때 유물 하나가 판을 정해 줄였다 |
| 무거운 자물쇠 → 당번표 | FTL: 승무원이 시스템을 맡으면 회피·충전·수리 보너스를 받는다 | 도적 운반 절반은 금고 밖 금화 잃음 뒤로 승리를 바꾸지 못하고 금화 약 19만 지켜 값을 못 했다. 꺼 두었던 방 담당 보너스를 켜는 유물로 바꿈(어려움 기본 16 → 39) |
| 도적과 금고 | Kingdom: 탐욕은 쓰러지면 든 동전을 모두 떨어뜨리고, 왕관 도둑은 빨라서 달아나기 전에 잡아야 한다 / Cursed Treasure: 보석을 든 적이 입구까지 달아나야 잃는다 | 장르의 긴장은 "달아나느냐". 처음엔 되찾는 비율 깎기를 세금이라 버렸지만, 정답 배치 문제로 "금고 밖에서 쓰러진 도적의 금화는 잃음"을 적용(사용자 결정). 금고 지키기가 실제 손익이 됨 |
| 금고 담당 안내 | Into the Breach: 적 행동과 결과를 미리 보여 준다 / Slay the Spire: 적 의도 아이콘 / FTL: 알려 주지 않음 | 목업 세 안(이름판·준비 정보 칸·부하 카드), 사용자 보류 |
| 입문 전투 손실 | FTL 1구역·Slay the Spire 첫 싸움은 잃는 것이 드물다 | 기본 배치로 도적전 48판 중 42판에서 부하를 잃어 첫 상인 복귀가 필수였다. 첫 판 보호(쓰러진 부하 체력 1로)를 넣어 난이도는 그대로(42 / 13), 네 갈래가 41~46으로 모임(사용자 결정) |
| 기본 배치 | Into the Breach: 처음 놓인 자리가 곧 가르침이다 | 체력 16 지원 부하(주술사)가 입구 첫 방을 혼자 막아 전투마다 세 판에 한 번 5~10초 안에 쓰러졌다. 방패병을 함께 두게 바꿈(보통 45, 어려움 25, 사용자 결정). 정예전에 남은 손실은 4초 예고 사격이라 피할 수 있어 둠 |
| 상인 고를 거리 | FTL: 승무원을 잃으면 상점에서 채우는 것이 첫째, 다 있을 때 무기·시스템을 고른다 | 잃은 부하 되찾기가 승패를 정하고 다른 물건은 +4 안팎. FTL과 같은 우선순위로 보고 그대로 둠(사용자 결정) |
| 런 끝 금화 | Slay the Spire 점수: 오른 층·처치·모은 금화를 함께 센다 | 정산 "강화 포인트 · N (남은 금화)". 구역·성과 몫은 영구 강화를 만들 때 더함 |
| 원정 보상 | Slay the Spire: 정예를 이기면 유물, 큰 싸움 전 휴식 / FTL: 적 배를 이기면 고철로 고친다 | 유물 보상은 효과가 작아 넣지 않음. "정예전 마력 +1"은 넣을 곳이 문뿐이라 하나를 더함. 함정 피해 +2(8/30 → 23/35)는 방패병을 함정 방에 두고 명령 없이 이기는 배치를 19 → 46/48로 만들어 뺐고, **살아 있는 부하 모두 회복**(기본 15/40, 그 배치 25/43)으로 바꿈 |
| 마력과 방 최대 마력 | FTL: 원자로 출력은 시스템 단계를 올려야 쓸 수 있다 | 우리 방 최대 마력 합이 4라 넷째 마력은 문에만 들어간다. 다섯째부터는 그 침입의 함정 충전 3.5초로 바뀐다(2026-11-23 사용자 결정 "D 적용", 그 전에는 쓸 곳이 없었다). 마력 결정은 "용량 +1 · 함정 피해 +2"로 바꿈(방 판 마력 칸이 2개라 함정 3마력 대신). 방 단계는 화면 작업과 함께 후속 |
| 배치 | Into the Breach: 배치가 곧 판단이다 / Kingdom Rush: 막는 병사를 탑 사거리에 세우는 것이 기본 정답이고, 막기를 무시하는 적(나는 적·땅 파는 적)으로 흔든다 / FTL: 방마다 칸 수가 정해져 있고 침입자가 아무 방에나 들어온다 / Legend of Keepers: 방마다 괴물 수가 정해져 있다 | 625가지 배치 중 이긴 것은 모두 검사·저격수가 가운데 길목에 있다. 그 안에서 방패병 자리(가운데·함정 방)가 정답이 된다. 화염구·곁방 공병은 정답을 흔들지 못했다. 셋째 무리 정예 방패병이 심장 방에 파고 들면(FTL 침입자처럼 길목을 건너뛰고, Into the Breach처럼 5초 전 예고) 명령 없는 승리가 0이 되고, 명령을 내리는 플레이의 배치 판도(625가지)는 그대로다. 사용자 결정으로 적용. 그 뒤 어려움 손잡이 여섯이 모두 강한 배치 셋(방패병 가운데·샘, 주술사 가운데)에 듣지 않아, **방 정원 둘**(FTL·Legend of Keepers)과 **런마다 궁수 목표 섞기**(Slay the Spire 정예 풀, FTL 구역마다 다른 적)를 함께 적용(사용자 결정). 비교에서 보통 네 배치 41~45, 어려움 최고 38 |
| 정비 치료 값 | FTL: 선체 수리는 깎인 양 1점당 값을 받는다 | 체력 비례 치료는 함정만 플레이를 21 → 46/48로 만들어 버림. 치료 값이 명령을 적게 내는 플레이의 난이도 손잡이임을 확인 |
| 난이도 | Slay the Spire 승천: 회복 줄이기·정예 강화·시작 금화 줄이기를 쌓음 / FTL: 쉬움에서 고철을 더 줌 | 안: 쉬움 = 치료 체력 비례, 보통 = 지금, 어려움 = 적 체력 +10%. 이날 바꾼 것을 모두 넣은 새 기본 배치 48판(지키기): 쉬움 거의 48, 보통 45, 어려움 25. 예고를 피하는 정책이면 보통 47, 어려움 34. 금화를 아끼고 넷째 마력을 쓰는 정책은 보통 48, 어려움 46(2026-11-25). 난이도 화면은 새 런 팝업으로 정함. 어려움에 함정 충전 5초를 더하는 안(FTL식 자원 압박)은 사건 갈래를 무너뜨려 되돌림. 목표 승률은 미정 |

## 비교에서 얻은 원칙

1. **긴장은 "잃을 수 있느냐"에서 나온다.** 도적이 달아날 수 없으면 금화 손실 규칙은 판단이 되지 않는다(Kingdom·Cursed Treasure).
2. **한 가지를 되찾는 길이 하나뿐이면 그 길이 늘 정답이 된다.** 잃은 부하를 상인만 되살리자 첫 갈래가 늘 상인이었다(FTL은 여러 길).
3. **대가는 작고 보상은 분명해야 사건을 고른다**(Slay the Spire).
4. **강한 것은 비싸게, 약한 것은 다른 일을 하게.** 강한 유물은 값 단계로, 약한 유물은 효과를 바꿔 손봤다(Slay the Spire 희귀도, FTL 증강).
5. **조건이 붙은 보상이 "지켜라"를 가르친다.** 샘이 멀쩡할 때만 회복하면 샘을 지킨 플레이에만 이득이 간다(FTL 의무실).
6. **보상은 정답 배치를 키우지 않는 쪽으로.** 함정 피해 보상은 함정 방에 적을 붙잡는 배치만 크게 키웠다. 회복처럼 모든 플레이에 고르게 듣는 보상이 명령을 내리는 플레이를 더 올렸다.
7. **길목 하나가 모든 것을 정하면 위협이 길목을 건너뛰어야 한다**(FTL 침입자, Kingdom Rush 땅 파는 적). 길목 안에서 쓰는 화염구는 오히려 약한 배치를 더 벌했다.
8. **난이도가 배치를 아느냐에 달리면, 한 배치가 늘 통하지 않게 런마다 위협을 바꾼다**(Slay the Spire 정예 풀, FTL 구역). 적 능력치를 올리는 손잡이는 강한 배치를 꺾지 못하고 약한 배치만 벌했다.
9. **모으기를 막는 것은 자리 수다**(FTL 방 칸, Legend of Keepers 방마다 괴물 수). 모인 부하를 벌하는 범위 공격은 약한 배치를 더 많이 깎았다.

## 측정에서 배운 것

- 16판은 흔들림이 크다. 48판에서 1표준편차가 약 ±3.3판이라 7판 넘게 차이 나야 뜻이 있다.
- 비교 기준은 마력 2·1·0(함정 2·샘 1)이다. 정예전 넷째 마력을 문에 넣던 예전 기준은 지키기를 31/48로 낮게 보였다.
- 자동 정책은 사람과 다르다. 특히 곁방 지원 명령은 켜진 가운데 방을 비우는 실수를 한다. 사람 플레이 기록으로 다시 봐야 한다.
- 수치를 하나 바꾸면 기본 배치만이 아니라 강한 배치 몇 개를 함께 다시 잰다. 원정 보상은 기본 배치로만 재서 명령 없이 이기는 배치를 놓쳤다.
- 비교 스크립트에서 후보 이름 조건을 "지금이 아니면"으로 쓰면 새 후보에 다른 후보가 섞인다. 후보마다 이름을 정확히 맞춘다.

## 가장 큰 열린 문제였던 것 (2026-11-23)

(적용으로 일부 풀림: 궁수가 전투마다 다른 방을 노리고 금고 밖 도적 금화를 잃게 해, 샘 방패병 배치는 무너졌다. 같은 날 원정 보상 함정 피해 +2가 "방패병·주술사 함정 방 + 명령 없음" 46/48을 만들어 보상을 부하 회복으로 바꿨다(25/43). 방패병 가운데 + 명령은 여전히 48/48이고 어려움(적 체력 +10%)으로도 막히지 않는다. 가운데 방은 십자 던전의 길목이라 검사·저격수가 거기 없는 배치는 625가지 중 하나도 이기지 못한다.) 처음 발견: 해골 방패병을 치유 샘에 두는 배치 하나로 세 방어를 모두 이긴다(48판 함정만·지키기 모두 48/48, 어려움 손잡이도 듣지 않음). FTL은 판마다 적 배·침입자·화재가 달라, Into the Breach는 적 수·방향을 섞어 한 배치가 늘 통하지 않게 한다. 우리 시연은 편성·순서가 고정이라 정답 배치가 생긴다. 방향은 사용자 결정이다([시연 런 기획](DungeonFtlDemoRunDesign.md) "지배 배치 발견").
