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

        public static void SaveResult(string playerName, int maxTile, int movesCount, int score, TimeSpan elapsed, string difficulty, int gridSize)
        {
            try
            {
                using (var connection = new SqliteConnection(connectionString))
                {
                    connection.Open();
                    var insertCmd = connection.CreateCommand();
                    insertCmd.CommandText = "INSERT INTO Results (PlayerName, MaxTile, MovesCount, Score, ElapsedTime, Difficulty, GridSize, GameDate) VALUES (@Name, @Tile, @Moves, @Score, @Time, @Diff, @Grid, @Date)";
                    insertCmd.Parameters.AddWithValue("@Name", playerName);
                    insertCmd.Parameters.AddWithValue("@Tile", maxTile);
                    insertCmd.Parameters.AddWithValue("@Moves", movesCount);
                    insertCmd.Parameters.AddWithValue("@Score", score);
                    insertCmd.Parameters.AddWithValue("@Time", elapsed.ToString(@"mm\:ss"));
                    insertCmd.Parameters.AddWithValue("@Diff", difficulty);
                    insertCmd.Parameters.AddWithValue("@Grid", gridSize);
                    insertCmd.Parameters.AddWithValue("@Date", DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                    insertCmd.ExecuteNonQuery();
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
                    command.CommandText = "SELECT PlayerName, MaxTile, MovesCount, Score, ElapsedTime, GameDate FROM Results WHERE Difficulty = @Diff ORDER BY MaxTile DESC, ElapsedTime ASC";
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
    }
}