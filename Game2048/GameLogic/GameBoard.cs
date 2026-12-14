using System;
using System.Collections.Generic;
using System.Linq;

namespace Game2048.GameLogic
{
    // В: Основной класс игровой доски и всей математической логики игры
    public class GameBoard
    {
        public int Size { get; private set; }        // В: Размер сетки (4, 5 или 6)
        public int[,] Cells { get; private set; }    // В: Матрица значений плиток (0 = пустая клетка)
        public int Score { get; private set; }       // В: Текущий счёт партии
        public int MovesCount { get; private set; }  // В: Счётчик выполненных ходов
        public bool IsGameOver { get; private set; } // В: Флаг проигрыша
        public bool IsWin { get; private set; }      // В: Флаг победы
        public int TargetValue { get; private set; } // В: Целевое число (2048, 4096, 8192 или 999999)

        private Random _random = new Random();

        // В: Конструктор создаёт поле N×N и сразу размещает 2 стартовые плитки
        public GameBoard(int size, int targetValue)
        {
            Size = size;
            TargetValue = targetValue;
            Cells = new int[size, size];
            Score = 0;
            MovesCount = 0;
            IsGameOver = false;
            IsWin = false;
            AddRandomTile();
            AddRandomTile();
        }

        // В: Полный сброс доски и счётчиков для новой игры
        public void Reset()
        {
            Cells = new int[Size, Size];
            Score = 0;
            MovesCount = 0;
            IsGameOver = false;
            IsWin = false;
            AddRandomTile();
            AddRandomTile();
        }

        // В: Главный метод хода в одном из 4 направлений
        public bool Move(Direction direction)
        {
            bool moved = false;
            // В: Сохраняем копию матрицы до сдвига, чтобы понять, изменилось ли поле
            int[,] original = (int[,])Cells.Clone();

            // В: Обрабатываем каждую строку или столбец через универсальный сдвиг
            for (int i = 0; i < Size; i++)
            {
                int[] line = GetLine(i, direction);
                int[] newLine = ProcessLine(line);
                SetLine(i, newLine, direction);
            }

            // В: Сравниваем старую и новую матрицы
            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                    if (Cells[r, c] != original[r, c]) moved = true;

            // В: Если ход состоялся — считаем ход, спавним плитку и проверяем конец игры
            if (moved)
            {
                MovesCount++;
                AddRandomTile();
                CheckGameOver();
                CheckWin();
            }
            return moved;
        }

        // В: Считывает строку или столбец в массив так, как будто сдвиг идёт влево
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

        // В: Записывает обработанную линию обратно в матрицу с учётом направления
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

        // В: Убирает нули, сливает соседние одинаковые плитки и начисляет очки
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
                    i++; // В: Пропускаем следующую плитку, чтобы не было двойного слияния за один ход
                }
                else
                {
                    result.Add(nonZero[i]);
                }
            }

            while (result.Count < Size) result.Add(0);
            return result.ToArray();
        }

        // В: Генерирует 2 (90%) или 4 (10%) в случайной пустой ячейке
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

        // В: Оптимизированная проверка поражения с ранним выходом при наличии нулей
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

        // В: Проверка достижения целевой плитки для победы
        private void CheckWin()
        {
            for (int r = 0; r < Size; r++)
                for (int c = 0; c < Size; c++)
                    if (Cells[r, c] >= TargetValue) IsWin = true;
        }

        // В: Сериализация матрицы в строку формата "2,0,4;0,0,8;..." для сохранения в БД
        public string Serialize()
        {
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

        // В: Восстановление матрицы из сохранённой строки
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

        // В: Восстановление счёта и количества ходов при загрузке сохранённой партии
        public void SetScoreAndMoves(int score, int moves)
        {
            Score = score;
            MovesCount = moves;
        }
    }

    // В: Возможные направления движения плиток
    public enum Direction { Left, Right, Up, Down }
}