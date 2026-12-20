using UnityEngine;
using VRBoxing.Duy;
using VRBoxing.Phung;

namespace VRBoxing.Khoa
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class MatchAudio : MonoBehaviour
    {
        public GameManager gameManager;
        public AudioClip countdownClip, bellClip, resultClip;
        private const string MutedKey = "VRBoxing.Khoa.Muted", ArenaKey = "VRBoxing.Khoa.Arena";
        private AudioSource signal, arena;
        private readonly AudioSource[] effects = new AudioSource[8];
        private AudioClip[] head, body, block, swing, step;
        private PlayerTracking player;
        private EnemyAI enemy;
        private int lastCountdown = -1, nextVoice;
        private bool paused;
        private float playerStride, enemyStride, swell;
        private readonly System.Random random = new System.Random();
        public bool Muted { get; private set; }
        public int ArenaLevel { get; private set; }

        private static AudioClip Load(string name) => Resources.Load<AudioClip>("RingAudio/" + name);
        private static AudioClip[] Variants(string name) => new[] { Load(name + 0), Load(name + 1), Load(name + 2) };

        private void Start()
        {
            signal = GetComponent<AudioSource>();
            signal.playOnAwake = false;
            signal.spatialBlend = 0f;
            signal.volume = .33f;
            if (countdownClip == null) countdownClip = Load("Count");
            if (bellClip == null) bellClip = Load("Bell");
            if (resultClip == null) resultClip = bellClip;
            head = Variants("Head");
            body = Variants("Body");
            block = Variants("Guard");
            swing = Variants("Swing");
            step = Variants("Step");
            for (int i = 0; i < effects.Length; i++)
            {
                effects[i] = gameObject.AddComponent<AudioSource>();
                effects[i].playOnAwake = false;
            }
            arena = gameObject.AddComponent<AudioSource>();
            arena.playOnAwake = false;
            arena.loop = true;
            arena.volume = 0f;
            arena.clip = Load("Arena");
            ArenaLevel = Mathf.Clamp(PlayerPrefs.GetInt(ArenaKey, 60), 0, 100);
            Muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
            ApplyMute();
            arena.Play();
            player = FindFirstObjectByType<PlayerTracking>();
            enemy = FindFirstObjectByType<EnemyAI>();
            if (gameManager == null) gameManager = FindFirstObjectByType<GameManager>();
            if (gameManager == null) return;
            gameManager.Impact += PlayImpact;
            gameManager.Swing += PlaySwing;
            gameManager.StateChanged += RefreshCountdown;
            gameManager.PhaseChanged += PhaseChanged;
        }

        public void AdjustArena(int delta)
        {
            ArenaLevel = Mathf.Clamp(ArenaLevel + delta, 0, 100);
            PlayerPrefs.SetInt(ArenaKey, ArenaLevel);
            PlayerPrefs.Save();
        }

        private void ApplyMute()
        {
            signal.mute = arena.mute = Muted;
            foreach (var voice in effects) voice.mute = Muted;
        }

        public void ToggleMute()
        {
            Muted = !Muted;
            ApplyMute();
            PlayerPrefs.SetInt(MutedKey, Muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void Update()
        {
            if (gameManager == null || paused) return;
            float dt = Time.unscaledDeltaTime;
            swell = Mathf.MoveTowards(swell, 0f, dt * .65f);
            float level = gameManager.Match.Phase == MatchPhase.Menu ? .035f : .085f + swell * .075f;
            arena.volume = Mathf.MoveTowards(arena.volume, level * ArenaLevel / 100f, dt * .14f);
            if (!gameManager.CombatEnabled || Muted) return;
            if (player != null) Footstep(ref playerStride, player.PlanarVelocity.magnitude, .14f, -.18f);
            if (enemy != null) Footstep(ref enemyStride, enemy.PlanarVelocity.magnitude, .105f, .18f);
        }

        private void Footstep(ref float distance, float speed, float volume, float pan)
        {
            distance += speed * Time.unscaledDeltaTime;
            if (distance < .49f) return;
            distance %= .49f;
            Play(step, volume * Mathf.Clamp01(speed), pan);
        }

        private void RefreshCountdown()
        {
            MatchController match = gameManager.Match;
            if (paused != match.IsPaused)
            {
                paused = match.IsPaused;
                if (paused) { signal.Pause(); arena.Pause(); }
                else { signal.UnPause(); arena.UnPause(); }
                foreach (var voice in effects)
                    if (paused) voice.Pause(); else voice.UnPause();
            }
            if (match.Phase != MatchPhase.Countdown) { lastCountdown = -1; return; }
            if (paused) return;
            int number = Mathf.CeilToInt(match.TimeLeft);
            if (number != lastCountdown && number > 0)
            {
                lastCountdown = number;
                signal.PlayOneShot(countdownClip, .72f);
            }
        }

        private void PhaseChanged(MatchPhase phase)
        {
            if (phase == MatchPhase.Menu || phase == MatchPhase.Countdown)
            {
                signal.Stop();
                foreach (var voice in effects) voice.Stop();
                playerStride = enemyStride = swell = 0f;
            }
            if (phase == MatchPhase.Fighting || phase == MatchPhase.Rest) signal.PlayOneShot(bellClip);
            else if (phase == MatchPhase.Finished) { signal.PlayOneShot(resultClip); swell = 1f; }
        }

        private void Play(AudioClip[] group, float volume, float pan)
        {
            if (Muted || paused) return;
            var voice = effects[nextVoice++ % effects.Length];
            voice.clip = group[random.Next(group.Length)];
            voice.panStereo = pan;
            voice.pitch = .94f + .12f * (float)random.NextDouble();
            voice.volume = volume;
            voice.Play();
        }

        private void PlaySwing(Punch punch)
        {
            float side = punch.Hand == HandSide.Left ? -1f : 1f;
            bool local = punch.Attacker.side == FighterSide.Player;
            Play(swing, Mathf.Lerp(.10f, .22f, punch.Speed / 6f), side * (local ? .36f : -.22f));
        }

        private void PlayImpact(Fighter target, float damage)
        {
            float power = Mathf.Clamp01(damage / 22f);
            if (!target.WasBlocked) swell = Mathf.Max(swell, power);
            var clips = target.WasBlocked ? block : target.LastHitZone == HitZone.Head ? head : body;
            Play(clips, target.WasBlocked ? .45f : Mathf.Lerp(.41f, .81f, power), 0f);
        }

        private void OnDestroy()
        {
            if (gameManager == null) return;
            gameManager.Impact -= PlayImpact;
            gameManager.Swing -= PlaySwing;
            gameManager.StateChanged -= RefreshCountdown;
            gameManager.PhaseChanged -= PhaseChanged;
        }
    }
}
