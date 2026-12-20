-- Chỉ đọc. Mở VRBoxing_Ximi.db của game để chạy các truy vấn này.
-- 1. Lịch sử trận theo thứ tự mới nhất. Thời gian trong CSDL dùng UTC.
SELECT p.display_name AS vo_si, datetime(v.played_at, 'localtime') AS gio_dia_phuong,
       v.difficulty, v.last_round, v.player_score, v.enemy_score, v.winner,
       v.finish_reason, v.match_id
FROM match_results v JOIN players p ON p.player_id = v.player_id
ORDER BY v.played_at DESC, v.match_id DESC;

-- 2. Điểm từng hiệp của trận vừa hoàn thành trên thiết bị.
SELECT p.display_name, r.round_no, r.player_points, r.enemy_points, r.player_hp, r.enemy_hp
FROM rounds r JOIN matches m ON m.match_id = r.match_id
JOIN players p ON p.player_id = m.player_id
WHERE r.match_id = (SELECT match_id FROM matches ORDER BY played_at DESC,match_id DESC LIMIT 1)
ORDER BY r.round_no;

-- 3. Thứ tự xếp hạng giống giao diện.
SELECT display_name, played, wins, draws, played-wins-draws AS losses,
       win_pct, best
FROM leaderboard
ORDER BY best DESC, wins DESC, win_pct DESC, player_id ASC;
