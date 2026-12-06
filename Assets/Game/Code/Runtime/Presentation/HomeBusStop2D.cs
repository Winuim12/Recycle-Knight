using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class HomeBusStop2D : MonoBehaviour
    {
        private bool nearby, boarding, menuOpen, movementWasEnabled;
        private float enteredSceneAt;
        private PrototypeRunState runState;
        private PlayerMovement2D player;
        private int selectedStop;
        private string message;
        public bool IsMenuOpen => menuOpen;
        public bool HasInteractionPriority => isActiveAndEnabled && (nearby || menuOpen || boarding);
        private void Awake()
        {
            enteredSceneAt = Time.unscaledTime;
            runState = PrototypeRunState.GetOrCreate();
        }
        private void OnTriggerEnter2D(Collider2D other)
        {
            var movement = other.GetComponentInParent<PlayerMovement2D>();
            if (movement == null) return;
            player = movement; nearby = true;
        }
        private void OnTriggerExit2D(Collider2D other)
        {
            if (player == null || other.GetComponentInParent<PlayerMovement2D>() != player) return;
            // More than one player collider may overlap the stop.
            var trigger = GetComponent<Collider2D>();
            foreach (var collider in player.GetComponentsInChildren<Collider2D>())
                if (collider.enabled && trigger.IsTouching(collider)) return;
            nearby = false; CloseMenu();
        }
        private void Update()
        {
            if (boarding || !nearby || !Application.isFocused || GameFlowUI.IsBlockingGameplay ||
                Time.timeScale <= 0 || Time.unscaledTime - enteredSceneAt < .4f) return;
            var keyboard = Keyboard.current;
            if (menuOpen)
            {
                if ((keyboard?.eKey.wasPressedThisFrame ?? false) || (keyboard?.escapeKey.wasPressedThisFrame ?? false)) CloseMenu();
                else if (keyboard?.digit1Key.wasPressedThisFrame ?? false) SelectStop(1);
                else if (keyboard?.digit2Key.wasPressedThisFrame ?? false) SelectStop(2);
                else if (keyboard?.digit3Key.wasPressedThisFrame ?? false) SelectStop(3);
                return;
            }
            if (keyboard?.eKey.wasPressedThisFrame ?? false) OpenMenu();
        }
        private void OpenMenu()
        {
            if (boarding || !nearby || player == null || !player.enabled || player.ActionLocked ||
                GameFlowUI.IsBlockingGameplay || Time.timeScale <= 0 || Time.unscaledTime - enteredSceneAt < .4f) return;
            var health = player.GetComponent<PlayerHealth2D>();
            if (health != null && health.IsDefeated) return;
            if ((SceneReferences.Find<HomeStation2D>()?.IsOpen ?? false) || (SceneReferences.Find<MagicalTree2D>()?.IsOpen ?? false)) return;
            selectedStop = BusDestinationMenu.Available(3,runState)?3:
                BusDestinationMenu.Available(2,runState)?2:BusDestinationMenu.Available(1,runState)?1:0;
            message = null; movementWasEnabled = player.enabled;
            menuOpen = true; player.enabled = false; GameFeedback.Play("open");
        }
        private void CloseMenu()
        {
            if (menuOpen && player != null && movementWasEnabled)
            {
                var health = player.GetComponent<PlayerHealth2D>();
                if (health == null || !health.IsDefeated) player.enabled = true;
            }
            menuOpen = false;
        }
        private void OnDisable() => CloseMenu();
        private void SelectStop(int stop)
        {
            if (!BusDestinationMenu.CanSelect(stop, runState)) return;
            selectedStop = stop;
            message = null;
        }
        private void TravelSelected()
        {
            if (!BusDestinationMenu.Available(selectedStop, runState)) return;
            Board(BusDestinationMenu.SceneFor(selectedStop));
        }
        private void Board(string sceneName)
        {
            int stop = sceneName == "PrototypeMap" ? 1 : sceneName == "PrototypeMap2" ? 2 : sceneName == "FinalBoss" ? 3 : 0;
            if (boarding || !menuOpen || !nearby || !Application.isFocused || GameFlowUI.IsBlockingGameplay ||
                !BusDestinationMenu.Available(stop, runState)) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                message = "This destination is unavailable. Choose another route.";
                GameFeedback.Notify(message); return;
            }
            if (stop == 1 || stop == 2) CleanupRunSeed.NewVisit(sceneName);
            boarding = true; CloseMenu();
            var journey=GetComponent<HomeBusJourney2D>();
            if(journey!=null)
            {
                if(!journey.Begin(player,sceneName,success=>{if(!success)boarding=false;}))boarding=false;
            }
            else if(!TravelTransitionUI.Begin(sceneName))boarding=false;
        }
        private void OnGUI()
        {
            if (GameFlowUI.IsBlockingGameplay) return;
            var matrix = GUI.matrix; var color = GUI.color; int depth = GUI.depth;
            float scale = Mathf.Max(.01f, Mathf.Min(Screen.width / 1280f, Screen.height / 800f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            try
            {
                if (menuOpen)
                {
                    GUI.depth = -50;
                    BusDestinationMenu.Draw(runState, selectedStop, SelectStop, TravelSelected, CloseMenu, message);
                    return;
                }
                float centre = Screen.width / scale / 2;
                var camera = Camera.main;
                if (camera != null && nearby)
                {
                    var point = camera.WorldToScreenPoint(transform.position);
                    if (point.z > 0)
                    {
                        var label = new Rect(point.x / scale - 70, (Screen.height - point.y) / scale - 66, 140, 28);
                        PixelUITheme.Panel(label); GameLocalization.Label(label, "BUS STOP", PixelUITheme.Label(17, true, TextAnchor.MiddleCenter));
                    }
                }
                if (nearby && !boarding && PixelUITheme.Button(new Rect(centre - 200, Screen.height / scale - 84, 400, 48), "Choose destination (E)", 22)) OpenMenu();
            }
            finally { GUI.matrix = matrix; GUI.color = color; GUI.depth = depth; }
        }
    }
}
