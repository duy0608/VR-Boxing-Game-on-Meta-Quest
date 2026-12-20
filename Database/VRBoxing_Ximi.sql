-- VR Boxing / SQLite v1. Run only on an empty test database.
PRAGMA foreign_keys = ON;
BEGIN;
CREATE TABLE IF NOT EXISTS players (
                player_id TEXT PRIMARY KEY NOT NULL,
                display_name TEXT NOT NULL CHECK(length(trim(display_name)) BETWEEN 1 AND 18)
            );
CREATE TABLE IF NOT EXISTS matches (
                match_id TEXT PRIMARY KEY NOT NULL,
                player_id TEXT NOT NULL REFERENCES players(player_id),
                played_at TEXT NOT NULL,
                difficulty TEXT NOT NULL CHECK(difficulty IN ('Easy','Normal','Hard')),
                winner TEXT NOT NULL CHECK(winner IN ('Player','Enemy','Draw')),
                finish_reason TEXT NOT NULL CHECK(finish_reason IN ('Points','Knockout','DoubleKnockout'))
            );
CREATE TABLE IF NOT EXISTS rounds (
                match_id TEXT NOT NULL REFERENCES matches(match_id),
                round_no INTEGER NOT NULL CHECK(round_no BETWEEN 1 AND 12),
                player_points INTEGER NOT NULL CHECK(player_points >= 0),
                enemy_points INTEGER NOT NULL CHECK(enemy_points >= 0),
                player_hp REAL NOT NULL CHECK(player_hp >= 0),
                enemy_hp REAL NOT NULL CHECK(enemy_hp >= 0),
                PRIMARY KEY(match_id,round_no)
            );
CREATE INDEX IF NOT EXISTS ix_matches_player_date ON matches(player_id, played_at DESC);
CREATE VIEW IF NOT EXISTS match_results AS
                SELECT m.match_id, m.player_id, m.played_at, m.difficulty,
                       MAX(r.round_no) AS last_round, SUM(r.player_points) AS player_score,
                       SUM(r.enemy_points) AS enemy_score, m.winner, m.finish_reason
                FROM matches m JOIN rounds r ON r.match_id=m.match_id GROUP BY m.match_id;
CREATE VIEW IF NOT EXISTS leaderboard AS
                SELECT p.player_id, p.display_name, COUNT(*) AS played,
                       SUM(CASE WHEN v.winner='Player' THEN 1 ELSE 0 END) AS wins,
                       SUM(CASE WHEN v.winner='Draw' THEN 1 ELSE 0 END) AS draws,
                       MAX(v.player_score) AS best,
                       ROUND(100.0 * SUM(CASE WHEN v.winner='Player' THEN 1 ELSE 0 END)/COUNT(*),1) AS win_pct
                FROM players p JOIN match_results v ON v.player_id=p.player_id GROUP BY p.player_id;
PRAGMA user_version = 1;
COMMIT;
