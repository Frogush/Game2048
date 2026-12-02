using System;
using System.Collections.Generic;
using System.Linq;

namespace Game2048.GameLogic
{
    public class GameBoard
    {
        public int Size { get; private set; }
        public int[,] Cells { get; private set; }
        public int Score { get; private set; }
        public int MovesCount { get; private set; } // ДОБАВЛЕНО: счетчик ходов
        public bool IsGameOver { get; private set; }
        public bool IsWin { get; private set; }
        public int TargetValue { get; private set; }

        private Random _random = new Random();

        public GameBoard(int size, int targetValue)
        {
            Size = size;
            TargetValue = targetValue;
            Cells = new int[size, size];
            Score = 0;
            MovesCount = 0; // Инициализация
            IsGameOver = false;
            IsWin = false;
            AddRandomTile();
            AddRandomTile();
        }

        public void Reset()
        {
            Cells = new int[Size, Size];
            Score = 0;
            MovesCount = 0; // Сброс
            IsGameOver = false;
            IsWin = false;
            AddRandomTile();
            AddRandomTile();
        }

        public bool Move(Direction direction)
        {
            bool moved = false;
            int[,] original = (int[,])Cells.Clone();

            for (int i = 0; i < Size; i++)
            {
                int[] line = GetLine(i, direction);
                int[] newLine = ProcessLine(line);
                SetLine(i, newLine, direction);
            }

            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                    if (Cells[r, c] != original[r, c]) moved = true;

            if (moved)
            {
                MovesCount++; // ДОБАВЛЕНО: увеличиваем счетчик при успешном ходе
                AddRandomTile();
                CheckGameOver();
                CheckWin();
            }
            return moved;
        }

        private int[] GetLine(int index, Direction dir)
        {
            int[] line = new int[Size];
            for (int i = 0; i < Size; i++)
            {
                switch (dir)
                {
                    case Direction.Left: line[i] = Cells[index, i]; break;
                    case Direction.Right: line[i] = Cells[index, Size - 1 - i]; break;
                    case Direction.Up: line[i] = Cells[i, index]; break;
                    case Direction.Down: line[i] = Cells[Size - 1 - i, index]; break;
                }
            }
            return line;
        }

        private void SetLine(int index, int[] line, Direction dir)
        {
            for (int i = 0; i < Size; i++)
            {
                switch (dir)
                {
                    case Direction.Left: Cells[index, i] = line[i]; break;
                    case Direction.Right: Cells[index, Size - 1 - i] = line[i]; break;
                    case Direction.Up: Cells[i, index] = line[i]; break;
                    case Direction.Down: Cells[Size - 1 - i, index] = line[i]; break;
                }
            }
        }

        private int[] ProcessLine(int[] line)
        {
            List<int> nonZero = line.Where(x => x != 0).ToList();
            List<int> result = new List<int>();

            for (int i = 0; i < nonZero.Count; i++)
            {
                if (i + 1 < nonZero.Count && nonZero[i] == nonZero[i + 1])
                {
                    int merged = nonZero[i] * 2;
                    result.Add(merged);
                    Score += merged;
                    i++;
                }
                else
                {
                    result.Add(nonZero[i]);
                }
            }

            while (result.Count < Size) result.Add(0);
            return result.ToArray();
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

        private void CheckGameOver()
        {
            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                    if (Cells[r, c] == 0) return;

            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                {
                    if (r + 1 < Size && Cells[r, c] == Cells[r + 1, c]) return;
                    if (c + 1 < Size && Cells[r, c] == Cells[r, c + 1]) return;
                }
            IsGameOver = true;
        }

        private void CheckWin()
        {
            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                    if (Cells[r, c] >= TargetValue) IsWin = true;
        }

        public string Serialize()
        {
            // Простейшая сериализация матрицы в строку "2,0,4;0,0,8;..."
            var sb = new System.Text.StringBuilder();
            for (int r = 0; r < Size; r++)
            {
                for (int c = 0; c < Size; c++)
                {
                    sb.Append(Cells[r, c]);
                    if (c < Size - 1) sb.Append(",");
                }
                if (r < Size - 1) sb.Append(";");
            }
            return sb.ToString();
        }

        public void Deserialize(string state)
        {
            var rows = state.Split(';');
            for (int r = 0; r < Size; r++)
            {
                var cells = rows[r].Split(',');
                for (int c = 0; c < Size; c++)
                {
                    Cells[r, c] = int.Parse(cells[c]);
                }
            }
        }
        public void SetScoreAndMoves(int score, int moves)
        {
            Score = score;
            MovesCount = moves;
        }
    }

    public enum Direction { Left, Right, Up, Down }
}