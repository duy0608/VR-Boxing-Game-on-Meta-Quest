using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace VRBoxing.Khoa.Storage
{
    internal sealed class MatchDatabase
    {
        public const int PageSize = 6;
        public readonly string FilePath;
        public MatchDatabase(string path) { FilePath = path; }
        internal static readonly string[] Schema =
        {
            @"CREATE TABLE IF NOT EXISTS players (
                player_id TEXT PRIMARY KEY NOT NULL,
                display_name TEXT NOT NULL CHECK(length(trim(display_name)) BETWEEN 1 AND 18)
            )",
            @"CREATE TABLE IF NOT EXISTS matches (
                match_id TEXT PRIMARY KEY NOT NULL,
                player_id TEXT NOT NULL REFERENCES players(player_id),
                played_at TEXT NOT NULL,
                difficulty TEXT NOT NULL CHECK(difficulty IN ('Easy','Normal','Hard')),
                winner TEXT NOT NULL CHECK(winner IN ('Player','Enemy','Draw')),
                finish_reason TEXT NOT NULL CHECK(finish_reason IN ('Points','Knockout','DoubleKnockout'))
            )",
            @"CREATE TABLE IF NOT EXISTS rounds (
                match_id TEXT NOT NULL REFERENCES matches(match_id),
                round_no INTEGER NOT NULL CHECK(round_no BETWEEN 1 AND 12),
                player_points INTEGER NOT NULL CHECK(player_points >= 0),
                enemy_points INTEGER NOT NULL CHECK(enemy_points >= 0),
                player_hp REAL NOT NULL CHECK(player_hp >= 0),
                enemy_hp REAL NOT NULL CHECK(enemy_hp >= 0),
                PRIMARY KEY(match_id,round_no)
            )",
            @"CREATE INDEX IF NOT EXISTS ix_matches_player_date ON matches(player_id, played_at DESC)",
            @"CREATE VIEW IF NOT EXISTS match_results AS
                SELECT m.match_id, m.player_id, m.played_at, m.difficulty,
                       MAX(r.round_no) AS last_round, SUM(r.player_points) AS player_score,
                       SUM(r.enemy_points) AS enemy_score, m.winner, m.finish_reason
                FROM matches m JOIN rounds r ON r.match_id=m.match_id GROUP BY m.match_id",
            @"CREATE VIEW IF NOT EXISTS leaderboard AS
                SELECT p.player_id, p.display_name, COUNT(*) AS played,
                       SUM(CASE WHEN v.winner='Player' THEN 1 ELSE 0 END) AS wins,
                       SUM(CASE WHEN v.winner='Draw' THEN 1 ELSE 0 END) AS draws,
                       MAX(v.player_score) AS best,
                       ROUND(100.0 * SUM(CASE WHEN v.winner='Player' THEN 1 ELSE 0 END)/COUNT(*),1) AS win_pct
                FROM players p JOIN match_results v ON v.player_id=p.player_id GROUP BY p.player_id",
            "PRAGMA user_version = 1"
        };

        private SqliteSession Open()
        {
            var db = new SqliteSession(FilePath);
            try
            {
                string version = db.Query("PRAGMA user_version")[0][0];
                if (version == "0")
                {
                    if (db.Query("SELECT name FROM sqlite_master WHERE type='table' AND name='matches'").Count > 0)
                        throw new InvalidDataException("Unversioned database. Keep demo data separate.");
                    db.Transaction(() => { foreach (string line in Schema) db.Execute(line); });
                }
                else if (version != "1") throw new InvalidDataException("Unsupported schema " + version);
                return db;
            }
            catch { db.Dispose(); throw; }
        }

        private static string Value(IFormattable number) => number.ToString(null, CultureInfo.InvariantCulture);

        public void Save(MatchRecord game)
        {
            string name = PlayerNames.Clean(game.Name), key = PlayerNames.Key(name);
            if (name.Length == 0 || game.Rounds.Count == 0 || game.Winner == MatchWinner.None ||
                game.Reason == FinishReason.None) throw new InvalidDataException("Incomplete result");
            using (var db = Open())
            {
                db.Transaction(() =>
                {
                    if (db.Query("SELECT 1 FROM matches WHERE match_id=?", game.Id).Count != 0) return;
                    db.Execute("INSERT OR IGNORE INTO players(player_id,display_name) VALUES (?,?)", key, name);
                    db.Execute(@"INSERT INTO matches(match_id,player_id,played_at,difficulty,winner,finish_reason)
                        VALUES (?,?,?,?,?,?)", game.Id, key, game.PlayedAt, game.Difficulty.ToString(),
                        game.Winner.ToString(), game.Reason.ToString());
                    int next = 1;
                    foreach (RoundRecord r in game.Rounds)
                    {
                        if (r.Number != next++) throw new InvalidDataException("Non-consecutive round");
                        db.Execute(@"INSERT INTO rounds(match_id,round_no,player_points,enemy_points,player_hp,enemy_hp)
                            VALUES (?,?,?,?,?,?)", game.Id, Value(r.Number), Value(r.PlayerPoints),
                            Value(r.EnemyPoints), Value(r.PlayerHp), Value(r.EnemyHp));
                    }
                });
            }
        }

        public string[] Summary(string name)
        {
            using (var db = Open())
            {
                var rows = db.Query("SELECT played,wins,draws,best,win_pct FROM leaderboard WHERE player_id=?",
                                    PlayerNames.Key(name));
                return rows.Count == 0 ? new[] { "0","0","0","0","0" } : rows[0];
            }
        }

        // Request one extra row to decide whether to enable the Next button.
        public List<string[]> History(string name, int page)
        {
            using (var db = Open())
                return db.Query(@"SELECT match_id,played_at,difficulty,last_round,player_score,enemy_score,winner,finish_reason
                    FROM match_results WHERE player_id=? ORDER BY played_at DESC,match_id DESC LIMIT ? OFFSET ?",
                    PlayerNames.Key(name), Value(PageSize + 1), Offset(page));
        }

        public List<string[]> Rankings(int page)
        {
            using (var db = Open())
                return db.Query(@"SELECT display_name,played,wins,win_pct,best FROM leaderboard
                    ORDER BY best DESC,wins DESC,win_pct DESC,player_id ASC LIMIT ? OFFSET ?",
                    Value(PageSize + 1), Offset(page));
        }

        public List<string[]> Rounds(string name, string id)
        {
            using (var db = Open())
                return db.Query(@"SELECT r.round_no,r.player_points,r.enemy_points,r.player_hp,r.enemy_hp FROM rounds r
                    JOIN matches m ON m.match_id=r.match_id WHERE r.match_id=? AND m.player_id=? ORDER BY r.round_no",
                    id, PlayerNames.Key(name));
        }

        private static string Offset(int page) => Value((long)Math.Max(page, 0) * PageSize);
    }
}
