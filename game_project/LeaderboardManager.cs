using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace game_project
{
    public class LeaderboardManager
    {
        private const string FilePath = "leaderboard.json";
        private const int MaxEntries = 10;

        public List<ScoreRecord> LoadScores()
        {
            if (!File.Exists(FilePath)) return new List<ScoreRecord>();

            try
            {
                string json = File.ReadAllText(FilePath);
                return JsonSerializer.Deserialize<List<ScoreRecord>>(json) ?? new List<ScoreRecord>();
            }
            catch
            {
                return new List<ScoreRecord>();
            }
        }

        public int AddScore(ScoreRecord newRecord)
        {
            var scores = LoadScores();
            scores.Add(newRecord);

            // 排序邏輯：等級高優先，時間短優先
            var sortedScores = scores
                .OrderByDescending(s => s.Level)
                .ThenBy(s => s.TotalSeconds)
                .ToList();

            // 找出這筆新紀錄排在第幾名 (從 1 開始)
            int rank = sortedScores.IndexOf(newRecord) + 1;

            // 維持前 10 名並儲存
            var top10 = sortedScores.Take(MaxEntries).ToList();
            string json = JsonSerializer.Serialize(top10);
            File.WriteAllText(FilePath, json);

            return rank;
        }
    }
}
