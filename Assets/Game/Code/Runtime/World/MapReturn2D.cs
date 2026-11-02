using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(CleanupProgress2D))]
    public sealed class MapReturn2D : MonoBehaviour
    {
        private CleanupProgress2D progress;
        private bool returning;

        private void Awake() => progress = GetComponent<CleanupProgress2D>();

        private void Update()
        {
            if (returning || !progress.IsMapComplete || !Application.isFocused || GameFlowUI.IsBlockingGameplay) return;
            if (!(Keyboard.current?.eKey.wasPressedThisFrame ?? false)) return;
            ReturnHome();
        }

        private void ReturnHome()
        {
            if (returning || !progress.IsMapComplete) return;
            returning = true;
            progress.BankVisit(true);
            if(!TravelTransitionUI.Begin("HCMUTHome"))returning=false;
        }

        private void OnGUI()
        {
            if (!progress.IsMapComplete || returning || GameFlowUI.IsBlockingGameplay) return;
            var previousMatrix = GUI.matrix;
            var scale = Mathf.Max(0.01f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            var centerX = Screen.width / scale / 2f;
            if (PixelUITheme.Button(new Rect(centerX - 145, 82, 290, 38), "Return to HCMUT (E)",18)) ReturnHome();
            GUI.matrix = previousMatrix;
        }
    }
}
