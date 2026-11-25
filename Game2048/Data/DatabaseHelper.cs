using System;
using System.Collections.Generic;
using System.Windows;
using Microsoft.Data.Sqlite;

namespace Game2048.Data
{
    public class GameRecord
    {
        public string PlayerName { get; set; } = string.Empty;
        public int MaxTile { get; set; }
        public int MovesCount { get; set; }
        public int Score { get; set; }
        public string ElapsedTime { get; set; } = string.Empty;
        public string GameDate { get; set; } = string.Empty;
    }

    public class PlayerRecord
    {
        public string Difficulty { get; set; } = string.Empty;
        public int MaxTile { get; set; }
        public int Place { get; set; }
    }

    public static class DatabaseHelper
    {
        private static string dbPath = "GameDatabase.sqlite";
        private static string connectionString = $"Data Source={dbPath}";

        public static void Initialize()
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = connection.CreateCommand();
                    command.CommandText = @"
                        CREATE TABLE IF NOT EXISTS Results (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            PlayerName TEXT NOT NULL,
                            MaxTile INTEGER NOT NULL,
                            MovesCount INTEGER NOT NULL,
                            Score INTEGER DEFAULT 0,
                            ElapsedTime TEXT DEFAULT '00:00',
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
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации БД: {ex.Message}");
            }
        }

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
                        if (reader.Read())
                        {
                            existingId = reader.GetInt64(0);
                            existingMaxTile = reader.GetInt32(1);
                            existingScore = reader.GetInt32(2);
                        }
                    }

                    string timeStr = elapsed.ToString(@"mm\:ss");
                    string dateStr = DateTime.Now.ToString("dd.MM.yyyy HH:mm");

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

        public static List<GameRecord> GetLeaderboard(string difficulty)
        {
            var records = new List<GameRecord>();
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var command = connection.CreateCommand();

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

        public static List<PlayerRecord> GetPlayerStats(string playerName)
        {
            var stats = new List<PlayerRecord>();
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var cmd = connection.CreateCommand();
                    cmd.CommandText = "SELECT Difficulty, MaxTile FROM Results WHERE PlayerName = @Name";
                    cmd.Parameters.AddWithValue("@Name", playerName);
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            stats.Add(new PlayerRecord
                            {
                                Difficulty = reader.GetString(0),
                                MaxTile = reader.GetInt32(1),
                                Place = 1
                            });
                        }
                    }
                }
            }
            catch { }
            return stats;
        }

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
                            return (reader.GetString(0), reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4), reader.GetString(5));
                        }
                    }
                }
            }
            catch { }
            return null;
        }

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