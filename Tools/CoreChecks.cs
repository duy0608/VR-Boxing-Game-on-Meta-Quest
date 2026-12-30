using System;
using System.Collections.Generic;

namespace VRBoxing.Khoa.Checks
{
    public static class CoreChecks
    {
        private static readonly List<string> results = new List<string>();

        public static string Run()
        {
            results.Clear();
            Check("Countdown does not consume round time", delegate {
                var m = New(); m.StartMatch(Config()); m.Tick(2); Equal(m.Phase, MatchPhase.Countdown);
                m.Tick(1); Equal(m.Phase, MatchPhase.Fighting); Near(m.TimeLeft, 10);
            });
            Check("Pause freezes countdown and fighting", delegate {
                var m = New(); m.StartMatch(Config()); m.SetPaused(true); m.Tick(100); Near(m.TimeLeft, 3);
                m.SetPaused(false); m.Tick(3); m.SetPaused(true); m.Tick(100); Near(m.TimeLeft, 10);
                True(!m.CombatEnabled); m.SetPaused(false); True(m.CombatEnabled);
            });
            Check("Rounds advance through rest and countdown", delegate {
                var m = Fighting(); m.Tick(10); Equal(m.Phase, MatchPhase.Rest);
                m.Tick(2); Equal(m.Phase, MatchPhase.Countdown); Equal(m.CurrentRound.Number, 2);
                m.Tick(3); Equal(m.Phase, MatchPhase.Fighting); Near(m.TimeLeft, 10);
            });
            Check("Long frames preserve leftover time", delegate {
                var m = New(); m.StartMatch(Config()); m.Tick(3 + 10 + 2 + 3 + 4);
                Equal(m.CurrentRound.Number, 2); Equal(m.Phase, MatchPhase.Fighting); Near(m.TimeLeft, 6);
            });
            Check("All rounds finish exactly once", delegate {
                var m = New(); int starts=0, ends=0, finishes=0;
                m.RoundStarted += delegate(int n) { starts++; };
                m.RoundEnded += delegate(int n) { ends++; };
                m.MatchFinished += delegate { finishes++; };
                m.StartMatch(Config()); m.Tick(10000); m.Tick(10000);
                Equal(starts, 3); Equal(ends, 3); Equal(finishes, 1); Equal(m.Phase, MatchPhase.Finished);
            });
            Check("Player wins by points", delegate {
                var m = Fighting(); Hit(m, FighterSide.Enemy, 88, 10); m.Tick(10000);
                Equal(m.Winner, MatchWinner.Player); Equal(m.FinishReason, FinishReason.Points);
            });
            Check("Enemy wins by points", delegate {
                var m = Fighting(); Hit(m, FighterSide.Player, 90, 10); m.Tick(10000);
                Equal(m.Winner, MatchWinner.Enemy);
            });
            Check("Equal scores draw regardless of health", delegate {
                var m = Fighting(); Hit(m, FighterSide.Enemy, 40, 0); m.Tick(10000);
                Equal(m.Winner, MatchWinner.Draw);
            });
            Check("Enemy KO keeps lethal-hit points", delegate {
                var m = Fighting(); Hit(m, FighterSide.Enemy, 0, 15);
                Equal(m.Winner, MatchWinner.Player); Equal(m.PlayerScore, 15);
                Equal(m.FinishReason, FinishReason.Knockout); True(!m.CombatEnabled);
            });
            Check("Player KO ends the match", delegate {
                var m = Fighting(); Hit(m, FighterSide.Player, 0, 10);
                Equal(m.Winner, MatchWinner.Enemy);
            });
            Check("Mutual KO is independent of hit ordering", delegate {
                foreach (bool reverse in new[] {false,true}) {
                    var m=Fighting(); var a=new CombatUpdate(FighterSide.Player,0,100,10);
                    var b=new CombatUpdate(FighterSide.Enemy,0,100,20);
                    m.ApplyCombatFrame(reverse ? new[]{b,a} : new[]{a,b});
                    Equal(m.Winner,MatchWinner.Draw); Equal(m.FinishReason,FinishReason.DoubleKnockout);
                    Equal(m.PlayerScore,20); Equal(m.EnemyScore,10);
                }
            });
            Check("Combat ignored outside fighting and while paused", delegate {
                var m=New(); Hit(m,FighterSide.Enemy,0,10); Equal(m.EnemyHealth,100f);
                m.StartMatch(Config()); Hit(m,FighterSide.Enemy,0,10); Equal(m.EnemyHealth,100f);
                m.Tick(3); m.SetPaused(true); Hit(m,FighterSide.Enemy,0,10); Equal(m.EnemyHealth,100f);
                m.SetPaused(false); m.Tick(10); Hit(m,FighterSide.Enemy,0,10); Equal(m.EnemyHealth,100f);
            });
            Check("Health persists across rounds", delegate {
                var m=Fighting(); Hit(m,FighterSide.Player,55,10); m.Tick(15);
                Equal(m.Phase,MatchPhase.Fighting); Near(m.PlayerHealth,55);
            });
            Check("Replay resets all match state", delegate {
                var m=Fighting(); Hit(m,FighterSide.Enemy,0,50); m.Replay();
                Equal(m.Phase,MatchPhase.Countdown); Equal(m.PlayerScore,0); Equal(m.EnemyScore,0);
                Near(m.EnemyHealth,100); Equal(m.CurrentRound.Number,1); Equal(m.Winner,MatchWinner.None);
            });
            Check("Menu abort disables combat and resets state", delegate {
                var m=Fighting(); Hit(m,FighterSide.Player,20,20); m.SetPaused(true); m.ReturnToMenu();
                Equal(m.Phase,MatchPhase.Menu); True(!m.IsPaused); True(!m.CombatEnabled);
                Equal(m.EnemyScore,0); Near(m.PlayerHealth,100);
            });
            Check("Start cannot restart an active match", delegate {
                var m=Fighting(); m.Tick(4); m.StartMatch(Config()); Near(m.TimeLeft,6);
            });
            Check("Zero countdown and rest work", delegate {
                var c=Config(); c.CountdownSeconds=0; c.RestSeconds=0;
                var m=new MatchController(c); m.StartMatch(c); Equal(m.Phase,MatchPhase.Fighting);
                m.Tick(10); Equal(m.CurrentRound.Number,2); Equal(m.Phase,MatchPhase.Fighting);
                m.Tick(20); Equal(m.Phase,MatchPhase.Finished);
            });
            Check("Single round has no rest", delegate {
                var c=Config(); c.RoundCount=1; var m=new MatchController(c); m.StartMatch(c); m.Tick(13);
                Equal(m.Phase,MatchPhase.Finished);
            });
            Check("Settings copied instead of shared", delegate {
                var c=Config(); var m=new MatchController(c); m.StartMatch(c); c.RoundCount=9;
                Equal(m.TotalRounds,3);
            });
            Check("Reported health clamps to maximum", delegate {
                var m=Fighting(); m.ApplyCombatFrame(new[]{new CombatUpdate(FighterSide.Enemy,200,150,0)});
                Near(m.EnemyHealth,150); Near(m.EnemyMaxHealth,150);
            });
            Check("Scores saturate instead of overflowing", delegate {
                var m=Fighting(); Hit(m,FighterSide.Enemy,90,int.MaxValue);
                Hit(m,FighterSide.Enemy,80,10); Equal(m.PlayerScore,int.MaxValue);
            });
            Check("Invalid settings and time rejected", delegate {
                var c=Config(); c.RoundSeconds=0; Throws(delegate{new MatchController(c);});
                c=Config(); c.RoundCount=0; Throws(delegate{new MatchController(c);});
                c=Config(); c.RestSeconds=float.NaN; Throws(delegate{new MatchController(c);});
                var m=Fighting(); Throws(delegate{m.Tick(-1);}); Throws(delegate{m.Tick(float.PositiveInfinity);});
            });
            Check("Invalid combat batches are atomic", delegate {
                var m=Fighting(); var invalid=new CombatUpdate(); invalid.MaxHealth=0;
                Throws(delegate{m.ApplyCombatFrame(new[]{new CombatUpdate(FighterSide.Enemy,50,100,10),invalid});});
                Near(m.EnemyHealth,100); Equal(m.PlayerScore,0);
            });
            Check("Rest pause freezes recovery timer", delegate {
                var m=Fighting(); m.Tick(10); m.SetPaused(true); m.Tick(60);
                Equal(m.Phase,MatchPhase.Rest); Near(m.TimeLeft,2);
            });
            Check("Five jabs exhaust a shared reserve, sixth jab refused", delegate {
                var energy = new Stamina();
                for(int i=0;i<5;i++) True(energy.TrySpend(Stamina.Jab));
                True(energy.Exhausted && !energy.TrySpend(Stamina.Jab)); Near(energy.Value,0f);
                energy.Advance(1.25f); Near(energy.Value,0f);
                energy.Advance(2); Near(energy.Value,32); True(!energy.TrySpend(20));
                energy.Advance(.5f); Near(energy.Value,40); True(energy.TrySpend(20));
            });
            Check("Heavy punches, independent fighters and reset", delegate {
                var a=new Stamina(); var b=new Stamina();
                True(a.TrySpend(Stamina.Hook)); True(a.TrySpend(Stamina.Uppercut));
                Near(a.Value,45); Near(b.Value,100);
                True(a.TrySpend(Stamina.Hook)); True(!a.TrySpend(Stamina.Hook)); Near(a.Value,20);
                a.Reset(); Near(a.Value,100); True(!a.Exhausted);
            });
            Check("Recovery handles fractional frames and clamps to full", delegate {
                var a = new Stamina(); a.TrySpend(Stamina.Uppercut);
                a.Advance(.75f); a.Advance(1f); Near(a.Value,78);
                a.Advance(50); Near(a.Value,100);
            });
            Check("Online frames drive phase, score, rest, new round and knockout", delegate {
                var m = new MatchController(new MatchSettings());
                int rounds=0,ends=0;
                m.RoundReset += delegate {rounds++;};
                m.MatchFinished += delegate {ends++;};
                m.StartMatch(new MatchSettings{RoundSeconds=45});
                int bells=0;
                m.PhaseChanged += delegate(MatchPhase phase) { if (phase==MatchPhase.Fighting) bells++; };
                m.ImportArena(2,1,44,100,84,10,0); True(m.CombatEnabled); Near(m.TimeLeft,44);
                m.ImportArena(2,1,43.9f,100,84,10,0); Equal(bells,1); Near(m.TimeLeft,43.9f);
                m.ImportArena(3,1,8,100,84,10,0); True(!m.CombatEnabled);
                m.ImportArena(1,2,3,100,100,10,0); Equal(rounds,1); Near(m.EnemyHealth,100);
                m.ImportArena(2,2,20,16,22,20,10);
                m.ImportArena(4,2,0,0,0,30,20);
                m.ImportArena(4,2,0,0,0,30,20);
                Equal(m.Winner,MatchWinner.Draw); Equal(m.FinishReason,FinishReason.DoubleKnockout);
                Equal(ends,1);
            });
            Check("Default public room uses the fixed Ximi WSS service", delegate {
                Equal(ArenaRouting.Online,"wss://ximi-vr-boxing.onrender.com/ws");
                True(ArenaRouting.WakeWindow >= 60f);
            });
            Check("Pasted LAN destinations cannot replace the public service", delegate {
                string address;
                True(ArenaRouting.TryLan("192.168.1.10",out address));
                Equal(address,"ws://192.168.1.10:8787/ws");
                True(ArenaRouting.TryLan(ArenaRouting.Local,out address));
                True(!ArenaRouting.TryLan("wss://example.com/ws",out address));
                True(!ArenaRouting.TryLan("ws://203.0.113.1:8787/ws",out address));
                True(!ArenaRouting.TryLan("ws://localhost:8787/ws?token=test",out address));
            });
            results.Add("PASS: " + results.Count + " checks");
            return string.Join(Environment.NewLine,results.ToArray());
        }

        private static MatchSettings Config() { return new MatchSettings {RoundCount=3,RoundSeconds=10,CountdownSeconds=3,RestSeconds=2}; }
        private static MatchController New() { return new MatchController(Config()); }
        private static MatchController Fighting() { var m=New(); m.StartMatch(Config()); m.Tick(3); return m; }
        private static void Hit(MatchController m,FighterSide target,float health,int points)
        { m.ApplyCombatFrame(new[]{new CombatUpdate(target,health,100,points)}); }
        private static void Check(string name,Action test) { test(); results.Add("PASS " + name); }
        private static void True(bool value) { if(!value) throw new Exception("Assertion failed"); }
        private static void Equal<T>(T actual,T expected)
        { if(!EqualityComparer<T>.Default.Equals(actual,expected)) throw new Exception("Expected " + expected + ", got " + actual); }
        private static void Near(float actual,float expected) { True(Math.Abs(actual-expected)<.001f); }
        private static void Throws(Action action)
        { try { action(); } catch(ArgumentException) { return; } throw new Exception("Expected invalid argument exception"); }
    }
}
