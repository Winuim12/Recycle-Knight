using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    // Central replacement point: swap synthesized clips for recorded assets without changing callers.
    public sealed class GameFeedback : MonoBehaviour
    {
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
            instance.source = host.AddComponent<AudioSource>();
            instance.source.playOnAwake = false;
            instance.source.spatialBlend = 0f;
            instance.source.volume = 0.32f;
            instance.music = host.AddComponent<AudioSource>();
            instance.music.playOnAwake = false;
            instance.music.spatialBlend = 0f;
            instance.music.volume = 0.16f;
            instance.music.loop = true;
            instance.music.clip = AmbientLoop();
            instance.music.Play();
            return instance;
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
            if (!service.clips.TryGetValue(cue, out var clip))
            {
                clip = Synthesize(cue);
                service.clips.Add(cue, clip);
            }
            service.source.PlayOneShot(clip);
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
            GUI.Label(new Rect(area.x+46,area.y+7,area.width-57,40),message,PixelUITheme.Label(15,true,TextAnchor.MiddleCenter));
            GUI.matrix = previous;
        }

        private void OnDestroy()
        {
            foreach (var clip in clips.Values) if (clip != null) Destroy(clip);
            if (instance == this) instance = null;
        }
    }
}
