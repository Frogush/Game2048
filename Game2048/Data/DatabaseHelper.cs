using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using System.Windows;
using System.Linq;

namespace Game2048.Data
{
    // С: Модель записи результата для таблицы лидеров
    public class GameRecord
    {
        public string PlayerName { get; set; } = string.Empty;
        public int MaxTile { get; set; }
        public int MovesCount { get; set; }
        public int Score { get; set; }
        public string ElapsedTime { get; set; } = string.Empty;
        public string GameDate { get; set; } = string.Empty;
    }

    // С: Модель записи статистики и места игрока для экрана Профиля
    public class PlayerRecord
    {
        public string Difficulty { get; set; } = string.Empty;
        public int MaxTile { get; set; }
        public int Place { get; set; }
    }

    // С: Класс для всей работы с локальной базой данных SQLite
    public static class DatabaseHelper
    {
        private static string dbPath = "GameDatabase.sqlite";
        private static string connectionString = $"Data Source={dbPath}";

        // С: Инициализация БД: создание таблиц, авто-миграция старых версий и генерация ботов
        public static void Initialize()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();

                    // С: Создаём таблицы рекордов (Results) и текущих сохранений (SavedGames)
                    var command = connection.CreateCommand();
                    command.CommandText = @"
                        CREATE TABLE IF NOT EXISTS Results (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            PlayerName TEXT NOT NULL,
                            MaxTile INTEGER NOT NULL,
                            MovesCount INTEGER NOT NULL,
                            Difficulty TEXT NOT NULL,
                            GridSize INTEGER NOT NULL,
                            GameDate TEXT NOT NULL
                        );
                        CREATE TABLE IF NOT EXISTS SavedGames (
                            PlayerName TEXT PRIMARY KEY,
                            BoardState TEXT NOT NULL,
                            Score INTEGER NOT NULL,
                            Moves INTEGER NOT NULL,
                            GridSize INTEGER NOT NULL,
                            Target INTEGER NOT NULL,
                            Difficulty TEXT NOT NULL
                        );";
                    command.ExecuteNonQuery();

                    // С: Авто-миграция — проверяем через PRAGMA наличие колонок Score и ElapsedTime
                    var checkColumnsCmd = connection.CreateCommand();
                    checkColumnsCmd.CommandText = "PRAGMA table_info(Results);";
                    bool hasScore = false, hasElapsedTime = false;
                    using (var reader = checkColumnsCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string colName = reader.GetString(1);
                            if (colName == "Score") hasScore = true;
                            if (colName == "ElapsedTime") hasElapsedTime = true;
                        }
                    }

                    // С: Если база от старой версии — добавляем недостающие столбцы через ALTER TABLE
                    if (!hasScore)
                    {
                        var alterCmd = connection.CreateCommand();
                        alterCmd.CommandText = "ALTER TABLE Results ADD COLUMN Score INTEGER DEFAULT 0;";
                        alterCmd.ExecuteNonQuery();
                    }
                    if (!hasElapsedTime)
                    {
                        var alterCmd = connection.CreateCommand();
                        alterCmd.CommandText = "ALTER TABLE Results ADD COLUMN ElapsedTime TEXT DEFAULT '00:00';";
                        alterCmd.ExecuteNonQuery();
                    }

                    // С: Если таблица результатов пустая — заполняем её стартовыми ботами
                    var countCmd = connection.CreateCommand();
                    countCmd.CommandText = "SELECT COUNT(*) FROM Results";
                    long count = (long)countCmd.ExecuteScalar();

                    if (count == 0)
                    {
                        SeedFakeData(connection);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации БД: {ex.Message}");
            }
        }

        // С: Заполнение пустой БД результатами 11 виртуальных игроков по всем 4 режимам
        private static void SeedFakeData(SqliteConnection connection)
        {
            var fakePlayers = new List<(string Name, int MaxTile4, string Time4, int MaxTile5, string Time5, int MaxTile6, string Time6, int ScoreEndless)>
            {
                ("PixelMaster", 2048, "05:12", 4096, "08:45", 8192, "12:30", 85000),
                ("RetroKing", 2048, "06:30", 4096, "09:10", 4096, "10:15", 72000),
                ("NeonRider", 1024, "04:15", 2048, "06:20", 4096, "08:50", 65000),
                ("ByteBlaster", 2048, "07:45", 2048, "05:55", 8192, "15:40", 92000),
                ("ArcadeWizard", 4096, "12:20", 4096, "14:10", 4096, "11:20", 78000),
                ("GhostGamer", 1024, "05:00", 1024, "04:30", 2048, "07:15", 45000),
                ("CoinDropper", 512, "03:10", 1024, "05:45", 1024, "06:00", 32000),
                ("8BitHero", 2048, "08:00", 2048, "07:30", 4096, "09:45", 58000),
                ("SynthWave", 4096, "10:15", 8192, "18:20", 8192, "20:10", 110000),
                ("CrtLover", 1024, "06:40", 2048, "08:15", 2048, "07:50", 49000),
                ("JoystickJunkie", 2048, "09:30", 1024, "06:10", 4096, "13:05", 61000)
            };

            string date = DateTime.Now.AddDays(-5).ToString("dd.MM.yyyy HH:mm");

            foreach (var p in fakePlayers)
            {
                InsertSeed(connection, p.Name, p.MaxTile4, p.Time4, 4, p.MaxTile4 * 10, date);
                InsertSeed(connection, p.Name, p.MaxTile5, p.Time5, 5, p.MaxTile5 * 10, date);
                InsertSeed(connection, p.Name, p.MaxTile6, p.Time6, 6, p.MaxTile6 * 10, date);
                InsertSeed(connection, p.Name, p.MaxTile4, p.Time4, 4, p.ScoreEndless, date, "Бесконечный");
            }
        }

        // С: Вспомогательный параметризованный метод вставки записи бота
        private static void InsertSeed(SqliteConnection conn, string name, int maxTile, string time, int grid, int score, string date, string diffName = null)
        {
            diffName ??= $"{grid}x{grid}";
            var cmd = conn.CreateCommand();
            cmd.CommandText = "INSERT INTO Results (PlayerName, MaxTile, MovesCount, Score, ElapsedTime, Difficulty, GridSize, GameDate) VALUES (@Name, @Tile, 0, @Score, @Time, @Diff, @Grid, @Date)";
            cmd.Parameters.AddWithValue("@Name", name);
            cmd.Parameters.AddWithValue("@Tile", maxTile);
            cmd.Parameters.AddWithValue("@Score", score);
            cmd.Parameters.AddWithValue("@Time", time);
            cmd.Parameters.AddWithValue("@Diff", diffName);
            cmd.Parameters.AddWithValue("@Grid", grid);
            cmd.Parameters.AddWithValue("@Date", date);
            cmd.ExecuteNonQuery();
        }

        // С: При смене никнейма обновляем имя игрока в обеих таблицах БД
        public static void UpdatePlayerName(string oldName, string newName)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var cmd = connection.CreateCommand();
                    cmd.CommandText = "UPDATE Results SET PlayerName = @New WHERE PlayerName = @Old; UPDATE SavedGames SET PlayerName = @New WHERE PlayerName = @Old;";
                    cmd.Parameters.AddWithValue("@New", newName);
                    cmd.Parameters.AddWithValue("@Old", oldName);
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }
        }

        // С: Сохранение результата партии (обновляет рекорд только если новый результат лучше)
        public static void SaveResult(string playerName, int maxTile, int movesCount, int score, TimeSpan elapsed, string difficulty, int gridSize)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var checkCmd = connection.CreateCommand();
                    checkCmd.CommandText = "SELECT Id, MaxTile, Score FROM Results WHERE PlayerName = @Name AND Difficulty = @Diff";
                    checkCmd.Parameters.AddWithValue("@Name", playerName);
                    checkCmd.Parameters.AddWithValue("@Diff", difficulty);

                    long existingId = -1;
                    int existingMaxTile = 0;
                    int existingScore = 0;

                    using (var reader = checkCmd.ExecuteReader())
                    {
                        if (reader.Read()) { existingId = reader.GetInt64(0); existingMaxTile = reader.GetInt32(1); existingScore = reader.GetInt32(2); }
                    }

                    string timeStr = elapsed.ToString(@"mm\:ss");
                    string dateStr = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

                    // С: В бесконечном режиме сравниваем по очкам, в остальных — по максимальной плитке
                    bool isBetter = difficulty == "Бесконечный" ? (score > existingScore) : (maxTile > existingMaxTile);

                    if (existingId != -1 && isBetter)
                    {
                        var updateCmd = connection.CreateCommand();
                        updateCmd.CommandText = "UPDATE Results SET MaxTile = @Tile, MovesCount = @Moves, Score = @Score, ElapsedTime = @Time, GameDate = @Date WHERE Id = @Id";
                        updateCmd.Parameters.AddWithValue("@Tile", maxTile);
                        updateCmd.Parameters.AddWithValue("@Moves", movesCount);
                        updateCmd.Parameters.AddWithValue("@Score", score);
                        updateCmd.Parameters.AddWithValue("@Time", timeStr);
                        updateCmd.Parameters.AddWithValue("@Date", dateStr);
                        updateCmd.Parameters.AddWithValue("@Id", existingId);
                        updateCmd.ExecuteNonQuery();
                    }
                    else if (existingId == -1)
                    {
                        var insertCmd = connection.CreateCommand();
                        insertCmd.CommandText = "INSERT INTO Results (PlayerName, MaxTile, MovesCount, Score, ElapsedTime, Difficulty, GridSize, GameDate) VALUES (@Name, @Tile, @Moves, @Score, @Time, @Diff, @Grid, @Date)";
                        insertCmd.Parameters.AddWithValue("@Name", playerName);
                        insertCmd.Parameters.AddWithValue("@Tile", maxTile);
                        insertCmd.Parameters.AddWithValue("@Moves", movesCount);
                        insertCmd.Parameters.AddWithValue("@Score", score);
                        insertCmd.Parameters.AddWithValue("@Time", timeStr);
                        insertCmd.Parameters.AddWithValue("@Diff", difficulty);
                        insertCmd.Parameters.AddWithValue("@Grid", gridSize);
                        insertCmd.Parameters.AddWithValue("@Date", dateStr);
                        insertCmd.ExecuteNonQuery();
                    }
                }
            }
            catch { }
        }

        // С: Выгрузка отсортированного списка лидеров для выбранного режима
        public static List<GameRecord> GetLeaderboard(string difficulty)
        {
            var records = new List<GameRecord>();
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = connection.CreateCommand();

                    // С: В бесконечном режиме сортируем по очкам, в обычных — по макс. плитке и минимальному времени
                    string orderBy = difficulty == "Бесконечный"
                        ? "ORDER BY Score DESC, MaxTile DESC"
                        : "ORDER BY MaxTile DESC, ElapsedTime ASC";

                    command.CommandText = $"SELECT PlayerName, MaxTile, MovesCount, Score, ElapsedTime, GameDate FROM Results WHERE Difficulty = @Diff {orderBy}";
                    command.Parameters.AddWithValue("@Diff", difficulty);

                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            records.Add(new GameRecord
                            {
                                PlayerName = reader.GetString(0),
                                MaxTile = reader.GetInt32(1),
                                MovesCount = reader.GetInt32(2),
                                Score = reader.GetInt32(3),
                                ElapsedTime = reader.GetString(4),
                                GameDate = reader.GetString(5)
                            });
                        }
                    }
                }
            }
            catch { }
            return records;
        }

        // С: Расчёт личных рекордов и места игрока в общем рейтинге для экрана Профиля
        public static List<PlayerRecord> GetPlayerStats(string playerName)
        {
            var stats = new List<PlayerRecord>();
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();

                    var cmd = connection.CreateCommand();
                    cmd.CommandText = "SELECT DISTINCT Difficulty FROM Results";
                    var difficulties = new List<string>();
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read()) difficulties.Add(reader.GetString(0));
                    }

                    foreach (var diff in difficulties)
                    {
                        var leaderboard = GetLeaderboard(diff);
                        var playerEntry = leaderboard.FirstOrDefault(r => r.PlayerName == playerName);

                        if (playerEntry != null)
                        {
                            // С: Место игрока = его индекс в отсортированном списке + 1
                            int place = leaderboard.IndexOf(playerEntry) + 1;

                            stats.Add(new PlayerRecord
                            {
                                Difficulty = diff,
                                MaxTile = playerEntry.MaxTile,
                                Place = place
                            });
                        }
                    }
                }
            }
            catch { }
            return stats;
        }

        // С: Сохранение текущей незавершённой партии игрока (INSERT OR REPLACE перезаписывает старую)
        public static void SaveGameState(string playerName, string boardState, int score, int moves, int gridSize, int target, string difficulty)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var cmd = connection.CreateCommand();
                    cmd.CommandText = @"INSERT OR REPLACE INTO SavedGames (PlayerName, BoardState, Score, Moves, GridSize, Target, Difficulty) 
                                        VALUES (@Name, @State, @Score, @Moves, @Grid, @Target, @Diff)";
                    cmd.Parameters.AddWithValue("@Name", playerName);
                    cmd.Parameters.AddWithValue("@State", boardState);
                    cmd.Parameters.AddWithValue("@Score", score);
                    cmd.Parameters.AddWithValue("@Moves", moves);
                    cmd.Parameters.AddWithValue("@Grid", gridSize);
                    cmd.Parameters.AddWithValue("@Target", target);
                    cmd.Parameters.AddWithValue("@Diff", difficulty);
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }
        }

        // С: Загрузка сохранённой партии с проверкой на битые/пустые сохранения (фикс 0x0)
        public static (string state, int score, int moves, int gridSize, int target, string diff)? LoadGameState(string playerName)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var cmd = connection.CreateCommand();
                    cmd.CommandText = "SELECT BoardState, Score, Moves, GridSize, Target, Difficulty FROM SavedGames WHERE PlayerName = @Name";
                    cmd.Parameters.AddWithValue("@Name", playerName);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string state = reader.GetString(0);
                            int gridSize = reader.GetInt32(3);

                            if (string.IsNullOrEmpty(state) || gridSize == 0) return null;

                            return (state, reader.GetInt32(1), reader.GetInt32(2), gridSize, reader.GetInt32(4), reader.GetString(5));
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        // С: Удаление сохранения при старте новой партии или рестарте
        public static void DeleteGameState(string playerName)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var cmd = connection.CreateCommand();
                    cmd.CommandText = "DELETE FROM SavedGames WHERE PlayerName = @Name";
                    cmd.Parameters.AddWithValue("@Name", playerName);
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }
        }
    }
}