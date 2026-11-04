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

        public MainViewModel() { StartNewGame(4, 2048); }

        public void StartNewGame(int size, int target)
        {
            _board = new GameBoard(size, target);
            UpdateView();
        }

        public bool Move(Direction dir)
        {
            if (_board == null) return false;
            bool moved = _board.Move(dir);
            if (moved) UpdateView();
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