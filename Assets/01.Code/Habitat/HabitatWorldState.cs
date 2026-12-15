using System;
using System.Collections.Generic;
using UnityEngine;

namespace Code.Habitat
{
    /// <summary>채집 던전 한 판의 전체 상태. 이 객체 하나를 저장하면 그대로 이어 할 수 있게 둔다.</summary>
    [Serializable]
    public sealed class HabitatWorldState
    {
        /// <summary>판 시드. 손님 목적 · 동률 동전을 여기서 뽑는다.</summary>
        [field: SerializeField] public int Seed { get; set; }

        /// <summary>게임 시간(초). 배속이 곱해진 뒤의 시간이다.</summary>
        [field: SerializeField] public double Time { get; set; }

        /// <summary>마력. 안에서는 소수로 쌓고 화면에는 버림으로 보인다.</summary>
        [field: SerializeField] public double Mana { get; set; }

        [field: SerializeField] public int GradePoints { get; set; }

        /// <summary>다음 손님이 들어올 시각. 음수면 빈자리가 날 때까지 기다린다.</summary>
        [field: SerializeField] public double NextGuestAt { get; set; }

        /// <summary>다음에 줄 식별자. 시설 · 손님이 같이 쓴다.</summary>
        [field: SerializeField] public int NextId { get; set; } = 1;

        [field: SerializeField] public List<HabitatFacility> Facilities { get; set; } = new List<HabitatFacility>();

        /// <summary>들어온 순서(= 식별자 순)로 둔다.</summary>
        [field: SerializeField] public List<HabitatGuest> Guests { get; set; } = new List<HabitatGuest>();

        /// <summary>들인 순서로 둔다. 내보낼 수 없다(K9-6).</summary>
        [field: SerializeField] public List<HabitatWorker> Workers { get; set; } = new List<HabitatWorker>();

        /// <summary>지금까지 들인 일꾼 수. 들이기 값이 여기서 오른다(K9-6).</summary>
        [field: SerializeField] public int HiredCount { get; set; }

        /// <summary>보류된 후보 기능의 이전 저장 호환. 현재 영입에는 사용하지 않는다.</summary>
        [field: SerializeField] public int RerollsSinceHire { get; set; }

        /// <summary>보류된 후보 묶음 번호의 이전 저장 호환. 현재 영입에는 사용하지 않는다.</summary>
        [field: SerializeField] public int CandidateRound { get; set; }

        /// <summary>플레이어가 놓은 시설 수(미리 놓인 시설은 세지 않음). 안내 1단계가 본다.</summary>
        [field: SerializeField] public int FacilitiesPlaced { get; set; }

        /// <summary>치른 대결 수. 안내 6단계가 본다.</summary>
        [field: SerializeField] public int DuelsFought { get; set; }

        /// <summary>노드 칸으로 일꾼 옮기기에 성공했는가. 첫 자동 배정은 제외하며 안내 5단계가 본다.</summary>
        [field: SerializeField] public bool HasMovedWorker { get; set; }

        /// <summary>야영지의 손님 유치 방침. 옛 저장에는 없어 일반으로 읽힌다(2026-12-15 사용자).</summary>
        [field: SerializeField] public HabitatGuestPolicy GuestPolicy { get; set; }

        /// <summary>안내 카드 단계(0부터). 단계 수와 같으면 끝났다.</summary>
        [field: SerializeField] public int TutorialStep { get; set; }

        /// <summary>안내 카드를 닫았는가. 닫으면 그 판에서는 다시 보이지 않는다.</summary>
        [field: SerializeField] public bool TutorialClosed { get; set; }

        /// <summary>첫 성장 목표 완료를 알렸는가. 다시 알리지 않는다(F1).</summary>
        [field: SerializeField] public bool GoalNoticed { get; set; }

        /// <summary>손님 부르기 단계. 끝이 없고 줄지 않는다(2026-12-09 사용자).</summary>
        [field: SerializeField] public int CallLevel { get; set; }

        /// <summary>열린 노드 번호(R5 · R6). 비어 있으면 지도의 시작 노드를 연다.</summary>
        [field: SerializeField] public List<int> OpenNodes { get; set; } = new List<int>();

        /// <summary>플레이어가 마력으로 연 노드 수. 여는 값이 여기서 오른다(R6).</summary>
        [field: SerializeField] public int NodesOpened { get; set; }

        /// <summary>마친 목표 수(0 ~ 8). n이면 도전 n단계까지 열려 있다(목표 사슬 안 E, 7 = 용사).</summary>
        [field: SerializeField] public int GoalsDone { get; set; }

        /// <summary>완료를 알린 목표 수. 다시 알리지 않는다.</summary>
        [field: SerializeField] public int GoalsNoticed { get; set; }

        /// <summary>이긴 도전 단계. 1단계가 1, 2단계가 2, 3단계가 4, 4단계가 8이다.</summary>
        [field: SerializeField] public int ChallengeWinMask { get; set; }

        /// <summary>다음 도전을 부를 수 있는 게임 시각(C2). 결과가 나올 때 정해진다.</summary>
        [field: SerializeField] public double NextChallengeAt { get; set; }

        /// <summary>진행 중인 도전 하나(C2). 진행 단계가 None이면 없다.</summary>
        [field: SerializeField] public HabitatChallenge Challenge { get; set; } = new HabitatChallenge();

        /// <summary>골렘을 들일 수 있는가. 수정 광맥이 한 번이라도 생기면 열리고 닫히지 않는다(2026-12-10 사용자).</summary>
        [field: SerializeField] public bool GolemUnlocked { get; set; }

        /// <summary>꽃눈을 들일 수 있는가. 버섯밭이 한 번이라도 생기면 열리고 닫히지 않는다(2026-12-10 사용자).</summary>
        [field: SerializeField] public bool FlowerUnlocked { get; set; }

        /// <summary>이긴 용사 최고 회차(2026-12-10 사용자 "용사 뒤 끝없는 도전"). 예전 저장에서 용사를 이겼으면 규칙이 1로 본다.</summary>
        [field: SerializeField] public int HeroLapsWon { get; set; }

        /// <summary>놓인 장식(2026-12-10 사용자 "꾸미기 장식"). 예전 저장은 빈 목록으로 읽는다.</summary>
        [field: SerializeField] public List<HabitatDecoration> Decorations { get; set; } = new List<HabitatDecoration>();

        /// <summary>소식 일지 최근 줄(2026-12-14 사용자 "저장한다"). 오래된 줄이 앞이다. 예전 저장은 빈 일지로 읽는다.</summary>
        [field: SerializeField] public List<HabitatNewsLine> News { get; set; } = new List<HabitatNewsLine>();

        /// <summary>지금까지 더한 소식 줄 수. 소식판이 바뀐 것을 알아보는 데 쓴다.</summary>
        [field: SerializeField] public int NewsAdded { get; set; }

        /// <summary>단골 명부(2026-12-14 사용자 "단골 손님", 최대 12명). 예전 저장은 빈 명부로 읽는다.</summary>
        [field: SerializeField] public List<HabitatRegular> Regulars { get; set; } = new List<HabitatRegular>();

        /// <summary>만족한 손님 수(끝맺음 카드, 2026-12-15 사용자 "만족 손님 · 대결 승리도 새로 세기"). 예전 저장은 0부터 센다.</summary>
        [field: SerializeField] public int SatisfiedGuests { get; set; }

        /// <summary>전투 모험가와 벌인 대결 수. 도전 대결은 넣지 않는다(같은 날 사용자 "전투 모험가 대결만"). 예전 저장은 0부터 센다.</summary>
        [field: SerializeField] public int FightDuels { get; set; }

        /// <summary>전투 모험가 대결에서 일꾼이 이긴 수. 예전 저장은 0부터 센다.</summary>
        [field: SerializeField] public int FightWins { get; set; }

        /// <summary>목표 8 끝맺음 카드를 보여 줬는가.</summary>
        [field: SerializeField] public bool RecordGoalShown { get; set; }

        /// <summary>용사 상한 회차 끝맺음 카드를 보여 줬는가.</summary>
        [field: SerializeField] public bool RecordCapShown { get; set; }
    }
}
