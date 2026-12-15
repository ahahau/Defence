using System;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>
    /// 채집 던전 수치. 값은 Docs/Design/DungeonHabitatCasualRules.md의 결정이고, 괄호의 번호는 케주얼 전환 문서의 결정 번호다.
    /// 실행 중에는 바꾸지 않는다.
    /// </summary>
    [Serializable]
    public sealed class HabitatSettings
    {
        [field: Header("손님")]
        [field: SerializeField, Tooltip("새 게임 뒤 첫 손님까지 초(앞 기획 첫 방문 5초, 기술 기본값).")]
        public float FirstGuestSeconds { get; private set; } = 5f;

        [field: SerializeField, Tooltip("빈자리가 있을 때 다음 손님까지 초(P1, 2026-12-09 30초에서 20초로).")]
        public float GuestIntervalSeconds { get; private set; } = 20f;

        [field: SerializeField, Tooltip("등급마다 손님이 오는 빠르기가 이만큼 늘어난다. 간격 = 위 값 ÷ (1 + 이 값 × 등급)(2026-12-09 사용자: 등급마다 더 자주 오게). 0이면 등급과 상관없다. 0.1(등급 5 = 13.3초, 10 = 10초).")]
        public float GuestRatePerGrade { get; private set; } = 0.1f;

        [field: SerializeField, Tooltip("등급 0의 동시 손님 상한(K10).")]
        public int BaseGuestCap { get; private set; } = 3;

        [field: SerializeField, Tooltip("등급마다 늘어나는 동시 손님 상한, 반올림(K10).")]
        public float GuestCapPerGrade { get; private set; } = 0.9f;

        [field: SerializeField, Tooltip("손님 한 명이 쓰는 횟수(7-1).")]
        public int UsesPerGuest { get; private set; } = 4;

        [field: SerializeField, Tooltip("한 번 쓰는 데 걸리는 초(7-1).")]
        public float SecondsPerUse { get; private set; } = 5f;

        [field: SerializeField, Tooltip("원하는 시설을 못 쓸 때 기다리는 초(K7-2).")]
        public float WaitSeconds { get; private set; } = 10f;

        [field: SerializeField, Tooltip("만족한 손님이 더 머무는 초(K7-1).")]
        public float SatisfiedStaySeconds { get; private set; } = 10f;

        [field: SerializeField, Tooltip("걷는 빠르기, 초당 칸(앞 기획 24장, 기술 기본값).")]
        public float WalkTilesPerSecond { get; private set; } = 2f;

        [field: SerializeField, Tooltip("던전 안 손님 한 명이 초당 내는 마력(T1).")]
        public float ManaPerGuestSecond { get; private set; } = 1f;

        [field: Header("시설")]
        [field: SerializeField, Tooltip("강화 전 시설의 회분(7-1).")]
        public int FacilityBaseStock { get; private set; } = 4;

        [field: SerializeField, Tooltip("강화 한 번에 늘어나는 회분(K6).")]
        public int StockPerUpgrade { get; private set; } = 4;

        [field: SerializeField, Tooltip("강화 최대 횟수(K6).")]
        public int MaxUpgrades { get; private set; } = 2;

        [field: SerializeField, Tooltip("고갈된 시설이 다시 차는 기본 초(7-1).")]
        public float BaseRegenSeconds { get; private set; } = 20f;

        [field: SerializeField, Tooltip("시설 놓기 값(마력).")]
        public int FacilityCost { get; private set; } = 35;

        [field: SerializeField, Tooltip("시설 강화 한 번 값(K6).")]
        public int UpgradeCost { get; private set; } = 35;

        [field: SerializeField, Tooltip("치울 때 돌려받는 몫, 그 시설에 쓴 마력 기준(K6).")]
        public float RemoveRefundRatio { get; private set; } = 0.5f;

        [field: Header("일꾼")]
        [field: SerializeField, Tooltip("첫 일꾼 들이기 값(K9-6).")]
        public int HireBaseCost { get; private set; } = 50;

        [field: SerializeField, Tooltip("한 명 들일 때마다 오르는 들이기 값(K9-6).")]
        public int HireCostStep { get; private set; } = 10;

        [field: SerializeField, HideInInspector, Tooltip("보류된 후보 기능의 기존 설정 호환. 현재 사용하지 않는다.")]
        public int RerollBaseCost { get; private set; } = 10;

        [field: SerializeField, HideInInspector, Tooltip("보류된 다시 뽑기 설정 호환. 현재 사용하지 않는다.")]
        public int RerollCostStep { get; private set; } = 10;

        [field: SerializeField, HideInInspector, Tooltip("보류된 후보 수 설정 호환. 현재는 단일 영입이다.")]
        public int CandidateCount { get; private set; } = 3;

        [field: SerializeField, Tooltip("시설 하나에 붙는 일꾼 상한(K1-6).")]
        public int WorkersPerFacility { get; private set; } = 3;

        [field: SerializeField, Tooltip("옮기거나 시설이 옮겨지거나 치워진 일꾼이 쉬는 초(K1-4 · K6).")]
        public float MoveRestSeconds { get; private set; } = 10f;

        [field: SerializeField, Tooltip("레벨 올리기 값 = 지금 레벨 × 이 값(K9-5).")]
        public int LevelCostPerLevel { get; private set; } = 25;

        [field: SerializeField, Tooltip("레벨 1부터의 힘(K9-4). 길이가 레벨 상한이다.")]
        public int[] StrengthByLevel { get; private set; } = { 10, 12, 14, 16, 18, 20 };

        [field: SerializeField, Tooltip("레벨 1부터의 재생 효과(0.1 = +10%, K9-4). 길이는 힘과 같게 둔다.")]
        public float[] RegenEffectByLevel { get; private set; } = { 0.10f, 0.15f, 0.20f, 0.25f, 0.30f, 0.35f };

        [field: SerializeField, Tooltip("주인 레벨 1의 일꾼 최대 레벨. 주인 레벨이 하나 오를 때마다 1씩 열린다(2026-12-15 사용자 승리 보상).")]
        public int OwnerFirstWorkerCap { get; private set; } = 3;

        [field: SerializeField, Tooltip("주인 레벨 하나에 필요한 도전 단계 승리 수(2026-12-15 사용자 \"2번마다\"). 용사 회차는 더 세지 않는다.")]
        public int OwnerWinsPerLevel { get; private set; } = 2;

        [field: Header("대결")]
        [field: SerializeField, Tooltip("등급 0 전투 모험가의 힘(K8-7). 12에서 10으로(P4, 2026-12-09 사용자).")]
        public int FightBaseStrength { get; private set; } = 10;

        [field: SerializeField, Tooltip("등급마다 오르는 전투 모험가 힘(K8-7).")]
        public int FightStrengthPerGrade { get; private set; } = 3;

        [field: SerializeField, Tooltip("초반 등급 수. 이 등급까지는 모험가 힘이 아래 값만큼만 오른다(2026-12-09 사용자: 초반 모험가 힘 늦추기). 0이면 처음부터 위 값. 3(힘 10 · 11 · 12 · 13 → 16 · 19 …).")]
        public int FightEarlyGrades { get; private set; } = 3;

        [field: SerializeField, Tooltip("초반 등급마다 오르는 전투 모험가 힘.")]
        public int FightEarlyStrengthPerGrade { get; private set; } = 1;

        [field: SerializeField, Tooltip("전투 모험가 힘 상한. 등급 20부터 이 값에 머문다(초반 늦추기 뒤, F2, 2026-12-09 사용자: 등급은 계속 오르고 힘만 64 상한).")]
        public int FightStrengthCap { get; private set; } = 64;

        [field: SerializeField, Tooltip("체력 = 힘 × 이 값(K8-7).")]
        public int FightHealthPerStrength { get; private set; } = 2;

        [field: SerializeField, Tooltip("남은 체력이 최대의 1/이 값(올림) 이하면 떠난다(K8-9).")]
        public int LeaveHealthDivisor { get; private set; } = 3;

        [field: SerializeField, Tooltip("모험가가 이기면 가장 약한 일꾼이 쉬는 초(K8-8).")]
        public float LoseRestSeconds { get; private set; } = 20f;

        [field: SerializeField, Tooltip("대결 결과를 보이는 초. 결과는 도착 때 정해진다(기술 기본값, E2).")]
        public float DuelShowSeconds { get; private set; } = 2f;

        [field: SerializeField, Tooltip("이긴 시설에서 싸운 일꾼마다 얻는 경험치(K9-3).")]
        public int ExperiencePerWin { get; private set; } = 10;

        [field: SerializeField, Tooltip("레벨 하나에 필요한 경험치(K9-3).")]
        public int ExperiencePerLevel { get; private set; } = 30;

        [field: SerializeField, Tooltip("진화에 필요한 승리 수(K9-1). 10에서 5로(2026-12-09 사용자).")]
        public int EvolveWins { get; private set; } = 5;

        [field: SerializeField, Tooltip("진화가 더하는 레벨 수만큼의 힘 · 재생 효과(K9-2).")]
        public int EvolveBonusLevels { get; private set; } = 2;

        [field: SerializeField, Tooltip("골렘 · 꽃눈이 맞는 시설에서 힘 · 재생에 곱하는 값(2026-12-10 사용자 +50%).")]
        public float AffinityGoodMultiplier { get; private set; } = 1.5f;

        [field: SerializeField, Tooltip("골렘 · 꽃눈이 맞지 않는 시설에서 힘 · 재생에 곱하는 값(2026-12-10 사용자 -25%).")]
        public float AffinityBadMultiplier { get; private set; } = 0.75f;

        [field: SerializeField, Tooltip("손님 유치 방침이 고른 목적 표에 곱하는 값(2026-12-15 사용자 ×2). 표가 0인 목적은 만들지 않는다.")]
        public float GuestPolicyWeight { get; private set; } = 2f;

        [field: Header("등급")]
        [field: SerializeField, Tooltip("만족 한 번의 등급 점수(K10).")]
        public int SatisfiedPoints { get; private set; } = 1;

        [field: SerializeField, Tooltip("일꾼이 대결에서 이긴 한 번의 등급 점수(K10).")]
        public int DuelWinPoints { get; private set; } = 3;

        [field: SerializeField, Tooltip("등급 n → n + 1에 필요한 점수는 이 값 × (n + 1)(K10).")]
        public int GradeStepPoints { get; private set; } = 10;

        // 손님 부르기(2026-12-09 사용자: 남는 마력 쓸 곳 "손님 부르기 강화" · "끝없는 단계 + 상한도 올림" · 첫 값 "300")
        [field: SerializeField, Tooltip("손님 부르기 첫 단계 값(300 · 600 · 900 …).")]
        public int CallBaseCost { get; private set; } = 300;

        [field: SerializeField, Tooltip("손님 부르기 값이 단계마다 오르는 양. 처음엔 두 배씩이었으나 후반 마력이 남아 300씩 더하기로 바꿈(2026-12-09 사용자 \"300씩 더하기\").")]
        public int CallCostStep { get; private set; } = 300;

        [field: SerializeField, Tooltip("손님 부르기 한 단계마다 손님이 오는 빠르기가 이만큼 늘어난다. 간격을 (1 + 이 값 × 단계)로 한 번 더 나눈다.")]
        public float CallSpeedPerLevel { get; private set; } = 0.1f;

        [field: SerializeField, Tooltip("손님 부르기 한 단계마다 늘어나는 동시 손님 상한.")]
        public int CallCapPerLevel { get; private set; } = 1;

        [field: Header("노드")]
        [field: SerializeField, Tooltip("처음 여는 노드 값(R6, 2026-12-09 사용자 “100부터 열 때마다 +100”).")]
        public int NodeOpenBaseCost { get; private set; } = 100;

        [field: SerializeField, Tooltip("노드를 하나 열 때마다 오르는 값(R6).")]
        public int NodeOpenCostStep { get; private set; } = 100;

        [field: SerializeField, Tooltip("시작 뒤 연 노드 하나마다 손님이 오는 빠르기가 이만큼 늘어난다. 간격을 (1 + 이 값 × 연 노드 수)로 한 번 더 나눈다(2026-12-13 사용자 \"3%로 넣어 줘\", 기획 DungeonHabitatIdeaCheck20261213).")]
        public float NodeSpeedPerOpen { get; private set; } = 0.03f;

        [field: SerializeField, Tooltip("사다리에서 이어진 사다리로 옮겨 가는 초(R7, 기술 기본값 약 1초).")]
        public float LadderSeconds { get; private set; } = 1f;

        // 도전 대결(목표 사슬 기획 3장 · C1~C12, 2026-12-09 사용자). 배열 순서가 1 ~ 7단계(7 = 용사, 2026-12-10 사용자)다.
        [field: Header("도전 대결")]
        [field: SerializeField, Tooltip("단계별 도전자 힘. 일반 모험가 힘 상한(64)과 따로다.")]
        public int[] ChallengeStrengths { get; private set; } = { 40, 50, 58, 66, 72, 84, 96 };

        [field: SerializeField, Tooltip("단계별 부르는 값(마력).")]
        public int[] ChallengeCosts { get; private set; } = { 300, 600, 900, 1200, 1500, 1800, 2400 };

        [field: SerializeField, Tooltip("단계별 이기면 받는 마력(낸 값의 2배, 낸 값 포함).")]
        public int[] ChallengeRewardMana { get; private set; } = { 600, 1200, 1800, 2400, 3000, 3600, 4800 };

        [field: SerializeField, Tooltip("단계별 이기면 받는 등급 점수. 일반 승리 3점은 더하지 않는다(C6).")]
        public int[] ChallengePoints { get; private set; } = { 20, 30, 40, 50, 60, 70, 100 };

        [field: SerializeField, Tooltip("결과가 나온 뒤 다음 도전까지 공통 게임 초(C2).")]
        public float ChallengeCooldownSeconds { get; private set; } = 180f;

        // 장식(2026-12-10 사용자 "꾸미기 장식"): 효과 없음 · 종류별 고정값 · 개수 제한 없음 · 치우면 환불 없음.
        [field: Header("장식")]
        [field: SerializeField, Tooltip("장식 값. 순서는 HabitatDecorationKind(촛불 · 항아리 · 책장 · 모닥불 · 보물상자, 그 뒤 얼음 · 용암 · 무덤 세트 4종씩). 세트 장식은 2000 · 2500 · 3000 · 3500(2026-12-14 사용자 \"세트마다 2000~3500\").")]
        public int[] DecorationCosts { get; private set; } = { 100, 200, 400, 800, 1500, 2000, 2500, 3000, 3500, 2000, 2500, 3000, 3500, 2000, 2500, 3000, 3500 };

        [field: SerializeField, Tooltip("장식 세트가 열리는 등급. 순서는 기본 · 얼음 · 용암 · 무덤(2026-12-14 사용자 \"등급 문턱마다\", 예시 값 10 · 20 · 30).")]
        public int[] DecorationSetGrades { get; private set; } = { 0, 10, 20, 30 };

        // 단골 손님(2026-12-14 사용자 결정, 케주얼 전환 17장): 효과 없음 · 구경만.
        [field: Header("단골")]
        [field: SerializeField, Tooltip("만족하고 떠난 채굴 · 채집 손님이 명부에 오를 확률(사용자 \"가끔: 5명 중 1명\").")]
        public float RegularJoinChance { get; private set; } = 0.2f;

        [field: SerializeField, Tooltip("새 채굴 · 채집 손님 자리에 같은 목적의 단골이 올 확률(새 손님 4명 중 1명꼴).")]
        public float RegularVisitChance { get; private set; } = 0.25f;

        [field: SerializeField, Tooltip("명부 최대 인원. 차면 RegularForgetSeconds보다 오래 안 온 사람만 지우고 올린다. 0이면 단골이 생기지도 오지도 않는다(명부는 남음). 이름 수 24를 넘기면 24로 본다.")]
        public int RegularCap { get; private set; } = 12;

        [field: SerializeField, Tooltip("단골이 들어온 뒤 다시 올 수 있기까지 게임 초(2026-12-14 사용자 \"다녀간 뒤 쉬는 시간\" · \"20분\", 2026-12-15 사용자 \"20 → 30분\", 1시간 뒤 10분에 6번 오던 것을 4번쯤으로).")]
        public float RegularRestSeconds { get; private set; } = 1800f;

        [field: SerializeField, Tooltip("명부가 찼을 때 지울 수 있는 단골: 마지막으로 온 지 이 게임 초가 넘은 사람(2026-12-15 사용자 \"오래 안 온 사람만 지움\", 쉬는 시간의 두 배, 쉬는 시간을 30분으로 늘리며 같은 날 사용자 \"두 배로 60분\"). 그런 사람이 없으면 새 손님은 명부에 오르지 않는다.")]
        public float RegularForgetSeconds { get; private set; } = 3600f;

        [field: SerializeField, Tooltip("단골이 들어올 때 금빛 인사 글자를 띄우는 게임 초(사용자 \"4초\").")]
        public float RegularGreetSeconds { get; private set; } = 4f;
    }
}
