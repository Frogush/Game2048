using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Game2048.Data;
using Game2048.GameLogic;
using System.Windows.Data;

namespace Game2048
{
    public partial class MainWindow : Window
    {
        public int SelectedDifficulty { get; private set; } = 4; // С: Выбранная сложность (0 = бесконечный)
        private string _currentPlayerName = "Игрок";             // С: Текущий авторизованный игрок
        private MainViewModel _viewModel;                        // В/Н: Основная ViewModel окна
        private bool _isGameActive = false;                      // В: Флаг активной игровой сессии
        private DateTime _gameStartTime;                         // В: Время начала партии для подсчёта длительности

        public MainWindow()
        {
            InitializeComponent();
            _viewModel = new MainViewModel();
            DataContext = _viewModel;
            DatabaseHelper.Initialize(); // С: Инициализация базы SQLite при старте
            SoundManager.Initialize();   // Н: Предзагрузка звуков при старте

            // В/Н/С: Подписка на событие окончания игры (показ экрана, звук, сохранение результата)
            _viewModel.GameEnded += (isWin) =>
            {
                TxtGameOverTitle.Text = isWin ? "Вы победили!" : "Игра окончена!";
                GameOverlay.Visibility = Visibility.Visible;

                if (isWin) SoundManager.PlayWin();
                else SoundManager.PlayLose();

                SaveCurrentResult();
            };
        }

        // С: Вход в игру по нажатию Enter в поле никнейма
        private void TxtNickname_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) BtnLogin_Click(sender, e);
        }

        // С: Авторизация игрока и проверка наличия сохранённой партии для кнопки "Продолжить"
        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            _currentPlayerName = string.IsNullOrWhiteSpace(TxtNickname.Text) ? "Игрок" : TxtNickname.Text.Trim();
            TxtProfileName.Text = _currentPlayerName;
            TxtEditNickname.Text = _currentPlayerName;
            LoginGrid.Visibility = Visibility.Collapsed;
            MainMenuGrid.Visibility = Visibility.Visible;

            var savedGame = DatabaseHelper.LoadGameState(_currentPlayerName);
            BtnContinueGame.Visibility = savedGame != null ? Visibility.Visible : Visibility.Collapsed;
        }

        // С: Выход к экрану авторизации для смены пользователя
        private void BtnChangeUser_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            _currentPlayerName = "Игрок";
            TxtNickname.Text = "";
            MainMenuGrid.Visibility = Visibility.Collapsed;
            LoginGrid.Visibility = Visibility.Visible;
        }

        // С: Открытие экрана Профиля и загрузка статистики/места игрока
        private void BtnOpenProfile_Click(object sender, MouseButtonEventArgs e)
        {
            SoundManager.PlayClick();
            MainMenuGrid.Visibility = Visibility.Collapsed;
            ProfileGrid.Visibility = Visibility.Visible;
            TxtEditNickname.Text = _currentPlayerName;
            BtnSaveNickname.IsEnabled = false;

            ListMyStats.ItemsSource = null;
            ListMyStats.ItemsSource = DatabaseHelper.GetPlayerStats(_currentPlayerName);
        }

        // Н: Активация кнопки "Обновить" только если новый ник не пустой и отличается от старого
        private void TxtEditNickname_TextChanged(object sender, TextChangedEventArgs e)
        {
            BtnSaveNickname.IsEnabled = !string.IsNullOrWhiteSpace(TxtEditNickname.Text) && TxtEditNickname.Text.Trim() != _currentPlayerName;
        }

        // С/Н: Смена никнейма в БД и анимация уведомления "Никнейм успешно обновлен!"
        private void BtnSaveNickname_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            string newName = TxtEditNickname.Text.Trim();
            if (string.IsNullOrWhiteSpace(newName) || newName == _currentPlayerName) return;

            DatabaseHelper.UpdatePlayerName(_currentPlayerName, newName); // С: Обновляем имя в SQLite

            _currentPlayerName = newName;
            TxtProfileName.Text = _currentPlayerName;
            BtnSaveNickname.IsEnabled = false;

            // Н: Показываем зелёный статус и плавно скрываем через 2.5 секунды
            TxtSaveStatus.Opacity = 1;
            var fadeOut = new DoubleAnimation { From = 1, To = 0, BeginTime = TimeSpan.FromSeconds(2.5), Duration = TimeSpan.FromMilliseconds(500) };
            TxtSaveStatus.BeginAnimation(OpacityProperty, fadeOut);

            ListMyStats.ItemsSource = null;
            ListMyStats.ItemsSource = DatabaseHelper.GetPlayerStats(_currentPlayerName);
        }

        // Н: Переход в панель выбора сложности
        private void BtnPlay_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            StartMenuPanel.Visibility = Visibility.Collapsed;
            DifficultyPanel.Visibility = Visibility.Visible;
        }

        // Н: Выход из приложения с подтверждением
        private void BtnExit_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            var result = MessageBox.Show("Вы уверены, что хотите выйти из игры?", "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes) Application.Current.Shutdown();
        }

        // С: Выбор уровня сложности и обновление подсказки цели
        private void BtnDiffHard_Click(object sender, RoutedEventArgs e) { SoundManager.PlayClick(); SelectedDifficulty = 4; HighlightDifficulty(BtnDiffHard); TxtTargetGoal.Text = "Цель: собрать 2048"; }
        private void BtnDiffExpert_Click(object sender, RoutedEventArgs e) { SoundManager.PlayClick(); SelectedDifficulty = 5; HighlightDifficulty(BtnDiffExpert); TxtTargetGoal.Text = "Цель: собрать 4096"; }
        private void BtnDiffMaster_Click(object sender, RoutedEventArgs e) { SoundManager.PlayClick(); SelectedDifficulty = 6; HighlightDifficulty(BtnDiffMaster); TxtTargetGoal.Text = "Цель: собрать 8192"; }
        private void BtnDiffEndless_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            SelectedDifficulty = 0;
            HighlightDifficulty(BtnDiffEndless);
            TxtTargetGoal.Text = "Цель: нет предела (4x4)";
        }

        // С/Н: Визуальная подсветка выбранной кнопки сложности
        private void HighlightDifficulty(Button selectedButton)
        {
            BtnDiffHard.Style = (Style)FindResource("SecondaryButtonStyle");
            BtnDiffExpert.Style = (Style)FindResource("SecondaryButtonStyle");
            BtnDiffMaster.Style = (Style)FindResource("SecondaryButtonStyle");
            BtnDiffEndless.Style = (Style)FindResource("SecondaryButtonStyle");
            selectedButton.Style = (Style)FindResource("PrimaryButtonStyle");
        }

        // С/В: Запуск новой игры (жёстко фиксирует 4x4 для бесконечного режима и удаляет старое сохранение)
        private void BtnStartGame_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            MainMenuGrid.Visibility = Visibility.Collapsed;
            GameGrid.Visibility = Visibility.Visible;
            GameOverlay.Visibility = Visibility.Collapsed;

            int target = SelectedDifficulty switch { 4 => 2048, 5 => 4096, 6 => 8192, _ => 999999 };
            int size = SelectedDifficulty == 0 ? 4 : SelectedDifficulty;

            string diffName = SelectedDifficulty == 0 ? "Бесконечный" : $"{SelectedDifficulty}x{SelectedDifficulty}";
            DatabaseHelper.DeleteGameState(_currentPlayerName);

            _viewModel.StartNewGame(size, target);
            TxtGameModeTitle.Text = SelectedDifficulty == 0 ? "Бесконечный (4x4)" : $"2048 ({SelectedDifficulty}x{SelectedDifficulty})";

            _gameStartTime = DateTime.Now;
            _isGameActive = true;
            this.Focus();
        }

        // С/В: Восстановление незавершённой партии из таблицы SavedGames
        private void BtnContinueGame_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            var saved = DatabaseHelper.LoadGameState(_currentPlayerName);
            if (saved != null)
            {
                MainMenuGrid.Visibility = Visibility.Collapsed;
                GameGrid.Visibility = Visibility.Visible;
                GameOverlay.Visibility = Visibility.Collapsed;

                _viewModel.LoadGame(saved.Value.state, saved.Value.score, saved.Value.moves, saved.Value.gridSize, saved.Value.target);
                TxtGameModeTitle.Text = saved.Value.diff == "Бесконечный" ? "Бесконечный (4x4)" : $"2048 ({saved.Value.gridSize}x{saved.Value.gridSize})";

                SelectedDifficulty = saved.Value.diff == "Бесконечный" ? 0 : saved.Value.gridSize;

                _gameStartTime = DateTime.Now;
                _isGameActive = true;
                this.Focus();
            }
        }

        // В: Начало новой игры из меню паузы с сохранением текущего результата
        private void BtnNewGame_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            GameMenuPopup.IsOpen = false;
            GameOverlay.Visibility = Visibility.Collapsed;
            SaveCurrentResult();

            int target = SelectedDifficulty switch { 4 => 2048, 5 => 4096, 6 => 8192, _ => 999999 };
            int size = SelectedDifficulty == 0 ? 4 : SelectedDifficulty;
            DatabaseHelper.DeleteGameState(_currentPlayerName);

            _viewModel.StartNewGame(size, target);
            _gameStartTime = DateTime.Now;
            _isGameActive = true;
            this.Focus();
        }

        // В: Рестарт текущего уровня (из меню паузы или с экрана GameOver)
        private void BtnRestartLevel_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            GameMenuPopup.IsOpen = false;
            GameOverlay.Visibility = Visibility.Collapsed;
            SaveCurrentResult();

            int target = SelectedDifficulty switch { 4 => 2048, 5 => 4096, 6 => 8192, _ => 999999 };
            int size = SelectedDifficulty == 0 ? 4 : SelectedDifficulty;
            DatabaseHelper.DeleteGameState(_currentPlayerName);

            _viewModel.StartNewGame(size, target);
            _gameStartTime = DateTime.Now;
            _isGameActive = true;
            this.Focus();
        }

        // С/Н: Возврат в главное меню с автосохранением текущей доски и обновлением кнопки "Продолжить"
        private void BtnBackToMainMenu_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            GameMenuPopup.IsOpen = false;

            if (GameGrid.Visibility == Visibility.Visible && _isGameActive)
            {
                string diffName = SelectedDifficulty == 0 ? "Бесконечный" : $"{SelectedDifficulty}x{SelectedDifficulty}";
                int size = SelectedDifficulty == 0 ? 4 : SelectedDifficulty;
                int target = SelectedDifficulty switch { 4 => 2048, 5 => 4096, 6 => 8192, _ => 999999 };

                DatabaseHelper.SaveGameState(_currentPlayerName, _viewModel.SerializeBoard(), _viewModel.GetScore(), _viewModel.GetMovesCount(), size, target, diffName);
                SaveCurrentResult();
            }

            GameGrid.Visibility = Visibility.Collapsed;
            ProfileGrid.Visibility = Visibility.Collapsed;
            RatingGrid.Visibility = Visibility.Collapsed;
            MainMenuGrid.Visibility = Visibility.Visible;
            StartMenuPanel.Visibility = Visibility.Visible;
            DifficultyPanel.Visibility = Visibility.Collapsed;

            BtnContinueGame.Visibility = DatabaseHelper.LoadGameState(_currentPlayerName) != null ? Visibility.Visible : Visibility.Collapsed;
        }

        // Н: Открытие всплывающего меню паузы
        private void BtnMenuToggle_Click(object sender, RoutedEventArgs e) { SoundManager.PlayClick(); GameMenuPopup.IsOpen = true; }

        // В/Н: Обработка стрелок клавиатуры и анимация лёгкого сжатия доски при ходе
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
                bool isGameEnded = _viewModel.Move(dir.Value); // В: Двигаем плитки

                // Н: Анимация пульсации масштаба игрового поля (0.99 -> 1.0)
                var transform = new ScaleTransform(1, 1, GameBoardBorder.ActualWidth / 2, GameBoardBorder.ActualHeight / 2);
                GameBoardBorder.RenderTransform = transform;
                var anim = new DoubleAnimation { From = 0.99, To = 1.0, Duration = TimeSpan.FromMilliseconds(80), EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
                transform.BeginAnimation(ScaleTransform.ScaleXProperty, anim);
                transform.BeginAnimation(ScaleTransform.ScaleYProperty, anim);

                if (isGameEnded) _isGameActive = false;
            }
        }

        // В/С: Подсчёт затраченного времени и запись результата текущей партии в БД
        private void SaveCurrentResult()
        {
            if (!_isGameActive) return;
            try
            {
                string diffName = SelectedDifficulty == 0 ? "Бесконечный" : $"{SelectedDifficulty}x{SelectedDifficulty}";
                int maxTile = _viewModel.GetMaxTile();
                int moves = _viewModel.GetMovesCount();
                int score = _viewModel.GetScore();
                int gridSize = SelectedDifficulty == 0 ? 4 : SelectedDifficulty;
                TimeSpan elapsed = DateTime.Now - _gameStartTime;

                DatabaseHelper.SaveResult(_currentPlayerName, maxTile, moves, score, elapsed, diffName, gridSize);
                _isGameActive = false;
            }
            catch { }
        }

        // С: Переход в окно таблицы лидеров
        private void BtnRating_Click(object sender, RoutedEventArgs e)
        {
            SoundManager.PlayClick();
            MainMenuGrid.Visibility = Visibility.Collapsed;
            RatingGrid.Visibility = Visibility.Visible;
            LoadRating("4x4", false);
        }

        // С: Переключение вкладок сложности в рейтинге
        private void BtnTabHard_Click(object sender, RoutedEventArgs e) => LoadRating("4x4", false);
        private void BtnTabExpert_Click(object sender, RoutedEventArgs e) => LoadRating("5x5", false);
        private void BtnTabMaster_Click(object sender, RoutedEventArgs e) => LoadRating("6x6", false);
        private void BtnTabEndless_Click(object sender, RoutedEventArgs e) => LoadRating("Бесконечный", true);

        // С: Загрузка рейтинга и динамическая смена столбца "Время / Очки"
        private void LoadRating(string diff, bool isEndless)
        {
            SoundManager.PlayClick();

            if (isEndless)
            {
                ColScoreOrTime.Header = "Очки";
                ColScoreOrTime.Binding = new Binding("Score");
                ColScoreOrTime.SortMemberPath = "Score";
            }
            else
            {
                ColScoreOrTime.Header = "Время";
                ColScoreOrTime.Binding = new Binding("ElapsedTime");
                ColScoreOrTime.SortMemberPath = "ElapsedTime";
            }

            ListRating.ItemsSource = null;
            ListRating.ItemsSource = DatabaseHelper.GetLeaderboard(diff);
        }

        // Н: Обработчик кастомной сортировки при клике на заголовки таблицы
        private void ListRating_Sorting(object sender, DataGridSortingEventArgs e)
        {
            e.Handled = false;
        }
    }
}