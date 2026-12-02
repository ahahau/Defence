namespace Code.Run
{
    /// <summary>시연판 고정 지도의 칸 진입과 결과 확정을 관리한다.</summary>
    public sealed class RunDemoRoute
    {
        public enum Node
        {
            ThiefDefense,
            Merchant,
            StoryEvent,
            SapperDefense,
            OutpostRaid,
            EliteDefense,
            // 휴식·수리 칸(2026-12-02 사용자 결정 "두 갈래 모두 셋째 칸"). 예전 저장의 칸 번호를 지키려고 맨 끝에 둔다.
            Rest,
            // 습격 칸(2026-12-02 사용자 결정 "수배도 칸 바꾸기"): 수배 2단계부터 갈래의 한 칸 대신 열리는 방어 전투. 맨 끝에 둔다.
            Ambush,
        }

        /// <summary>갈래에서 고르는 칸(상인·글 사건·휴식, 그리고 그 하나를 대신하는 습격)인가.</summary>
        public static bool IsBranchNode(Node node) => node is Node.Merchant or Node.StoryEvent or Node.Rest or Node.Ambush;

        /// <summary>전투 없이 들르는 갈래 칸(상인·글 사건·휴식)인가. 습격은 전투라 아니다.</summary>
        public static bool IsVisitNode(Node node) => node is Node.Merchant or Node.StoryEvent or Node.Rest;

        // 갈래 칸을 끝낸 결과: 들르는 칸은 다녀옴, 습격은 승리(진 습격은 런이 끝나 다음 칸이 없다).
        private static Result BranchDone(Node node) => node == Node.Ambush ? Result.Victory : Result.Completed;

        public enum Result
        {
            Pending,
            Completed,
            Victory,
            Defeat,
            Retreat,
        }

        public RunDemoRoute(bool postRaidBranch = false)
        {
            PostRaidBranch = postRaidBranch;
        }

        /// <summary>원정과 정예 침입 사이에도 상인/글 사건 갈래를 둔다(2026-11-11 사용자 결정). 새 런은 켜고, 예전 저장은 저장된 값을 따른다.</summary>
        public bool PostRaidBranch { get; }

        public Node Current { get; private set; } = Node.ThiefDefense;
        public Result CurrentResult { get; private set; }
        public Node? ChosenBranch { get; private set; }

        /// <summary>원정 뒤 갈래에서 고른 칸.</summary>
        public Node? SecondBranch { get; private set; }
        public Result RaidResult { get; private set; }

        /// <summary>지금 상인·글 사건 칸이 원정 뒤 갈래인가. 상인 물건과 사건을 다시 뽑는 데 쓴다.</summary>
        public bool IsSecondBranch => IsBranchNode(Current) && RaidResult != Result.Pending;

        public bool IsFinished => CurrentResult != Result.Pending
            && (Current == Node.EliteDefense || (Current != Node.OutpostRaid && CurrentResult == Result.Defeat));

        /// <summary>현재 칸의 결과를 한 번만 확정한다.</summary>
        public bool TryResolve(Result result)
        {
            if (CurrentResult != Result.Pending) return false;
            bool allowed = Current switch
            {
                Node.Merchant or Node.Rest => result == Result.Completed,
                // 글 사건의 전투 선택지(무너진 벽 · 막아 선다)에서 지면 런이 끝난다.
                Node.StoryEvent => result is Result.Completed or Result.Defeat,
                Node.OutpostRaid => result is Result.Victory or Result.Defeat or Result.Retreat,
                _ => result is Result.Victory or Result.Defeat,
            };
            if (!allowed) return false;

            CurrentResult = result;
            if (Current == Node.OutpostRaid) RaidResult = result;
            return true;
        }

        /// <summary>지도에서 다음으로 열리는 칸인지 확인한다.</summary>
        public bool CanEnter(Node node)
        {
            if (CurrentResult == Result.Pending || IsFinished) return false;
            return Current switch
            {
                Node.ThiefDefense => IsBranchNode(node),
                Node.Merchant or Node.StoryEvent or Node.Rest or Node.Ambush => node == (IsSecondBranch ? Node.EliteDefense : Node.SapperDefense),
                Node.SapperDefense => node == Node.OutpostRaid,
                Node.OutpostRaid => PostRaidBranch ? IsBranchNode(node) : node == Node.EliteDefense,
                _ => false,
            };
        }

        /// <summary>현재 칸을 해결한 뒤 열리는 칸으로만 전진한다.</summary>
        public bool TryEnter(Node node)
        {
            if (!CanEnter(node)) return false;
            Current = node;
            CurrentResult = Result.Pending;
            if (IsBranchNode(node))
            {
                if (RaidResult == Result.Pending) ChosenBranch = node;
                else SecondBranch = node;
            }
            return true;
        }

        internal static RunDemoRoute Restore(Node current, Result currentResult, Node? branch, Result raidResult,
            Node? secondBranch = null, bool postRaidBranch = false)
        {
            RunDemoRoute route = new(postRaidBranch);
            bool atSecond = IsBranchNode(current) && raidResult != Result.Pending;
            if (current != Node.ThiefDefense)
            {
                if (branch == null || !IsBranchNode(branch.Value)) return null;
                route.TryResolve(Result.Victory);
                route.TryEnter(branch.Value);
                if (current != branch || atSecond)
                {
                    route.TryResolve(BranchDone(branch.Value));
                    route.TryEnter(Node.SapperDefense);
                    if (current is Node.OutpostRaid or Node.EliteDefense || atSecond)
                    {
                        route.TryResolve(Result.Victory);
                        route.TryEnter(Node.OutpostRaid);
                        if (current == Node.EliteDefense || atSecond)
                        {
                            if (!route.TryResolve(raidResult)) return null;
                            if (postRaidBranch)
                            {
                                if (secondBranch == null || !IsBranchNode(secondBranch.Value) || !route.TryEnter(secondBranch.Value)) return null;
                                if (current == Node.EliteDefense) route.TryResolve(BranchDone(secondBranch.Value));
                            }
                            if (current == Node.EliteDefense && !route.TryEnter(Node.EliteDefense)) return null;
                        }
                    }
                }
            }
            if (route.Current != current || route.ChosenBranch != branch || route.SecondBranch != secondBranch) return null;
            if (currentResult != Result.Pending && !route.TryResolve(currentResult)) return null;
            return route.RaidResult == raidResult ? route : null;
        }
    }
}
