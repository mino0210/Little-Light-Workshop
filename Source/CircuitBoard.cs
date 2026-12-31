using System;

namespace CircuitFlow
{
    // Row-major cells, clockwise port bits: north, east, south, west.
    public sealed class CircuitBoard
    {
        public const int North = 0, East = 1, South = 2, West = 3;
        public const int DefaultStagesPerChapter = 10;
        public static readonly int[] ChapterSizes = { 6, 7, 8, 9, 10 };
        public readonly string Id;
        public readonly int LayoutVersion;
        public readonly int Number;
        public readonly int TutorialCell;
        public readonly int Chapter, Size, Source, SourceSide;
        public readonly int[] Solution, Initial;
        public readonly bool[] Fixed;
        public readonly Route[] Routes;

        public sealed class Route
        {
            public readonly int GoalSide;
            public readonly int[] Cells;
            public int Goal => Cells[Cells.Length - 1];
            public Route(int goalSide, params int[] cells) { GoalSide = goalSide; Cells = cells; }
            public bool Lit(int[] ports, bool[] powered) =>
                powered[Goal] && (ports[Goal] & (1 << GoalSide)) != 0;
        }

        internal CircuitBoard(int chapter, int number, int sourceSide, Route[] routes, int[] turned, string layout, int layoutVersion = 2)
        {
            Chapter = chapter;
            Number = number;
            LayoutVersion = layoutVersion;
            Id = chapter + "-" + number;
            Size = ChapterSizes[chapter - 1];
            SourceSide = sourceSide;
            Routes = routes;
            Source = routes[0].Cells[0];
            Fixed = new bool[Size * Size];
            Solution = new int[Size * Size];
            DecodeLayout(layout);
            foreach (var route in routes) ValidateRoute(route);

            // Repeated indices encode multiple counterclockwise setup turns.
            Initial = (int[])Solution.Clone();
            foreach (int i in turned) Initial[i] = Rotate(Initial[i], 3);
            TutorialCell = Id == "1-1" ? turned[0] : -1;
        }

        void DecodeLayout(string layout)
        {
            var rows = layout.Split('/');
            if (rows.Length != Size) throw new ArgumentException(Id + " row count");
            for (int y = 0; y < Size; y++)
            {
                if (rows[y].Length != Size) throw new ArgumentException(Id + " row width");
                for (int x = 0; x < Size; x++)
                {
                    int mask = "0123456789abcdef".IndexOf(rows[y][x]);
                    if (mask < 0 || (mask & (mask-1)) == 0 || mask == 15)
                        throw new ArgumentException(Id + " unsupported circuit");
                    Solution[y*Size+x] = mask;
                }
            }
        }

        // Hint paths must follow connected ports between two board edges.
        void ValidateRoute(Route route)
        {
            var path = route.Cells;
            if (path[0] != Source || Neighbor(Source, SourceSide) >= 0 || Neighbor(route.Goal, route.GoalSide) >= 0)
                throw new ArgumentException(Id + " terminal placement");
            for (int i=0; i<path.Length; i++)
            {
                int a = i == 0 ? SourceSide : Direction(path[i],path[i-1]);
                int b = i == path.Length-1 ? route.GoalSide : Direction(path[i],path[i+1]);
                int pair = (1<<a) | (1<<b);
                if ((Solution[path[i]] & pair) != pair) throw new ArgumentException(Id + " broken hint path");
            }
        }

        // A wire conducts only when the adjacent tile has a return port.
        static bool Connected(int fromMask, int toMask, int side)
        {
            int opposite = (side + 2) % 4;
            return (fromMask & (1 << side)) != 0 && (toMask & (1 << opposite)) != 0;
        }

        public static readonly CircuitBoard[] Stages = WorkshopStages.Load();

        public static CircuitBoard Preview(int chapter) => Array.Find(Stages,b => b.Chapter == chapter);

        int Direction(int from, int to)
        {
            for (int d = 0; d < 4; d++) if (Neighbor(from, d) == to) return d;
            throw new ArgumentException("Stage path is not contiguous.");
        }

        int Neighbor(int cell, int side)
        {
            switch (side)
            {
                case North: return cell >= Size ? cell - Size : -1;
                case East: return cell % Size < Size - 1 ? cell + 1 : -1;
                case South: return cell + Size < Size * Size ? cell + Size : -1;
                default: return cell % Size > 0 ? cell - 1 : -1;
            }
        }

        public static int Rotate(int mask, int turns = 1)
        {
            return ((mask << turns) | (mask >> (4 - turns))) & 15;
        }

        public bool Evaluate(int[] ports, out bool[] powered)
        {
            powered = new bool[ports.Length];
            return Evaluate(ports, powered);
        }

        internal bool Evaluate(int[] ports, bool[] powered)
        {
            Array.Clear(powered, 0, powered.Length);
            if ((ports[Source] & (1 << SourceSide)) == 0) return false;
            // Mark cells on enqueue so each cell occupies at most one queue slot.
            Span<int> queue = stackalloc int[ports.Length];
            int read = 0, end = 0;
            powered[Source] = true;
            queue[end++] = Source;
            while (read < end)
            {
                int cell = queue[read++];
                for (int d = 0; d < 4; d++)
                {
                    int next = Neighbor(cell, d);
                    if (next < 0 || powered[next] || !Connected(ports[cell], ports[next], d)) continue;
                    powered[next] = true;
                    queue[end++] = next;
                }
            }
            // Any wiring that lights every terminal wins, including alternate paths.
            foreach (var route in Routes) if (!route.Lit(ports, powered)) return false;
            return true;
        }
    }
}
