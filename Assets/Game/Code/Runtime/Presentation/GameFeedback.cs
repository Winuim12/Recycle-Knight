using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    // Central replacement point: swap synthesized clips for recorded assets without changing callers.
    public sealed class GameFeedback : MonoBehaviour
    {
        public enum PlayerCue { Swing, Pickup, Hurt, Defeat }
        private const string PlayerAudioPath = "Audio/Player/";
        private const string BossAudioPath = "Audio/Boss/";
        private const string SfxAudioPath = "Audio/Sfx/";
        // Cues with authored clips in Resources/Audio/Sfx; anything missing falls back to the synthesized beep.
        private static readonly Dictionary<string, string> AuthoredCues = new Dictionary<string, string>
        {
            { "sort", "sort-correct" }, { "inventory-open", "inventory-open" },
            { "bus-open", "bus-open" }, { "recycle-open", "recycle-open" },
            { "forge-open", "forge-open" }, { "forge-place", "forge-place" }, { "forge-done", "forge-done" },
            { "forge-hit-0", "forge-hit-0" }, { "forge-hit-1", "forge-hit-1" }, { "forge-hit-2", "forge-hit-2" },
        };
        private const string CampusMusicPath = "Audio/Music/campus-trail";
        // Vocal theme for the title screen and the ending/credits; instrumental loop for gameplay.
        private const string ThemeMusicPath = "Audio/Music/uom-mam-xanh", GameplayMusicPath = "Audio/Music/midnight-blueprint";
        // Per-track gain: both songs are mastered near -12 LUFS, so gameplay sits well under effects and dialogue.
        private const float ThemeGain = .22f, GameplayGain = .10f, FallbackGain = 1f;
        private const float MusicFadeOut = .8f, MusicFadeIn = 1.4f;
        private const string SfxGainKey = "RecycleKnight.SfxVolume", SfxMuteKey = "RecycleKnight.SfxMuted";
        private const string MusicGainKey = "RecycleKnight.MusicVolume", MusicMuteKey = "RecycleKnight.MusicMuted";
        private const float BaseSfxGain = .32f, BaseMusicGain = .16f;
        private enum MusicTrack { None, Theme, Gameplay }
        private MusicTrack currentTrack, wantedTrack;
        private float trackGain = 1f, musicFade = 1f;
        private static readonly string[] PlayerClips = { "swing", "pickup", "hurt", "defeat" };
        private static GameFeedback instance;
        private readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        private struct Notice
        {
            public string Text;
            public Scene Scene;
        }
        private readonly Queue<Notice> messages = new Queue<Notice>();
        private AudioSource source;
        private AudioSource music;
        private AudioSource playerVoice, footsteps;
        private AudioSource loop, voice;
        private bool loopPaused;
        private readonly AudioClip[] playerClips = new AudioClip[4];
        private AudioClip stepA, stepB;
        private PlayerCue currentPlayerCue;
        private bool alternateStep;
        private float sfxGain, musicGain;
        private bool sfxMuted, musicMuted;
        public static float SfxVolume => Ensure().sfxGain;
        public static float MusicVolume => Ensure().musicGain;
        public static bool SfxMuted => Ensure().sfxMuted;
        public static bool MusicMuted => Ensure().musicMuted;
        private string message;
        private float messageUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            Ensure();
            SceneManager.sceneLoaded -= SceneLoaded;
            SceneManager.sceneLoaded += SceneLoaded;
            InstallSceneHelpers();
        }

        private static void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Ensure();
            // Keep notifications emitted by another sceneLoaded subscriber for this new scene.
            var queued = instance.messages.Count;
            for (var i = 0; i < queued; i++)
            {
                var notice = instance.messages.Dequeue();
                if (notice.Scene == scene) instance.messages.Enqueue(notice);
            }
            instance.message = null;
            instance.messageUntil = 0f;
            instance.playerVoice.Stop();
            instance.footsteps.Stop();
            instance.loop.Stop();
            instance.loopPaused = false;
            InstallSceneHelpers();
        }

        private static void InstallSceneHelpers()
        {
            foreach (var player in FindObjectsByType<CleanupProgress2D>())
            {
                if (player.GetComponent<CleanupLocator2D>() == null) player.gameObject.AddComponent<CleanupLocator2D>();
                if (player.GetComponent<PlayerCollect2D>() == null) player.gameObject.AddComponent<PlayerCollect2D>();
            }
            foreach (var renderer in FindObjectsByType<SpriteRenderer>())
                if ((renderer.GetComponent<PlayerMovement2D>() != null || renderer.GetComponent<TargetHealth2D>() != null ||
                     renderer.GetComponent<WasteItem2D>() != null || renderer.name == "Student Friend") && renderer.GetComponent<PrototypeVisuals2D>() == null)
                    renderer.gameObject.AddComponent<PrototypeVisuals2D>();
        }

        private static GameFeedback Ensure()
        {
            if (instance != null) return instance;
            var host = new GameObject("Game Feedback");
            instance = host.AddComponent<GameFeedback>();
            DontDestroyOnLoad(host);
            instance.source = AddSource(host);
            instance.playerVoice = AddSource(host);
            instance.footsteps = AddSource(host);
            instance.music = AddSource(host);
            instance.loop = AddSource(host);
            instance.loop.loop = true;
            instance.voice = AddSource(host);
            instance.sfxGain = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxGainKey, 1f));
            instance.musicGain = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicGainKey, 1f));
            instance.sfxMuted = PlayerPrefs.GetInt(SfxMuteKey) != 0;
            instance.musicMuted = PlayerPrefs.GetInt(MusicMuteKey) != 0;
            instance.music.loop = true;
            instance.musicFade = 0f;
            instance.StartTrack(DesiredTrack());
            instance.ApplyLevels();
            return instance;
        }

        private static AudioSource AddSource(GameObject host)
        {
            var audio = host.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            return audio;
        }

        private void ApplyLevels()
        {
            source.volume = playerVoice.volume = footsteps.volume = BaseSfxGain * sfxGain;
            source.mute = playerVoice.mute = footsteps.mute = sfxMuted;
            loop.volume = BaseSfxGain * sfxGain * .8f;
            loop.mute = sfxMuted;
            voice.volume = BaseSfxGain * sfxGain * .6f;
            voice.mute = sfxMuted;
            ApplyMusicVolume();
            music.mute = musicMuted;
        }

        private void ApplyMusicVolume() => music.volume = musicGain * trackGain * musicFade;

        private static MusicTrack DesiredTrack() =>
            GameFlowUI.IsTitle || EndingComicUI.IsOpen ? MusicTrack.Theme : MusicTrack.Gameplay;

        private void StartTrack(MusicTrack track)
        {
            var clip = GameAssets.Load<AudioClip>(track == MusicTrack.Theme ? ThemeMusicPath : GameplayMusicPath);
            trackGain = track == MusicTrack.Theme ? ThemeGain : GameplayGain;
            if (clip == null)
            {
                // Missing song: keep the original campus loop rather than going silent.
                clip = GameAssets.Load<AudioClip>(CampusMusicPath) ?? AmbientLoop();
                trackGain = BaseMusicGain * FallbackGain;
            }
            currentTrack = track;
            if (music.clip != clip) { music.clip = clip; music.Play(); }
            else if (!music.isPlaying) music.Play();
        }

        // Crossfade between the theme and the gameplay loop whenever the screen changes.
        private void UpdateMusic()
        {
            wantedTrack = DesiredTrack();
            float delta = Time.unscaledDeltaTime;
            if (wantedTrack != currentTrack)
            {
                musicFade = Mathf.MoveTowards(musicFade, 0f, delta / MusicFadeOut);
                if (musicFade <= 0f) StartTrack(wantedTrack);
            }
            else musicFade = Mathf.MoveTowards(musicFade, 1f, delta / MusicFadeIn);
            ApplyMusicVolume();
        }

        public static void SetSfx(float volume, bool muted)
        {
            var audio = Ensure();
            audio.sfxGain = Mathf.Clamp01(volume);
            audio.sfxMuted = muted;
            audio.ApplyLevels();
            PlayerPrefs.SetFloat(SfxGainKey, audio.sfxGain);
            PlayerPrefs.SetInt(SfxMuteKey, muted ? 1 : 0);
        }

        public static void SetMusic(float volume, bool muted)
        {
            var audio = Ensure();
            audio.musicGain = Mathf.Clamp01(volume);
            audio.musicMuted = muted;
            audio.ApplyLevels();
            PlayerPrefs.SetFloat(MusicGainKey, audio.musicGain);
            PlayerPrefs.SetInt(MusicMuteKey, muted ? 1 : 0);
        }

        private static AudioClip AmbientLoop()
        {
            const int rate = 22050;
            const int seconds = 16;
            var samples = new float[rate * seconds];
            var notes = new[] { 220f, 261.63f, 329.63f, 293.66f, 220f, 196f, 261.63f, 293.66f };
            for (var index = 0; index < samples.Length; index++)
            {
                var time = index / (float)rate;
                var noteTime = time % 2f;
                var envelope = Mathf.Sin(noteTime / 2f * Mathf.PI);
                var frequency = notes[(int)(time / 2f) % notes.Length];
                samples[index] = envelope * 0.13f *
                    (Mathf.Sin(time * frequency * Mathf.PI * 2f) + 0.25f * Mathf.Sin(time * frequency * Mathf.PI));
            }
            var clip = AudioClip.Create("Campus ambient loop", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public static void Play(string cue)
        {
            var service = Ensure();
            cue = string.IsNullOrEmpty(cue) ? "pickup" : cue;
            if (!service.sfxMuted && service.sfxGain > 0f)
                service.source.PlayOneShot(cue.StartsWith("boss") ? service.BossCue(cue) : service.AuthoredCue(cue));
        }

        private AudioClip AuthoredCue(string cue) =>
            AuthoredCues.TryGetValue(cue, out var file) ? GameAssets.Load<AudioClip>(SfxAudioPath + file) ?? SyntheticCue(cue) : SyntheticCue(cue);

        // Short dialogue "voice" tick; its own source so the per-speaker pitch never bends other effects.
        public static void Blip(float pitch)
        {
            var audio = Ensure();
            if (audio.sfxMuted || audio.sfxGain <= 0f) return;
            var clip = GameAssets.Load<AudioClip>(SfxAudioPath + "dialogue-blip");
            if (clip == null) return;
            audio.voice.pitch = Mathf.Clamp(pitch, .5f, 2f);
            audio.voice.PlayOneShot(clip);
        }

        // Boss cues are authored clips in Resources/Audio/Boss; the old synthesized beep remains the fallback.
        private AudioClip BossCue(string cue) =>
            GameAssets.Load<AudioClip>(BossAudioPath + (cue == "boss" ? "boss-roar" : cue)) ?? SyntheticCue(cue);

        // One looping effect at a time (the boss laser). It pauses with the game and stops on scene load.
        public static void StartLoop(string cue)
        {
            var audio = Ensure();
            var clip = GameAssets.Load<AudioClip>(BossAudioPath + cue);
            if (clip == null || (audio.loop.isPlaying && audio.loop.clip == clip)) return;
            audio.loopPaused = false;
            audio.loop.clip = clip;
            audio.loop.Play();
        }

        public static void StopLoop(string cue = null)
        {
            // Never create the service here: callers include OnDisable during scene teardown.
            if (instance == null || instance.loop == null) return;
            if (cue != null && (instance.loop.clip == null || instance.loop.clip.name != cue)) return;
            instance.loop.Stop();
            instance.loopPaused = false;
        }

        private AudioClip SyntheticCue(string cue)
        {
            if (!clips.TryGetValue(cue, out var clip)) clips[cue] = clip = Synthesize(cue);
            return clip;
        }

        public static void PlayPlayer(PlayerCue cue, bool femalePlayer = false)
        {
            var audio = Ensure();
            if (audio.sfxMuted || audio.sfxGain <= 0f ||
                (audio.playerVoice.isPlaying && audio.currentPlayerCue >= cue)) return;
            int index = (int)cue;
            var name = PlayerClips[index];
            var clip = cue == PlayerCue.Hurt
                ? GameAssets.Load<AudioClip>(PlayerAudioPath + (femalePlayer ? "hurt-female" : "hurt-male"))
                : null;
            clip ??= audio.playerClips[index] ??=
                GameAssets.Load<AudioClip>(PlayerAudioPath + name) ?? audio.SyntheticCue(name);
            if (cue >= PlayerCue.Hurt) audio.footsteps.Stop();
            audio.currentPlayerCue = cue;
            audio.playerVoice.clip = clip;
            audio.playerVoice.Play();
        }

        public static void PlayFootstep()
        {
            var audio = Ensure();
            if (audio.sfxMuted || audio.sfxGain <= 0f || audio.footsteps.isPlaying ||
                (audio.playerVoice.isPlaying && audio.currentPlayerCue >= PlayerCue.Hurt)) return;
            audio.stepA ??= GameAssets.Load<AudioClip>(PlayerAudioPath + "step-a");
            audio.stepB ??= GameAssets.Load<AudioClip>(PlayerAudioPath + "step-b");
            var clip = audio.alternateStep ? audio.stepB ?? audio.stepA : audio.stepA ?? audio.stepB;
            if (clip == null) return;
            audio.alternateStep = !audio.alternateStep;
            audio.footsteps.clip = clip;
            audio.footsteps.Play();
        }

        public static void Notify(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var service = Ensure();
            // Keep feedback bounded even when a batch of items is collected at once.
            if (service.messages.Count >= 5) service.messages.Dequeue();
            service.messages.Enqueue(new Notice { Text = text, Scene = SceneManager.GetActiveScene() });
        }

        private static AudioClip Synthesize(string cue)
        {
            var low = cue == "error" || cue == "hurt" || cue == "defeat";
            var duration = cue == "swing" ? 0.10f : low ? 0.22f : 0.18f;
            const int rate = 22050;
            var samples = new float[Mathf.CeilToInt(rate * duration)];
            var frequency = low ? 180f : cue == "hit" ? 320f : cue == "sort" ? 660f : 520f;
            var phase = 0f;
            for (var i = 0; i < samples.Length; i++)
            {
                var t = (float)i / samples.Length;
                var pitch = frequency * (low ? Mathf.Lerp(1f, 0.55f, t) : Mathf.Lerp(1f, 1.6f, t));
                phase += 2f * Mathf.PI * pitch / rate;
                var wave = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.25f;
                samples[i] = wave * Mathf.Sin(t * Mathf.PI) * (1f - t) * 0.45f;
            }
            var clip = AudioClip.Create("Prototype " + cue, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void Update()
        {
            UpdateMusic();
            if (loop != null && loop.clip != null)
            {
                bool hold = Time.timeScale <= 0f || GameFlowUI.IsBlockingGameplay;
                if (hold && loop.isPlaying) { loop.Pause(); loopPaused = true; }
                else if (!hold && loopPaused) { loop.UnPause(); loopPaused = false; }
            }
            if (GameFlowUI.IsBlockingGameplay) return;
            if (Time.unscaledTime < messageUntil || messages.Count == 0) return;
            message = messages.Dequeue().Text;
            messageUntil = Time.unscaledTime + 2.4f;
        }

        private void OnGUI()
        {
            if(!GameplayDebugOverlay.ShowBottomNotifications)return;
            if (GameFlowUI.IsBlockingGameplay || string.IsNullOrEmpty(message) || Time.unscaledTime >= messageUntil) return;
            var scale = Mathf.Max(0.01f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float width=Screen.width/scale,available=width-348;
            var area=new Rect(332+(available-Mathf.Min(520,available))*.5f,Screen.height/scale-66,Mathf.Min(520,available),52);
            PixelUITheme.Panel(area);HudArt.Draw(new Rect(area.x+10,area.y+12,26,26),HudArt.Icon.Compass);
            GameLocalization.Label(new Rect(area.x+46,area.y+7,area.width-57,40),message,PixelUITheme.Label(15,true,TextAnchor.MiddleCenter));
            GUI.matrix = previous;
        }

        private void OnDestroy()
        {
            foreach (var clip in clips.Values) if (clip != null) Destroy(clip);
            if (instance == this) instance = null;
        }
    }
}
