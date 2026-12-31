using System;
using System.Collections.Generic;
using UnityEngine;

namespace CircuitFlow
{
    [Serializable]
    public sealed class StageRating
    {
        public string stageId;
        public int stars;
    }

    [Serializable]
    public sealed class Attempt
    {
        public int version = 3, layoutVersion;
        public string stageId;
        public List<string> cleared = new List<string>(), sealedStages = new List<string>();
        public int[] ports;
        public bool hinted, result;
        public int rotations;
        public List<string> props;
        public List<StageRating> ratings;
        public string rewardNotice;
        public bool resultSeen;
    }

    public sealed class WorkshopProgress
    {
        // Keep the installed key. Version 1 used an index and bit fields.
        const string SaveKey = "CircuitFlow.Workshop.v1";
        static readonly string[] SparrowStages = {"1-1","1-2","1-3","1-4","1-5"};
        readonly string key;
        readonly List<(int cell, int mask)> history = new List<(int cell, int mask)>(100);
        internal bool[] Powered { get; private set; }
        public Attempt State { get; private set; }
        public int Index => Array.FindIndex(CircuitBoard.Stages, b => b.Id == State.stageId);
        public CircuitBoard Board => CircuitBoard.Stages[Index];
        public bool ChapterComplete(int chapter)
        {
            // Stop at the first missing clear without allocating a chapter array.
            bool found = false;
            foreach (var board in CircuitBoard.Stages)
            {
                if (board.Chapter != chapter) continue;
                found = true;
                if (!State.cleared.Contains(board.Id)) return false;
            }
            return found;
        }
        public bool ChapterUnlocked(int chapter) => chapter==1 || ChapterComplete(chapter-1);
        public int Stars(string id)
        {
            if (!State.cleared.Contains(id)) return 0;
            var rating=State.ratings.Find(r=>r!=null && r.stageId==id && r.stars>=0 && r.stars<=3);
            return rating!=null ? Mathf.Max(1,rating.stars) : 1;
        }

        public int ResultStars => !State.result ? 0 : State.rotations>0 ? Rate(State.rotations) : Stars(Board.Id);
        public bool CanHint => !State.result && !State.hinted;
        static int Rate(int rotations) => rotations<=15 ? 3 : rotations<=30 ? 2 : 1;

        public bool CanUndo => history.Count > 0 && !State.result;
        public bool Unlocked(int index) => index >= 0 && index < CircuitBoard.Stages.Length &&
            ChapterUnlocked(CircuitBoard.Stages[index].Chapter) &&
            (index == 0 || State.cleared.Contains(CircuitBoard.Stages[index].Id) ||
             State.cleared.Contains(CircuitBoard.Stages[index-1].Id));

        public WorkshopProgress(string saveKey = SaveKey)
        {
            key = saveKey;
            State = Read(key) ?? Read(key + ".backup") ?? new Attempt {
                layoutVersion = CircuitBoard.Stages[0].LayoutVersion, stageId = CircuitBoard.Stages[0].Id, ports = (int[])CircuitBoard.Stages[0].Initial.Clone()
            };
            State.ratings ??= new List<StageRating>();
            State.props ??= new List<string>();
            EvaluateCurrentBoard();
            if (SyncRewards())
            {
                if(State.result && Board.Number==10 && ChapterComplete(Board.Chapter)) State.rewardNotice=WorkshopProp.Keys[Board.Chapter-1];
                Save();
            }
        }

        // Rebuild the collection from chapter clears when loading older saves.
        bool SyncRewards()
        {
            var earned=new List<string>();
            for(int chapter=1;chapter<=WorkshopProp.Keys.Length;chapter++)
                if(ChapterComplete(chapter)) earned.Add(WorkshopProp.Keys[chapter-1]);
            if(State.props.Count==earned.Count && earned.TrueForAll(State.props.Contains)) return false;
            State.props=earned;
            return true;
        }

        [Serializable]
        sealed class Legacy
        {
            public int version, stage, clears, seals;
            public int[] ports;
            public bool hinted, result;
        }

        // v1 stored the first five IDs as ordinals. Its sparse board is retired.
        static Attempt Migrate(Legacy old)
        {
            if (old.stage < 0 || old.stage >= SparrowStages.Length ||
                old.clears < 0 || old.clears > 31 || (old.clears & (old.clears+1)) != 0 ||
                (old.seals & ~old.clears) != 0 || (old.stage > 0 && (old.clears & (1 << (old.stage-1))) == 0)) return null;
            var s = new Attempt { stageId=SparrowStages[old.stage], hinted=old.hinted, result=old.result };
            for(int i=0;i<SparrowStages.Length;i++)
            {
                if ((old.clears & (1<<i)) != 0) s.cleared.Add(SparrowStages[i]);
                if ((old.seals & (1<<i)) != 0) s.sealedStages.Add(SparrowStages[i]);
            }
            return s;
        }

        // Reject incompatible saves before they can replace the backup.
        Attempt Read(string slot)
        {
            string json = PlayerPrefs.GetString(slot, "");
            if (json.Length == 0) return null;
            try
            {
                var s = JsonUtility.FromJson<Attempt>(json);
                if (s != null && s.version == 1) s = Migrate(JsonUtility.FromJson<Legacy>(json));
                if (s == null || (s.version != 2 && s.version != 3) || s.cleared == null || s.sealedStages == null ||
                    !s.sealedStages.TrueForAll(s.cleared.Contains)) return null;
                var board = Array.Find(CircuitBoard.Stages,b=>b.Id==s.stageId);
                if (board == null) return null;
                if (s.version == 2 || s.layoutVersion != board.LayoutVersion)
                {
                    s.version = 3;
                    s.layoutVersion = board.LayoutVersion;
                    s.ports = (int[])(s.result ? board.Solution : board.Initial).Clone();
                }
                if (!ValidPorts(board,s.ports)) return null;
                if (s.result != board.Evaluate(s.ports, out _) ||
                    (s.result && !s.cleared.Contains(s.stageId))) return null;
                return s;
            }
            catch (ArgumentException) { return null; }
        }

        static bool ValidPorts(CircuitBoard board,int[] ports)
        {
            if(ports==null || ports.Length!=board.Initial.Length) return false;
            for(int i=0;i<ports.Length;i++)
            {
                bool valid=false;
                for(int r=0;r<4;r++) valid |= CircuitBoard.Rotate(board.Solution[i],r)==ports[i];
                if(!valid || (board.Fixed[i] && ports[i]!=board.Initial[i])) return false;
            }
            return true;
        }

        public void Save()
        {
            string json = JsonUtility.ToJson(State);
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.SetString(key + ".backup", json);
            PlayerPrefs.Save();
        }

        bool EvaluateCurrentBoard()
        {
            if(Powered==null || Powered.Length!=State.ports.Length)
                Powered=new bool[State.ports.Length];
            return Board.Evaluate(State.ports,Powered);
        }

        public bool EnterStage(int index)
        {
            if(!Unlocked(index)) return false;
            // An earned result still needs to be presented before it becomes a replay.
            if(CircuitBoard.Stages[index].Id==State.stageId && State.result && !State.resultSeen) return true;
            return StartStage(index);
        }

        public bool StartStage(int index)
        {
            if (!Unlocked(index)) return false;
            State.stageId = CircuitBoard.Stages[index].Id;
            State.layoutVersion = Board.LayoutVersion;
            if(State.ports.Length!=Board.Initial.Length) State.ports=new int[Board.Initial.Length];
            State.result=false;
            State.rewardNotice=null;
            State.resultSeen=false;
            Reset();
            return true;
        }

        public bool Turn(int cell)
        {
            if (State.result || cell < 0 || cell >= State.ports.Length ||
                Board.Fixed[cell] || State.ports[cell] == 0) return false;
            if (State.rotations<int.MaxValue) State.rotations++;
            Change(cell, CircuitBoard.Rotate(State.ports[cell]));
            return true;
        }

        public bool Hint()
        {
            if (!CanHint) return false;
            State.hinted = true;
            Save();
            return true;
        }

        void Change(int cell, int mask)
        {
            if (history.Count == 100) history.RemoveAt(0);
            history.Add((cell, State.ports[cell]));
            State.ports[cell] = mask;
            if (EvaluateCurrentBoard())
            {
                State.result = true;
                if (!State.cleared.Contains(Board.Id)) State.cleared.Add(Board.Id);
                var rating=State.ratings.Find(r=>r!=null && r.stageId==Board.Id);
                if(rating==null) State.ratings.Add(new StageRating {stageId=Board.Id,stars=ResultStars});
                else rating.stars=Mathf.Max(rating.stars,ResultStars);
                if (!State.hinted && !State.sealedStages.Contains(Board.Id)) State.sealedStages.Add(Board.Id);
                if(SyncRewards()) State.rewardNotice=WorkshopProp.Keys[Board.Chapter-1];
            }
            Save();
        }

        // Undo restores the tile but keeps the rotation cost for scoring.
        public void Undo()
        {
            if (!CanUndo) return;
            var move = history[history.Count - 1];
            State.ports[move.cell] = move.mask;
            history.RemoveAt(history.Count - 1);
            EvaluateCurrentBoard();
            Save();
        }

        public void Reset()
        {
            if (State.result) return;
            Array.Copy(Board.Initial, State.ports, State.ports.Length);
            State.hinted=false;
            State.rotations=0;
            history.Clear();
            EvaluateCurrentBoard();
            Save();
        }
    }
}
