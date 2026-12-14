using System.Collections.Generic;

namespace Code.Habitat
{
    /// <summary>
    /// 단골 손님(2026-12-14 사용자 결정, 케주얼 전환 17장). 만족하고 떠난 채굴 · 채집 손님이 가끔 명부에 오르고,
    /// 새 손님이 들어올 때 가끔 같은 목적의 단골이 대신 온다. 목적은 먼저 평소대로 뽑으므로 손님 목적 비율은 바뀌지 않는다.
    /// </summary>
    public static class HabitatRegularRules
    {
        /// <summary>이름 목록(2026-12-14 사용자 "이대로 확정"). 명부 안에서는 겹치지 않는다.</summary>
        public static readonly IReadOnlyList<string> Names = new[]
        {
            "보리", "다람", "마루", "솔이", "단비", "하루", "누리", "도담", "바다", "별이", "초롱", "미르",
            "가람", "나래", "들꽃", "모래", "버들", "산이", "아라", "여울", "이슬", "조이", "한결", "해미"
        };

        /// <summary>만족하고 떠나는 손님을 가끔 명부에 올린다. 이미 단골이거나 전투 손님이면 그대로다.</summary>
        public static void TryJoin(HabitatSettings settings, HabitatWorldState state, HabitatGuest guest)
        {
            if (guest.Purpose == HabitatGuestPurpose.Fight || !guest.Satisfied || !string.IsNullOrEmpty(guest.RegularName)) return;
            if (HabitatRandom.Value(state.Seed, HabitatRandomStream.RegularJoin, guest.Id) >= settings.RegularJoinChance) return;

            List<HabitatRegular> regulars = Roster(state);
            if (regulars.Count >= settings.RegularCap) RemoveOldest(regulars);

            List<string> free = new List<string>();
            for (int i = 0; i < Names.Count; i++)
            {
                if (Find(regulars, Names[i]) == null) free.Add(Names[i]);
            }
            if (free.Count == 0) return;

            string name = free[HabitatRandom.Range(state.Seed, HabitatRandomStream.RegularName, free.Count, guest.Id)];
            regulars.Add(new HabitatRegular
            {
                Name = name,
                Purpose = guest.Purpose,
                LookId = guest.Id + 1,
                Visits = 1,
                LastVisit = guest.ArrivedAt
            });
        }

        /// <summary>새 손님 자리에 올 단골을 고른다. 같은 목적이고 지금 던전에 없으며 쉬는 시간이 지난 사람 중에서만. 없으면 null.</summary>
        public static HabitatRegular PickVisitor(HabitatSettings settings, HabitatWorldState state, int guestId, HabitatGuestPurpose purpose)
        {
            if (purpose == HabitatGuestPurpose.Fight) return null;
            List<HabitatRegular> regulars = Roster(state);
            if (regulars.Count == 0) return null;
            if (HabitatRandom.Value(state.Seed, HabitatRandomStream.RegularVisit, guestId) >= settings.RegularVisitChance) return null;

            List<HabitatRegular> candidates = new List<HabitatRegular>();
            for (int i = 0; i < regulars.Count; i++)
            {
                HabitatRegular regular = regulars[i];
                // 막 다녀간 단골은 쉬는 시간 동안 오지 않는다(2026-12-14 사용자 "다녀간 뒤 쉬는 시간" · "20분").
                if (state.Time - regular.LastVisit < settings.RegularRestSeconds) continue;
                if (regular.Purpose == purpose && !IsPresent(state, regular.Name)) candidates.Add(regular);
            }
            if (candidates.Count == 0) return null;
            return candidates[HabitatRandom.Range(state.Seed, HabitatRandomStream.RegularPick, candidates.Count, guestId)];
        }

        /// <summary>단골이 들어온다. 방문 수를 세고 옷 색을 이어받는다.</summary>
        public static void Arrive(HabitatWorldState state, HabitatRegular regular, HabitatGuest guest)
        {
            regular.Visits++;
            regular.LastVisit = state.Time;
            guest.RegularName = regular.Name;
            guest.RegularVisits = regular.Visits;
            guest.LookId = regular.LookId;
        }

        private static List<HabitatRegular> Roster(HabitatWorldState state)
        {
            if (state.Regulars == null) state.Regulars = new List<HabitatRegular>();
            return state.Regulars;
        }

        private static void RemoveOldest(List<HabitatRegular> regulars)
        {
            int oldest = 0;
            for (int i = 1; i < regulars.Count; i++)
            {
                if (regulars[i].LastVisit < regulars[oldest].LastVisit) oldest = i;
            }
            regulars.RemoveAt(oldest);
        }

        private static HabitatRegular Find(List<HabitatRegular> regulars, string name)
        {
            for (int i = 0; i < regulars.Count; i++)
            {
                if (regulars[i].Name == name) return regulars[i];
            }
            return null;
        }

        private static bool IsPresent(HabitatWorldState state, string name)
        {
            List<HabitatGuest> guests = state.Guests;
            for (int i = 0; i < guests.Count; i++)
            {
                if (guests[i].RegularName == name) return true;
            }
            return false;
        }
    }
}
