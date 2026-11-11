using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Game2048.Data;
using Game2048.GameLogic;

namespace Game2048
{
    public partial class MainWindow : Window
    {
        private MainViewModel _viewModel;

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            DataContext = _viewModel;
            DatabaseHelper.Initialize();
            SoundManager.Initialize();

            _viewModel.GameEnded += (isWin) =>
            {
                TxtGameOverTitle.Text = isWin ? "Вы победили!" : "Игра окончена!";
                GameOverlay.Visibility = Visibility.Visible;

                if (isWin) SoundManager.PlayWin();
                else SoundManager.PlayLose();
            };
        }

        private void BtnPlay_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            MainMenuGrid.Visibility = Visibility.Collapsed;
            GameGrid.Visibility = Visibility.Visible;
            GameOverlay.Visibility = Visibility.Collapsed;
            _viewModel.StartNewGame(4, 2048);
            this.Focus();
        }

        private void BtnRestartLevel_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            GameMenuPopup.IsOpen = false;
            GameOverlay.Visibility = Visibility.Collapsed;
            _viewModel.StartNewGame(4, 2048);
            this.Focus();
        }

        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            var result = MessageBox.Show("Вы уверены, что хотите выйти из игры?", "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes) Application.Current.Shutdown();
        }

        private void BtnBackToMainMenu_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            GameMenuPopup.IsOpen = false;
            GameGrid.Visibility = Visibility.Collapsed;
            RatingGrid.Visibility = Visibility.Collapsed;
            MainMenuGrid.Visibility = Visibility.Visible;
        }

        private void BtnMenuToggle_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            GameMenuPopup.IsOpen = true;
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (GameGrid.Visibility != Visibility.Visible || GameOverlay.Visibility == Visibility.Visible) return;

            Direction? dir = e.Key switch
            {
                Key.Left => Direction.Left,
                Key.Right => Direction.Right,
                Key.Up => Direction.Up,
                Key.Down => Direction.Down,
                _ => null
            };

            if (dir.HasValue)
            {
                _viewModel.Move(dir.Value);

                var transform = new ScaleTransform(1, 1, GameBoardBorder.ActualWidth / 2, GameBoardBorder.ActualHeight / 2);
                GameBoardBorder.RenderTransform = transform;
                var anim = new DoubleAnimation { From = 0.99, To = 1.0, Duration = TimeSpan.FromMilliseconds(80), EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
                transform.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                transform.BeginAnimation(ScaleTransform.ScaleYProperty, anim);
            }
        }

        private void BtnRating_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            MainMenuGrid.Visibility = Visibility.Collapsed;
            RatingGrid.Visibility = Visibility.Visible;
            ListRating.ItemsSource = null;
            ListRating.ItemsSource = DatabaseHelper.GetLeaderboard("4x4");
        }
    }
}