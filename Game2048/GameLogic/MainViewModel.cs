using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Game2048.GameLogic;

namespace Game2048
{
    // Н: Модель одной визуальной плитки для отображения в XAML
    public class TileViewModel
    {
        public int Value { get; set; }
        public string BackgroundColor { get; set; } = string.Empty;
        public string TextColor { get; set; } = string.Empty;
    }

    // В/Н: ViewModel-прослойка (MVVM), связывающая логику GameBoard с интерфейсом
    public class MainViewModel : INotifyPropertyChanged
    {
        private GameBoard? _board;                                             // В: Текущая логическая доска
        public ObservableCollection<TileViewModel> Cells { get; set; } = new(); // Н: Коллекция плиток для UniformGrid
        public int GridSize => _board?.Size ?? 4;                              // Н: Размер сетки для привязки

        private string _scoreText = string.Empty;
        public string ScoreText
        {
            get => _scoreText;
            set { _scoreText = value; OnPropertyChanged(); }
        }

        // Н: Текст всплывающих очков ("+16")
        private string _scorePopupText = string.Empty;
        public string ScorePopupText
        {
            get => _scorePopupText;
            set { _scorePopupText = value; OnPropertyChanged(); }
        }

        // Н: Флаг запуска XAML-анимации всплывающих очков
        private bool _isScorePopupVisible;
        public bool IsScorePopupVisible
        {
            get => _isScorePopupVisible;
            set { _isScorePopupVisible = value; OnPropertyChanged(); }
        }

        private int _lastScore;
        public event Action<bool>? GameEnded; // В: Событие окончания игры (true = победа, false = проигрыш)

        public MainViewModel() { StartNewGame(4, 2048); }

        // В: Запуск новой партии с нужным размером поля и целью
        public void StartNewGame(int size, int target)
        {
            _board = new GameBoard(size, target);
            _lastScore = 0;
            UpdateView();
        }

        // В/Н: Обработка хода: вызов логики, запуск звуков, анимации очков и проверка финала
        public bool Move(Direction dir)
        {
            if (_board == null || _board.IsGameOver || _board.IsWin) return true;

            int scoreBefore = _board.Score;
            bool moved = _board.Move(dir); // В: Логический сдвиг

            if (moved)
            {
                int gained = _board.Score - scoreBefore; // Н: Прирост очков за ход

                if (gained > 0)
                {
                    SoundManager.PlayMerge(); // Н: Звук слияния
                    ScorePopupText = $"+{gained}";

                    // Н: Запускаем всплывающую анимацию и сбрасываем флаг через 800 мс в UI-потоке
                    IsScorePopupVisible = true;
                    System.Windows.Threading.Dispatcher.CurrentDispatcher.BeginInvoke(new Action(() =>
                    {
                        System.Threading.Tasks.Task.Delay(800).ContinueWith(_ =>
                        {
                            System.Windows.Application.Current.Dispatcher.Invoke(() =>
                            {
                                IsScorePopupVisible = false;
                            });
                        });
                    }));
                }
                else
                {
                    SoundManager.PlayMove(); // Н: Обычный звук сдвига без слияния
                }

                _lastScore = _board.Score;
                UpdateView();

                if (_board.IsWin || _board.IsGameOver)
                {
                    GameEnded?.Invoke(_board.IsWin); // В: Уведомляем окно о победе или поражении
                    return true;
                }
            }
            return false;
        }

        // Н: Перерисовка визуальной коллекции Cells и счёта на основе матрицы _board
        private void UpdateView()
        {
            if (_board == null) return;
            Cells.Clear();
            for (int r = 0; r < _board.Size; r++)
            {
                for (int c = 0; c < _board.Size; c++)
                {
                    int val = _board.Cells[r, c];
                    Cells.Add(new TileViewModel
                    {
                        Value = val,
                        BackgroundColor = GetColor(val),
                        TextColor = val <= 4 ? "#776E65" : "#F9F6F2"
                    });
                }
            }
            ScoreText = $"Счет: {_board.Score}";
            OnPropertyChanged(nameof(GridSize));
        }

        // В: Поиск максимальной плитки на доске для записи рекорда
        public int GetMaxTile()
        {
            if (_board == null) return 0;
            int max = 0;
            for (int r = 0; r < _board.Size; r++)
                for (int c = 0; c < _board.Size; c++)
                    if (_board.Cells[r, c] > max) max = _board.Cells[r, c];
            return max;
        }

        public int GetMovesCount() => _board?.MovesCount ?? 0;        // В: Возвращает число ходов
        public int GetScore() => _board?.Score ?? 0;                  // В: Возвращает текущий счёт
        public string SerializeBoard() => _board?.Serialize() ?? "";  // В: Возвращает строку состояния поля

        // В: Загрузка сохранённой партии в игровую доску и обновление экрана
        public void LoadGame(string state, int score, int moves, int gridSize, int target)
        {
            _board = new GameBoard(gridSize, target);
            _board.Deserialize(state);
            _board.SetScoreAndMoves(score, moves);
            _lastScore = score;
            UpdateView();
        }

        // Н: Палитра цветов плиток по их числовому номиналу
        private string GetColor(int value)
        {
            return value switch
            {
                2 => "#EEE4DA",
                4 => "#EDE0C8",
                8 => "#F2B179",
                16 => "#F59563",
                32 => "#F67C5F",
                64 => "#F65E3B",
                128 => "#EDCF72",
                256 => "#EDCC61",
                512 => "#EDC850",
                1024 => "#EDC53F",
                2048 => "#EDC22E",
                _ => "#CDC1B4"
            };
        }

        // Н: Реализация INotifyPropertyChanged для автоматического обновления UI
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}