using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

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
        public ObservableCollection<TileViewModel> Cells { get; set; } = new();
        public int GridSize { get; private set; } = 4;

        private string _scoreText = "Счет: 0";
        public string ScoreText
        {
            get => _scoreText;
            set { _scoreText = value; OnPropertyChanged(); }
        }

        public MainViewModel()
        {
            for (int i = 0; i < 16; i++)
            {
                Cells.Add(new TileViewModel
                {
                    Value = 0,
                    BackgroundColor = GetColor(0),
                    TextColor = "#776E65"
                });
            }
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