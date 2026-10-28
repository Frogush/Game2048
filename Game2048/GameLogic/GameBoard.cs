using System;
using System.Collections.Generic;

namespace Game2048.GameLogic
{
    public class GameBoard
    {
        public int Size { get; private set; }
        public int[,] Cells { get; private set; }
        public int Score { get; private set; }
        public int TargetValue { get; private set; }

        private Random _random = new Random();

        public GameBoard(int size, int targetValue)
        {
            Size = size;
            TargetValue = targetValue;
            Cells = new int[size, size];
            Score = 0;
            AddRandomTile();
            AddRandomTile();
        }

        public void Reset()
        {
            Cells = new int[Size, Size];
            Score = 0;
            AddRandomTile();
            AddRandomTile();
        }

        private void AddRandomTile()
        {
            var emptyCells = new List<(int r, int c)>();
            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                    if (Cells[r, c] == 0) emptyCells.Add((r, c));

            if (emptyCells.Count == 0) return;

            var cell = emptyCells[_random.Next(emptyCells.Count)];
            Cells[cell.r, cell.c] = _random.Next(10) < 9 ? 2 : 4;
        }
    }

    public enum Direction { Left, Right, Up, Down }
}