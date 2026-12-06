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
        private const string CampusMusicPath = "Audio/Music/campus-trail";
        private const string SfxGainKey = "RecycleKnight.SfxVolume", SfxMuteKey = "RecycleKnight.SfxMuted";
        private const string MusicGainKey = "RecycleKnight.MusicVolume", MusicMuteKey = "RecycleKnight.MusicMuted";
        private const float BaseSfxGain = .32f, BaseMusicGain = .16f;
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
            instance.sfxGain = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxGainKey, 1f));
            instance.musicGain = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicGainKey, 1f));
            instance.sfxMuted = PlayerPrefs.GetInt(SfxMuteKey) != 0;
            instance.musicMuted = PlayerPrefs.GetInt(MusicMuteKey) != 0;
            instance.ApplyLevels();
            instance.music.loop = true;
            instance.music.clip = GameAssets.Load<AudioClip>(CampusMusicPath) ?? AmbientLoop();
            instance.music.Play();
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
            music.volume = BaseMusicGain * musicGain;
            music.mute = musicMuted;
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
                service.source.PlayOneShot(service.SyntheticCue(cue));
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
