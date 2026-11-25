using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Game2048.GameLogic;

namespace Game2048
{
    public class TileViewModel
    {
        public int Value { get; set; }
        public string BackgroundColor { get; set; } = string.Empty;
        public string TextColor { get; set; } = string.Empty;
    }

    public class MainViewModel : INotifyPropertyChanged
    {
        private GameBoard? _board;
        public ObservableCollection<TileViewModel> Cells { get; set; } = new();
        public int GridSize => _board?.Size ?? 4;

        private string _scoreText = string.Empty;
        public string ScoreText
        {
            get => _scoreText;
            set { _scoreText = value; OnPropertyChanged(); }
        }

        private string _scorePopupText = string.Empty;
        public string ScorePopupText
        {
            get => _scorePopupText;
            set { _scorePopupText = value; OnPropertyChanged(); }
        }

        private bool _isScorePopupVisible;
        public bool IsScorePopupVisible
        {
            get => _isScorePopupVisible;
            set { _isScorePopupVisible = value; OnPropertyChanged(); }
        }

        private int _lastScore;
        public event Action<bool>? GameEnded;

        public MainViewModel() { StartNewGame(4, 2048); }

        public void StartNewGame(int size, int target)
        {
            _board = new GameBoard(size, target);
            _lastScore = 0;
            UpdateView();
        }

        public bool Move(Direction dir)
        {
            if (_board == null || _board.IsGameOver || _board.IsWin) return true;

            int scoreBefore = _board.Score;
            bool moved = _board.Move(dir);

            if (moved)
            {
                int gained = _board.Score - scoreBefore;

                if (gained > 0)
                {
                    SoundManager.PlayMerge();
                    ScorePopupText = $"+{gained}";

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
                    SoundManager.PlayMove();
                }

                _lastScore = _board.Score;
                UpdateView();

                if (_board.IsWin || _board.IsGameOver)
                {
                    GameEnded?.Invoke(_board.IsWin);
                    return true;
                }
            }
            return false;
        }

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

        public int GetMaxTile()
        {
            if (_board == null) return 0;
            int max = 0;
            for (int r = 0; r < _board.Size; r++)
                for (int c = 0; c < _board.Size; c++)
                    if (_board.Cells[r, c] > max) max = _board.Cells[r, c];
            return max;
        }

        public int GetMovesCount() => _board?.MovesCount ?? 0;
        public int GetScore() => _board?.Score ?? 0;
        public string SerializeBoard() => _board?.Serialize() ?? "";

        public void LoadGame(string state, int score, int moves, int gridSize, int target)
        {
            _board = new GameBoard(gridSize, target);
            _board.Deserialize(state);
            _board.SetScoreAndMoves(score, moves);
            _lastScore = score;
            UpdateView();
        }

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

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}