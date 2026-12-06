using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace RecycleKnight.Prototype
{
    [DisallowMultipleComponent]
    public sealed class PlayerHurtFeedback2D : MonoBehaviour
    {
        [Serializable]
        public sealed class Settings
        {
            [Min(0f)] public float shakeAmplitude = .06f;
            [Min(0f)] public float shakeDuration = .16f;
            [Range(0f, 1f)] public float borderOpacity = .25f;
            [Min(0f)] public float borderDuration = .25f;
            [Range(0f, .1f)] public float borderWidthFraction = .02f;
        }

        private PlayerHealth2D health;
        private Settings settings;
        private float hitTime = float.NegativeInfinity;
        private Camera shiftedCamera;
        private Vector3 renderBasePosition;

        internal void Configure(PlayerHealth2D owner, Settings tuning)
        {
            health = owner;
            settings = tuning;
        }

        private bool poisonPulse;
        // Acid/poison damage flashes the border green instead of red.
        internal void Pulse(bool poison = false) { hitTime = Time.unscaledTime; poisonPulse = poison; }

        private bool CanPresent => settings != null && health != null && health.isActiveAndEnabled &&
            Time.timeScale > 0f && !GameFlowUI.IsBlockingGameplay &&
            (!health.IsDefeated || !health.DefeatAnimationFinished);
        private float Elapsed => Time.unscaledTime - hitTime;

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += BeforeCamera;
            RenderPipelineManager.endCameraRendering += AfterCamera;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCamera;
            RenderPipelineManager.endCameraRendering -= AfterCamera;
            RestoreCamera();
            hitTime = float.NegativeInfinity;
        }

        private void Update()
        {
            if (!CanPresent) hitTime = float.NegativeInfinity;
        }

        private Vector3 ShakeOffset(float elapsed)
        {
            if (elapsed >= settings.shakeDuration || settings.shakeAmplitude <= 0f) return Vector3.zero;
            float remaining = 1f - elapsed / settings.shakeDuration;
            float phase = elapsed * (16f * 2f * Mathf.PI);
            return new Vector3(Mathf.Cos(phase), Mathf.Sin(phase)) * (settings.shakeAmplitude * remaining * remaining);
        }

        private void BeforeCamera(ScriptableRenderContext context, Camera camera)
        {
            if (!CanPresent || Elapsed >= settings.shakeDuration || camera.cameraType != CameraType.Game ||
                camera.gameObject.scene != gameObject.scene || !camera.CompareTag("MainCamera") || shiftedCamera != null)
                return;

            Vector3 original = camera.transform.position;
            var position = original + ShakeOffset(Elapsed);
            if (camera.TryGetComponent<CameraFollow2D>(out var follow)) position = follow.Constrain(position);
            else if (SceneReferences.Find<BossArena2D>(gameObject.scene) is BossArena2D arena)
                position = arena.Constrain(position, camera);
            if (position == original) return;

            // Between these callbacks the renderer sees the shake. Follow and input still use the base camera.
            shiftedCamera = camera;
            renderBasePosition = original;
            camera.transform.position = position;
        }

        private void AfterCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera == shiftedCamera) RestoreCamera();
        }

        private void RestoreCamera()
        {
            if (shiftedCamera != null) shiftedCamera.transform.position = renderBasePosition;
            shiftedCamera = null;
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !CanPresent || Elapsed >= settings.borderDuration ||
                settings.borderOpacity <= 0f || settings.borderWidthFraction <= 0f) return;

            var matrix = GUI.matrix;
            int depth = GUI.depth;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                GUI.depth = 50; // Keep gameplay HUD and menus above the flash.
                float width = Screen.width, height = Screen.height;
                float alpha = settings.borderOpacity * (1f - Elapsed / settings.borderDuration);
                const int bands = 4;
                float step = Mathf.Min(width, height) * settings.borderWidthFraction / bands;
                for (int i = 0; i < bands; i++)
                {
                    float inset = i * step, spanX = width - 2f * inset, spanY = height - 2f * (inset + step);
                    var red = poisonPulse ? new Color(.25f, .85f, .2f, alpha * (1f - .23f * i)) : new Color(.95f, .05f, .09f, alpha * (1f - .23f * i));
                    PixelUITheme.Fill(new Rect(inset, inset, spanX, step), red);
                    PixelUITheme.Fill(new Rect(inset, height - inset - step, spanX, step), red);
                    PixelUITheme.Fill(new Rect(inset, inset + step, step, spanY), red);
                    PixelUITheme.Fill(new Rect(width - inset - step, inset + step, step, spanY), red);
                }
            }
            finally { GUI.matrix = matrix; GUI.depth = depth; }
        }
    }
}
