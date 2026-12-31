using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace CircuitFlow.Editor
{
    public static class WorkshopStageCheck
    {
        // Validate authored layouts and the first playable move.
        [MenuItem("Tools/Circuit Flow/Validate stages")]
        public static void Run()
        {
            var ids = new HashSet<string>();
            var counts = new int[CircuitBoard.ChapterSizes.Length];
            int lastChapter = 0, lastNumber = 0, cells = 0;
            uint hash = 2166136261u;
            foreach (var b in CircuitBoard.Stages)
            {
                void Check(bool ok, string reason)
                {
                    if (!ok) throw new InvalidOperationException(b.Id + " " + reason);
                }

                Check(ids.Add(b.Id), "duplicate ID");
                Check(b.Chapter > lastChapter || b.Chapter == lastChapter && b.Number > lastNumber, "numeric order");
                Check(b.Number == ++counts[b.Chapter-1], "stage sequence");
                lastChapter = b.Chapter;
                lastNumber = b.Number;
                Check(b.Size == CircuitBoard.ChapterSizes[b.Chapter-1] && b.Initial.Length == b.Size*b.Size &&
                    b.Solution.Length == b.Initial.Length, "dimensions");
                Check(!b.Evaluate(b.Initial,out _) && b.Evaluate(b.Solution,out _), "initial or reference victory");
                var goals = new HashSet<int>();
                foreach(var r in b.Routes)
                {
                    Check(goals.Add(r.Goal*4+r.GoalSide), "duplicate terminal");
                    Check(new HashSet<int>(r.Cells).Count == r.Cells.Length, "repeated hint cell");
                }
                for(int i=0;i<b.Initial.Length;i++)
                {
                    int mask=b.Solution[i], start=b.Initial[i];
                    Check(mask>0 && mask<15 && (mask & (mask-1))!=0, "unsupported tile");
                    bool reachable=false;
                    for(int turn=0;turn<4;turn++) reachable |= CircuitBoard.Rotate(start,turn)==mask;
                    Check(reachable, "tile shape changed");
                    hash=unchecked((hash ^ (uint)(mask*16+start))*16777619u);
                }
                cells+=b.Initial.Length;
            }
            foreach(int count in counts)
                if(count<CircuitBoard.DefaultStagesPerChapter) throw new InvalidOperationException("Incomplete chapter");
            var first=CircuitBoard.Stages[0];
            var ports=(int[])first.Initial.Clone();
            ports[first.TutorialCell]=CircuitBoard.Rotate(ports[first.TutorialCell]);
            if(!first.Evaluate(ports,out _)) throw new InvalidOperationException("First tap failed");
            Debug.Log($"CircuitFlow stage check passed: {ids.Count} stages, {cells} circuits, layout {hash:X8}.");
        }
    }
}
