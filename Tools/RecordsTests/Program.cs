using System;
using System.IO;
using System.Globalization;
using System.Linq;
using VRBoxing.Khoa;
using VRBoxing.Khoa.Checks;
using VRBoxing.Khoa.Storage;

internal static class Program
{
    static int n;
    static void Test(bool condition, string title)
    {
        if (!condition) throw new Exception("FAIL " + title);
        Console.WriteLine("PASS " + (++n) + " " + title);
    }

    static void Main(string[] args)
    {
        Console.WriteLine(CoreChecks.Run());
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("vi-VN");
        string root = Path.Combine(Path.GetTempPath(), "Kiểm thử trận " + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            if (args.Length == 2 && args[0] == "--schema")
                File.WriteAllText(args[1], "-- VR Boxing / SQLite v1. Run only on an empty test database.\n" +
                    "PRAGMA foreign_keys = ON;\nBEGIN;\n" + string.Join(";\n",MatchDatabase.Schema) + ";\nCOMMIT;\n");
            Run(root);
        }
        finally { Directory.Delete(root, true); }
        Console.WriteLine("PASS " + n + " SQLite checks");
    }

    static void Run(string root)
    {
        var path = Path.Combine(root,"VRBoxing_Ximi.db");
        var db = new MatchDatabase(path);
        var config = new MatchSettings { RoundSeconds=45, RoundCount=3, RestSeconds=8,
            CountdownSeconds=3, ResetHealthBetweenRounds=true, Difficulty=Difficulty.Normal };
        var m = new MatchController(config);
        int errors = 0;
        using var recorder = new MatchRecorder(m, db, e => { ++errors; Console.WriteLine("SQL: " + e.Message); });
        void Start(string name) {
            m.ReturnToMenu(); recorder.Arm(name); m.StartMatch(config); m.Tick(3);
        }
        void Hit(float health, int pts, FighterSide side = FighterSide.Enemy) =>
            m.ApplyCombatFrame(new[] { new CombatUpdate(side, health, 100, pts) });
        Test(PlayerNames.Clean("   ")=="" && PlayerNames.Clean("---")=="" &&
             PlayerNames.Clean("<b>X</b>")=="" && PlayerNames.Clean(new string('a',19))=="", "Invalid names");
        Test(PlayerNames.Clean("  Phạm    Duy  ")=="Phạm Duy" && PlayerNames.Key("duy")==PlayerNames.Key("DUY")
             && PlayerNames.Key("Vie\u0323\u0302t")==PlayerNames.Key("Việt"), "Unicode, spaces and case");
        Test(db.History("Phạm Duy",0).Count==0 && db.Rankings(0).Count==0, "New DB has no fake results");
        m.StartMatch(config); m.Tick(1000);
        Test(db.Rankings(0).Count==0,"Editor checks without a player do not change leaderboard");
        Start("Phạm Duy"); Hit(40,20); m.Tick(45); m.ReturnToMenu();
        Test(db.History("Phạm Duy",0).Count==0,"Abandoned match discarded");
        Start("Phạm Duy"); m.SetPaused(true); Hit(0,20); m.Tick(300);
        Test(!recorder.Saved && db.Rankings(0).Count==0,"Paused KO ignored"); m.SetPaused(false);
        Hit(62,24); Hit(87,10,FighterSide.Player); m.Tick(56);
        Hit(78,14); Hit(74,20,FighterSide.Player); m.Tick(56);
        Hit(84,10); Hit(87,10,FighterSide.Player); m.Tick(45);
        var h = db.History("phạm duy",0);
        Test(recorder.Saved && !recorder.Failed && h.Count==1 && h[0].Skip(2).SequenceEqual(
            new[]{"Normal","3","48","40","Player","Points"}), "Automatic full-match result 48-40");
        var rounds = db.Rounds("PHẠM DUY",h[0][0]);
        Test(rounds.Count==3 && string.Join(",",rounds.Select(r=>r[1]))=="24,14,10" &&
            string.Join(",",rounds.Select(r=>r[2]))=="10,20,10" &&
            double.Parse(rounds[0][4], CultureInfo.InvariantCulture)==62, "Actual round deltas and HP before reset");
        Test(db.Rounds("someone else",h[0][0]).Count==0,"Round query is profile scoped");
        recorder.TrySave(); m.Tick(400);
        Test(db.History("Phạm Duy",0).Count==1,"Repeated finish/save ignored");
        m.Replay(); m.Tick(3); Hit(0,12,FighterSide.Player);
        Test(db.History("Phạm Duy",0).Count==2 && db.History("Phạm Duy",0).Any(r=>r[6]=="Enemy"
            && r[7]=="Knockout" && r[3]=="1" && r[5]=="12"),"Replay has a new ID and preserves player");
        m.Replay(); m.Tick(3);
        m.ApplyCombatFrame(new[] { new CombatUpdate(FighterSide.Player,0,100,10),
            new CombatUpdate(FighterSide.Enemy,0,100,20) });
        Test(db.History("Phạm Duy",0).Any(r=>r[6]=="Draw" && r[7]=="DoubleKnockout"
             && r[4]=="20" && r[5]=="10"), "Double KO with unequal points");
        config.Difficulty=Difficulty.Hard;
        Start("O'Neil"); Hit(0,33);
        Test(db.History("o'neil",0).Single()[2]=="Hard" && db.Summary("O'NEIL")[1]=="1",
            "Apostrophe, player win and hard difficulty");
        Test(db.History("Phạm Duy",0).Count==3 && db.History("O'Neil",0).Count==1,"Independent histories");
        var stats = new MatchDatabase(path).Summary("PHẠM DUY");
        Test(stats.SequenceEqual(new[]{"3","1","1","48","33.3"}),"Reopened DB, best and win percentage");
        var ranks = db.Rankings(0);
        Test(ranks.Count==2 && ranks[0][0]=="Phạm Duy" && ranks[1][0]=="O'Neil",
            "One row per player ordered by best score");
        Start("O'NEIL"); Hit(0,48);
        Test(db.Rankings(0)[0][0]=="O'Neil" && db.Rankings(0).Count==2,"Tied score broken by wins");
        for(int i=0;i<6;i++) { Start("Phạm Duy"); Hit(0,14+i); }
        Test(db.History("Phạm Duy",0).Count==7 && db.History("Phạm Duy",1).Count==3 &&
            !db.History("Phạm Duy",0).Take(6).Select(r=>r[0]).Intersect(db.History("Phạm Duy",1).Select(r=>r[0])).Any(),
            "History pages plus look-ahead row");
        for(int i=0;i<7;i++) { Start("Guest"+i); m.Tick(500); }
        Test(db.Rankings(0).Count==7 && db.Rankings(1).Count==3 && db.Summary("Guest5")[2]=="1",
            "Leaderboard pages, draw by score");
        var bad = new MatchRecord { Name="Atomic", Difficulty=Difficulty.Normal, Winner=MatchWinner.Player,
            Reason=FinishReason.Points, PlayedAt="2026-12-19T10:01:00Z" };
        bad.Rounds.Add(new RoundRecord {Number=1, PlayerHp=68.5f, EnemyHp=40, PlayerPoints=14});
        bad.Rounds.Add(new RoundRecord {Number=2, PlayerHp=70, EnemyHp=50, PlayerPoints=-1});
        bool rejected = false;
        try { db.Save(bad); } catch(IOException) { rejected=true; }
        using (var c=new SqliteSession(path))
        {
            Test(rejected && c.Query("SELECT * FROM players WHERE player_id='ATOMIC'").Count==0 &&
                 c.Query("SELECT * FROM matches WHERE match_id=?",bad.Id).Count==0,
                 "Invalid second round rolls back entire transaction");
            Test(c.Query("PRAGMA integrity_check").Single()[0]=="ok" &&
                c.Query("PRAGMA foreign_key_check").Count==0,"Integrity and foreign keys");
        }
        bad.Rounds[1].PlayerPoints=10;
        db.Save(bad); db.Save(bad);
        Test(db.History("Atomic",0).Count==1 && db.Rounds("Atomic",bad.Id)[0][3]=="68.5",
            "Idempotent match ID and invariant decimal numbers");
        Test(errors==0,"No storage errors in normal play");
        string blocked=Path.Combine(root,"unavailable"); File.WriteAllText(blocked,"occupied");
        var d2=new MatchDatabase(Path.Combine(blocked,"test.db"));
        var m2=new MatchController(config);
        using var second=new MatchRecorder(m2,d2,e=>errors++);
        second.Arm("Retry");m2.StartMatch(config);m2.Tick(900);
        Test(m2.Phase==MatchPhase.Finished && second.Failed && !second.Saved && errors==1,
            "Storage failure does not interrupt gameplay");
        File.Delete(blocked);second.TrySave();second.TrySave();
        Test(second.Saved && !second.Failed && d2.History("Retry",0).Count==1,"Retry safely records once");
    }
}
