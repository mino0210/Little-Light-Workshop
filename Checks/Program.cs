using System;
using CircuitFlow;

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

var boards = CircuitBoard.Stages;
Require(boards.Length == 50, "Expected five chapters of ten stages.");
int cells = 0;
for (int i = 0; i < boards.Length; i++)
{
    var board = boards[i];
    Require(board.Id == $"{i / 10 + 1}-{i % 10 + 1}", $"Unexpected stage {board.Id}");
    Require(!board.Evaluate(board.Initial, out _), $"{board.Id} starts solved");
    Require(board.Evaluate(board.Solution, out _), $"{board.Id} cannot be solved");

    // Disconnect the source while leaving the rest of the solution intact.
    var disconnected = (int[])board.Solution.Clone();
    disconnected[board.Source] &= ~(1 << board.SourceSide);
    Require(!board.Evaluate(disconnected, out var powered) && !Array.Exists(powered, p => p),
        $"{board.Id} conducts without a source");

    for (int cell = 0; cell < board.Initial.Length; cell++)
    {
        int mask = board.Initial[cell];
        bool reachable = false;
        for (int turn = 0; turn < 4; turn++)
        {
            reachable |= mask == board.Solution[cell];
            mask = CircuitBoard.Rotate(mask);
        }
        Require(reachable && mask == board.Initial[cell], $"{board.Id} tile {cell}");
        cells++;
    }
}

var first = boards[0];
var ports = (int[])first.Initial.Clone();
ports[first.TutorialCell] = CircuitBoard.Rotate(ports[first.TutorialCell]);
Require(first.Evaluate(ports, out _), "Tutorial move failed");
Console.WriteLine($"Passed {boards.Length} stages, {cells} tiles and the tutorial move.");
