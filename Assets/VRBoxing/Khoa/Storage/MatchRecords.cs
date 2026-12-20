using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VRBoxing.Khoa.Storage
{
    internal static class PlayerNames
    {
        internal const int Limit = 18;
        public static string Clean(string input)
        {
            if (string.IsNullOrWhiteSpace(input)) return "";
            var name = new StringBuilder();
            bool hasLetter = false;
            foreach (char c in input.Normalize(NormalizationForm.FormC))
            {
                if (char.IsWhiteSpace(c))
                {
                    if (name.Length > 0 && name[name.Length - 1] != ' ') name.Append(' ');
                }
                else if (char.IsLetterOrDigit(c)) { name.Append(c); hasLetter = true; }
                else if ("-_.’'".IndexOf(c) >= 0) name.Append(c);
                else return "";
            }
            string value = name.ToString().Trim();
            return hasLetter && value.Length <= Limit ? value : "";
        }
        public static string Key(string name) => Clean(name).ToUpperInvariant();
    }

    internal sealed class RoundRecord
    {
        public int Number, PlayerPoints, EnemyPoints;
        public float PlayerHp, EnemyHp;
    }

    internal sealed class MatchRecord
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Name, PlayedAt;
        public Difficulty Difficulty;
        public MatchWinner Winner;
        public FinishReason Reason;
        public readonly List<RoundRecord> Rounds = new List<RoundRecord>();
    }

    // Register once for the whole scene. Arming from the UI excludes editor smoke checks.
    internal sealed class MatchRecorder : IDisposable
    {
        private readonly MatchController match;
        public readonly MatchDatabase Database;
        private readonly Action<Exception> onError;
        private string profile;
        private MatchRecord current;
        private int priorPlayer, priorEnemy;
        public bool Saved { get; private set; }
        public bool Failed { get; private set; }

        public MatchRecorder(MatchController match, MatchDatabase database, Action<Exception> onError)
        {
            this.match = match;
            Database = database;
            this.onError = onError;
            match.MatchReset += Begin;
            match.RoundEnded += Capture;
            match.MatchFinished += Finish;
            match.PhaseChanged += Change;
        }

        public void Arm(string name)
        {
            if (match.Phase != MatchPhase.Menu) throw new InvalidOperationException("Not in menu");
            profile = PlayerNames.Clean(name);
            if (profile.Length == 0) throw new ArgumentException("Invalid player name");
        }

        private void Change(MatchPhase phase)
        {
            if (phase != MatchPhase.Menu) return;
            profile = null;
            current = null;
            Saved = Failed = false;
        }

        private void Begin()
        {
            priorPlayer = priorEnemy = 0;
            Saved = Failed = false;
            current = string.IsNullOrEmpty(profile) ? null :
                new MatchRecord { Name = profile, Difficulty = match.Difficulty };
        }

        private void Capture(int round)
        {
            if (current == null || round <= current.Rounds.Count) return;
            current.Rounds.Add(new RoundRecord {
                Number = round, PlayerPoints = match.PlayerScore - priorPlayer,
                EnemyPoints = match.EnemyScore - priorEnemy,
                PlayerHp = match.PlayerHealth, EnemyHp = match.EnemyHealth
            });
            priorPlayer = match.PlayerScore;
            priorEnemy = match.EnemyScore;
        }

        private void Finish()
        {
            if (current == null) return;
            current.Winner = match.Winner;
            current.Reason = match.FinishReason;
            current.PlayedAt = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            TrySave();
        }

        public void TrySave()
        {
            if (Saved || current == null || match.Phase != MatchPhase.Finished) return;
            try
            {
                Database.Save(current);
                Saved = true;
                Failed = false;
            }
            catch (Exception ex) { Failed = true; onError?.Invoke(ex); }
        }

        public void Dispose()
        {
            match.MatchReset -= Begin;
            match.RoundEnded -= Capture;
            match.MatchFinished -= Finish;
            match.PhaseChanged -= Change;
        }
    }
}
