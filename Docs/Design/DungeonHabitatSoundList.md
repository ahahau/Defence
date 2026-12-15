# 채집 던전 소리 · 음악 목록 (2026-12-15)

사용자 "소리,음악 어떤거 필요한지 리스트업해줘"(2026-12-15)로 만든 목록이다. 같은 날 사용자가 Cyberleaf 두 팩(`Assets/06.Sounds`)을 넣고 "에셋 적용해줘" → **우선 1** · "던전 묶음" · 출처 "설정 창에 한 줄"로 적용했다(아래 7장). 우선 2 · 3은 아직이다.

## 0. 지금 상태

- 프로젝트에 쓸 수 있는 소리 파일이 없다. 효과음 카탈로그(`Assets/07.SO/Audio/GameSfxCatalog.asset`)와 음악 카탈로그(`GameMusicCatalog.asset`)는 지워진 파일을 가리킨다(음악 5곡 모두 파일 없음). 남은 소리 파일은 외부 에셋 Feel · FunkyCode의 데모용뿐이다.
- 소리를 내는 틀은 남아 있다. 효과음은 `GameSfxCue`(UiClick · UiConfirm · UiOpen · UiClose · UiFail · UiReward · BuildInstall · UnitPlace · Hit · AttackBow · Heal 등 21개)를 부르고, 음악은 `MusicCue`(Management · Wave · Boss · Merchant · Settlement)를 부른다. 새 큐는 enum 맨 끝에만 더한다(`audio-rules.md`).
- 채집 던전 화면(`Assets/01.Code/UI/Habitat/`)은 아직 어느 큐도 부르지 않는다.
- 게임은 "켜 두고 구경하는 경영"이다. 같은 소리가 몇 시간 동안 되풀이되므로 크기는 작게, 자주 나는 소리는 간격을 두고 묶어서 낸다.

## 1. 음악 (루프)

| 우선 | 곡 | 쓰는 때 | 느낌(제안) | 기존 큐 |
|---|---|---|---|---|
| 1 | 타이틀 | Start 씬 | 짧은 던전 주제 | 없음(새 큐) |
| 1 | 운영 바탕곡 1 ~ 3곡 | Habitat 씬 평소. 곡이 끝나면 다음 곡으로 돌림 | 잔잔하고 반복 피로가 적은 곡. 2 ~ 3분 루프 | `Management` 재사용 가능 |
| 2 | 용사 도전 | 7단계(용사) 대결이 진행되는 동안만 | 바탕곡보다 조금 긴장 | `Boss` 재사용 가능 |
| 3 | 끝맺음 짧은 곡 | 목표 8 · 30회차 끝맺음 카드(화면 미구현) | 5 ~ 10초 마무리 곡(루프 아님) | `Settlement` 재사용 가능 |

도전 1 ~ 6단계에 곡을 바꿀지는 미정이다(10분에 약 3번 열려 자주 바뀐다).

## 2. 효과음 · 화면 조작

화면 쪽(각 View)에서 낸다. 크기는 작게.

| 우선 | 소리 | 쓰는 때 | 기존 큐 |
|---|---|---|---|
| 1 | 버튼 누름 | 모든 버튼, 탭 전환 | `UiClick` |
| 1 | 창 열기 / 닫기 | 설치 창 · 시설 패널 · 야영지 · 설정 · 안내 | `UiOpen` / `UiClose`(서로 다른 소리) |
| 1 | 막힘 | 마력 부족 · 놓을 수 없는 칸 · "앞 노드를 먼저 여세요" 같은 막힌 조작(반드시 소리, 규칙 6) | `UiFail` |
| 2 | 배속 · 멈춤 | 1 · 2 · 3배, Space 멈춤 | `UiClick` 또는 새 큐 |

## 3. 효과음 · 플레이어 행동

`HabitatCommands`의 명령이 성공했을 때 낸다.

| 우선 | 소리 | 명령 | 기존 큐 |
|---|---|---|---|
| 1 | 시설 놓기 | `PlaceFacility` | `BuildInstall` |
| 1 | 시설 강화 | `UpgradeFacility` | 새 큐(망치질) |
| 1 | 일꾼 들이기 | `HireWorker` · `HireWorkerAt` | `UnitPlace` |
| 1 | 손님 부르기 | `CallGuests` | 새 큐(종 · 뿔피리) |
| 1 | 노드 열기 | `OpenNode` | 새 큐(돌문 · 벽 무너짐) |
| 2 | 일꾼 옮기기 · 배정 | `MoveWorkerTo` · `AssignWorker` | `UnitPlace`(작게) |
| 2 | 레벨 올리기 | `LevelUpWorker` | 새 큐(짧은 상승음) |
| 2 | 장식 놓기 / 치우기 | `PlaceDecoration` / `RemoveDecoration` | `BuildInstall`(작게) |
| 3 | 시설 옮기기 / 철거 | `MoveFacility` / `RemoveFacility` | 새 큐 |
| 3 | 도전 부르기 | `CallChallenge` | 새 큐(북) |

## 4. 효과음 · 판에서 저절로 일어나는 일

`HabitatEventKind` 사건이다. 빈도는 측정 봇 10시간 판(2026-12-15) 기준이다. **자주 나는 소리는 그대로 내면 안 된다.**

| 우선 | 사건 | 빈도 | 내는 법(제안) | 기존 큐 |
|---|---|---|---|---|
| 1 | 등급 오름 | 판 내내 가끔 | 한 번, 또렷하게 | 새 큐(팡파르 짧게) |
| 1 | 목표 완료 | 약 12 ~ 16분에 한 번 | 한 번, 또렷하게 | `UiReward` |
| 1 | 진화 `Evolved` | 10분에 0 ~ 3번 | 한 번씩 | 새 큐(반짝임) |
| 1 | 도전 이김 / 짐 `ChallengeWon` / `ChallengeLost` | 10분에 약 3번 | 이김 · 짐 다른 소리 | 새 큐 둘 |
| 2 | 용사 회차 중간 승리 `ChallengeStepWon` | 용사 회차마다 회차 수만큼 | 짧게 | 새 큐 |
| 2 | 단골 다시 옴 `RegularArrived` | 1시간 뒤 10분에 약 4번 | 인사 띠와 함께 짧게 | 새 큐(문 종) |
| 2 | 손님 만족 `Satisfied` | 처음 10분에 15번 → 10시간 뒤 10분에 약 290번(초당 0.5번) | 묶어서, 아주 작게(예: 1초에 최대 1번) | 새 큐(동전 · 반짝) |
| 2 | 전투 대결 이김 / 짐 `DuelWon` / `DuelLost` | 처음 10분에 9번 → 10시간 뒤 10분에 약 1,200번(초당 2번) | 묶어서 아주 작게, 또는 화면에 보이는 시설만 | `Hit` · `AttackBow` |
| 3 | 도전 멈춤 · 환급 `ChallengeAborted` | 거의 없음 | 한 번 | `UiFail` |

## 5. 바탕 소리 (선택)

| 우선 | 소리 | 쓰는 때 |
|---|---|---|
| 3 | 던전 바람 · 물방울 루프 | 음악 아래에 아주 작게 |
| 3 | 채집 소리(곡괭이 · 버섯 따기) | 손님이 시설을 쓸 때. 빈도가 만족 손님보다 높으므로 묶어서 내거나 빼기 |

## 6. 정할 것 (미정)

- 소리를 지금 넣을지, 보류를 이어 갈지.
- 소리를 어디서 구할지(무료 팩 · 직접 만들기). 쓰는 조건(라이선스)도 확인해야 한다.
- 위 표의 우선 1만 넣을지, 2까지 넣을지.
- 설정 창에 음량 조절(음악 · 효과음)을 둘지. 지금 설정 창에는 없다.
- 자주 나는 소리(만족 · 대결)의 묶음 규칙: 간격, 최대 동시 개수, 화면 밖 시설 소리를 뺄지.

## 7. 적용한 것 (2026-12-15)

팩: Andrea Baroni(Cyberleaf Studio) "Modern UI SFX" · "The 16-bit Jukebox". 출처 표기 없이 써도 되는 산 판 조건과, 무료 · Patreon 판은 출처를 적어야 하는 조건이 함께 있어 타이틀 설정 창에 "음악 · 효과음 / Andrea Baroni (Cyberleaf Studio)"를 둔다. 팩은 다시 배포 · 리믹스할 수 없다.

곡 · 소리는 **파일 이름과 빠르기로만 골랐다(들어 보지 않음).** 바꾸려면 생성기 `HabitatAudioBuilder`(메뉴 Tools/Dungeon Keeper/Apply Habitat Audio)의 표를 고쳐 다시 돌리거나 `Assets/07.SO/Audio`의 두 표에서 바꿔 끼운다.

| 자리 | 큐 | 파일 |
|---|---|---|
| 타이틀 곡 | `MusicCue.Title`(새) | Amigatrack TheDarkForest(loop)(90) |
| 운영 바탕곡(셋을 차례로) | `MusicCue.Management` | CavesOfWonderAndDeath(loop)(96) → IntoTheLair(loop)(100) → TombsOfTheAncientGraveyard(75)(loop) |
| 용사(7단계) 도전 중 | `MusicCue.Boss` | BossFight(loop)(155) |
| 버튼 | `UiClick` | ClickyButton1a · 1b |
| 도전 부르기 | `UiConfirm` | SnappyButton1 |
| 창 열기 / 닫기 | `UiOpen` / `UiClose` | OpenOrEnable1 / CloseOrDisable1 |
| 막힘 | `UiFail` | Error1 |
| 시설 놓기 | `BuildInstall` | Popup2 |
| 일꾼 들이기 | `UnitPlace` | Popup1 |
| 시설 강화 | `FacilityUpgrade`(새) | Success3 |
| 손님 부르기 | `CallGuests`(새) | GenericNotification1 |
| 노드 열기 | `OpenNode`(새) | Maximize1 |
| 등급 오름 | `GradeUp`(새) | Success12a |
| 목표 완료 | `GoalDone`(새) | Success10 |
| 진화 | `Evolve`(새) | Success7a |
| 도전 이김 / 짐 | `ChallengeWon` / `ChallengeLost`(새) | Stinger-Victory[Amigatrack] / Stinger-GameOver[Amigatrack] |
| 일꾼 옮기기 · 떼기(작게) | `WorkerMove`(새, 우선 2) | Popup1 |
| 일꾼 레벨 올리기 | `WorkerLevelUp`(새, 우선 2) | Success5 |
| 장식 놓기(작게) | `DecorationPlace`(새, 우선 2) | Popup3 |
| 장식 치우기(작게) | `DecorationRemove`(새, 우선 2) | LittleSwoosh1a |
| 시설 옮기기 | `FacilityMove`(새, 우선 3) | SwooshSlide1a |
| 시설 철거 | `FacilityRemove`(새, 우선 3) | Minimize1 |
| 용사 회차 중간 승리 | `ChallengeStepWon`(새, 우선 2) | Success2 |
| 단골 다시 옴 | `RegularArrived`(새, 우선 2) | GenericNotification3 |
| 도전 멈춤 · 환급 | `UiFail`(우선 3) | Error1 |
| 손님 만족(아주 작게 · 화면 안 시설만 · 1초에 한 번) | `GuestSatisfied`(새, 우선 2) | Popup4a |
| 전투 대결 이김 / 짐(아주 작게 · 화면 안 시설만 · 둘을 합쳐 2초에 한 번) | `DuelWon` / `DuelLost`(새, 우선 2) | ClickyButton5a / Minimize2 |

- 만족 · 대결 묶음 규칙(2026-12-15 사용자 "화면 안 것만 · 간격 제한", 대결 "이김 · 짐 다르게"): 카메라에 시설 가운데가 보일 때만, 만족은 1초 · 대결은 이김 · 짐을 합쳐 2초에 한 번까지 내고 그 사이 것은 건너뛴다.
- 아직 없는 것: 끝맺음 짧은 곡, 바탕 소리. 멈춤은 설정 창을 열 때뿐이라 창 열기 소리로 둔다.
- 버튼 · 창 소리는 원래 있던 `UiSfxInstaller`가 모든 버튼 · 창에 붙인다. 행동 소리는 `HabitatPlayController`의 명령 자리에서, 판 사건 · 등급 · 목표 · 용사 음악은 `HabitatSoundCues`가 낸다. 막힌 명령(마력 부족 · 놓을 수 없음 · 앞 노드 잠김)은 막힘 소리.
- 음악 큐 하나에 곡을 여럿 둘 수 있다(`Alternates`). 둘 이상이면 한 곡이 끝날 때마다 다음 곡으로 넘어간다.
- 가져오기 설정: 쓰는 곡은 스트리밍 · Vorbis 0.6, 쓰는 소리는 메모리에 풀어 둠 · ADPCM. 쓰지 않는 파일은 그대로다.
- Habitat 씬에는 소리 표를 넘기는 `RuntimeAssetInstaller`가 없어 에디터에서 Habitat 씬을 바로 플레이하면 소리가 나지 않는다. 타이틀에서 들어가면 난다(씬은 다른 세션이 고치는 중이라 손대지 않음).

## 8. 무음 수정 (2026-12-15 사용자 요청)

빌드 타이틀과 Habitat 모두 AudioListener가 없고, Habitat에는 RuntimeAssetInstaller도 없다. 음량 기본값(효과음 0.5 · 음악 0.4), 전역 음량 1 · 일시정지 false, 프로젝트 오디오 사용 설정은 정상이다. 타이틀의 카탈로그 참조는 연결돼 있다.

- 두 씬의 Main Camera에 AudioListener를 하나씩 둔다. 씬 전환 시 이전 카메라와 함께 사라져 중복되지 않게 한다.
- Habitat에도 기존 사운드·음악·이벤트·전투 효과·선 재질 카탈로그를 RuntimeAssetInstaller로 넘겨 씬 직접 실행에서도 동작하게 한다.
- HabitatAudioBuilder에 씬 오디오 복구를 멱등 실행하는 경로를 두고 HabitatScreenBuilder의 씬 생성에도 같은 배선을 적용한다. Resources 로딩이나 사용자 음량 강제 변경은 하지 않는다.
- 실제 재생 검증은 사용자 저장을 먼저 백업하고 복원·해시 대조하며, 타이틀→Habitat 전환 뒤 리스너 1개와 음악·효과음 출력 신호를 확인한다.

## 9. 배속 소리 · 음량 조절 (2026-12-15 사용자 "남은 소리 · 음량 조절")

| 큐 | 언제 | 파일 | 음량 | 간격 |
|---|---|---|---|---|
| SpeedUp | 배속을 2배 · 3배로 올림 | SlidesAndTransitions/Maximize2 | 0.4 | 0.1초 |
| SpeedDown | 1배로 되돌림 | SlidesAndTransitions/Minimize3 | 0.4 | 0.1초 |

- 배속이 실제로 바뀔 때만 난다(같은 배속을 다시 고르면 안 남). 단추를 누를 때의 공통 딸깍은 그대로 난다.
- 설정 창 전체 화면 아래에 효과음 · 음악 음량 막대 두 줄(0 ~ 100%). 기존 저장 키(`audio.sfx.volume` 기본 0.5, `audio.music.volume` 기본 0.4)를 그대로 쓰므로 타이틀 쪽 설정과 같은 값이다. 끄는 동안 들려주기 소리는 내지 않는다. 창 높이 460 → 540.
