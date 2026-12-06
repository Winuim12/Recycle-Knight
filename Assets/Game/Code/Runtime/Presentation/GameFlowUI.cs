using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RecycleKnight.Prototype
{
    [DefaultExecutionOrder(-1000)]
    public sealed class GameFlowUI : MonoBehaviour
    {
        private static GameFlowUI instance;
        private readonly HashSet<string> introductions = new HashSet<string>();
        private bool paused, story, victory, confirmNew, confirmLeave;
        private bool victoryPending;
        private float victoryAt;
        private string page = "main";
        private string storyText;
        private string saveMessage;
        private bool newCampaignUnavailable;
        private bool canContinue;
        private bool showCreditsAtTitle;
        private float volume;
        private Texture2D titleBackground;
        private bool selectedFemale;
        public static bool SuppressStory;
        public static bool IsTitle => SceneManager.GetActiveScene().name == "TitleMenu";
        public static bool IsApplicationMenuOpen => QuestDialogueUI.IsOpen || OpeningComicUI.IsOpen || EndingComicUI.IsOpen || TravelTransitionUI.IsLoading || instance != null &&
            (IsTitle || instance.paused || instance.story || instance.victory || instance.victoryPending);
        public static bool IsBlockingGameplay => QuestOneController.CinematicActive || IsApplicationMenuOpen || HomeBusJourney2D.IsActive || PlayerInventoryUI.IsOpen || CraftingStation2D.AnyOpen || AutosorterStation2D.AnyOpen || PlayerInventoryUI.ConsumedInputThisFrame;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { instance = null; SuppressStory = false; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            if (instance == null) new GameObject("Game Application").AddComponent<GameFlowUI>();
        }

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            volume = PlayerPrefs.GetFloat("RecycleKnight.Volume", 0.65f);
            AudioListener.volume = volume;
            titleBackground=GameAssets.Load<Texture2D>("UI/TitleTravel/Title-Background-v2")??GameAssets.Load<Texture2D>("UI/TitleTravel/Title-Background-v1");
            if(GetComponent<OpeningComicUI>()==null)gameObject.AddComponent<OpeningComicUI>();
            if(GetComponent<EndingComicUI>()==null)gameObject.AddComponent<EndingComicUI>();
            if(GetComponent<QuestDialogueUI>()==null)gameObject.AddComponent<QuestDialogueUI>();
            if(GetComponent<QuestOneController>()==null)gameObject.AddComponent<QuestOneController>();
            SceneManager.sceneLoaded += SceneLoaded;
            RefreshContinue();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= SceneLoaded;
            if (instance == this) { instance = null; Time.timeScale = 1f; }
        }

        private void SceneLoaded(Scene scene, LoadSceneMode mode)
        {
            paused = story = victory = victoryPending = confirmLeave = confirmNew = false;
            page = "main";
            newCampaignUnavailable = false;
            Time.timeScale = 1f;
            if (scene.name == "TitleMenu")
            {
                page = showCreditsAtTitle ? "credits" : "main";
                showCreditsAtTitle = false;
                RefreshContinue();
                return;
            }
            // Scene-entry introductions are handled by the quest/dialogue system.
            GameFeedback.Notify(scene.name == "HCMUTHome" ? HomeObjective() : "Esc: pause / controls");
        }

        private static string HomeObjective()
        {
            var state = PrototypeRunState.GetOrCreate();
            return state.BossDefeated ? "The city is cleaner. Thank you for volunteering!" :
                state.Map2Completed ? "Final destination unlocked. Prepare, then take the bus." :
                state.Map1Completed ? "Map 2 unlocked. Sort your bag or continue at the bus." :
                "Approach the bus to begin Map 1.";
        }

        private void RefreshContinue()
        {
            canContinue = GameSave.TryLoad(out _, out saveMessage);
        }

        private void Update()
        {
            if(QuestDialogueUI.IsOpen||QuestOneController.CinematicActive||OpeningComicUI.IsOpen||EndingComicUI.IsOpen||TravelTransitionUI.IsLoading||HomeBusJourney2D.IsActive)return;
            if(victoryPending&&Time.unscaledTime>=victoryAt){victoryPending=false;victory=true;}
            if(victoryPending)return;
            var keyboard = Keyboard.current;
            if (!Application.isFocused || keyboard == null) return;
            if(victory&&keyboard.eKey.wasPressedThisFrame){BeginEnding();return;}
            if (story && (keyboard.enterKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame))
            { story = false; PlayerInventoryUI.SuppressForFrame(); return; }
            if (keyboard.escapeKey.wasPressedThisFrame && !story && !victory)
            {
                if (PlayerInventoryUI.IsOpen || CraftingStation2D.AnyOpen || AutosorterStation2D.AnyOpen || PlayerInventoryUI.ConsumedInputThisFrame) return;
                var station = SceneReferences.Find<HomeStation2D>();
                var bus = SceneReferences.Find<HomeBusStop2D>();
                var tree = SceneReferences.Find<MagicalTree2D>();
                if ((station != null && station.IsOpen) || (bus != null && bus.IsMenuOpen) || (tree != null && tree.IsOpen)) return;
                if (IsTitle) { page = "main"; confirmNew = false; }
                else if (page != "main") page = "main";
                else SetPause(!paused);
            }
            if (!IsBlockingGameplay && SceneManager.GetActiveScene().name == "HCMUTHome" && keyboard.fKey.wasPressedThisFrame)
            {
                var player = SceneReferences.Find<PlayerMovement2D>();
                var friend = GameObject.Find("Student Friend");
                if (player != null && friend != null && Vector2.Distance(player.transform.position, friend.transform.position) < 2.2f)
                {
                    story = true;
                    storyText = "A friend from the volunteer group\n\n" + HomeObjective() +
                        "\n\nOther Waste earns Cleanup Points. Recyclables improve your tool. Organic treatment provides healing. Hazardous items go to a separate safe point for protective progress.\n\nYou can travel without upgrading. Take care out there.";
                }
            }
        }

        public static void SetPause(bool value)
        {
            if (instance == null) return;
            instance.paused = value;
            instance.page = "main";
            instance.confirmLeave = false;
            Time.timeScale = value ? 0f : 1f;
        }

        public static void GoHome()
        {
            PrototypeRunState.GetOrCreate().EndEquipmentRun();
            PrototypeRunState.GetOrCreate().Save();
            Time.timeScale = 1f;
            TravelTransitionUI.Begin("HCMUTHome");
        }

        public static void MarkVictory()
        {
            if (instance == null || SceneManager.GetActiveScene().name != "FinalBoss") return;
            if(SceneReferences.Find<BossArena2D>()!=null)
            {instance.victoryPending=true;instance.victoryAt=Time.unscaledTime+2.2f;}
            else instance.victory = true;
            Time.timeScale = 0f;
        }

        private static void BeginEnding()
        {
            if(instance==null||!instance.victory||instance.victoryPending||PlayerInventoryUI.ConsumedInputThisFrame)return;
            PlayerInventoryUI.SuppressForFrame();EndingComicUI.Show(true);
        }

        #if UNITY_EDITOR
        public static void PrepareVerification()
        {
            OpeningComicUI.CloseForVerification();
            EndingComicUI.Cancel();
            SuppressStory = true;
            if (instance != null) instance.paused = instance.story = instance.victory = instance.victoryPending = false;
            Time.timeScale = 1f;
        }
        #endif

        private void StartCampaign(bool resume)
        {
            if (!IsTitle || confirmNew || OpeningComicUI.IsOpen || EndingComicUI.IsOpen || TravelTransitionUI.IsLoading) return;
            if (resume)
            {
                if (!GameSave.TryLoad(out var save, out saveMessage)) { RefreshContinue(); return; }
                PrototypeRunState.GetOrCreate().Restore(save);
                Time.timeScale = 1f;
                TravelTransitionUI.Begin("HCMUTHome");
                return;
            }

            bool female = selectedFemale;
            newCampaignUnavailable = !Application.CanStreamedLevelBeLoaded("HCMUTHome") ||
                !OpeningComicUI.Show(() => CommitNewCampaign(female));
        }

        private void CommitNewCampaign(bool female)
        {
            if (!isActiveAndEnabled || !IsTitle || TravelTransitionUI.IsLoading) return;
            PrototypeRunState.GetOrCreate().NewCampaign(female);
            introductions.Clear();
            Time.timeScale = 1f;
            TravelTransitionUI.Begin("HCMUTHome");
        }

        private void CreditsAndTitle()
        {
            showCreditsAtTitle = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene("TitleMenu");
        }

        private void OnApplicationQuit() { if (!IsTitle) PrototypeRunState.GetOrCreate().Save(); }

        private void OnGUI()
        {
            if(QuestDialogueUI.IsOpen||OpeningComicUI.IsOpen||EndingComicUI.IsOpen||TravelTransitionUI.IsLoading)return;
            if(IsTitle){DrawTitle();return;}
            if (!IsApplicationMenuOpen || victoryPending) return;
            GUI.depth = -100;
            var matrix = GUI.matrix;
            var color = GUI.color;
            var scale = Mathf.Max(0.01f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var width = Screen.width / scale;
            var height = Screen.height / scale;
            GUI.color = new Color(0,0,0,.55f);
            GUI.DrawTexture(new Rect(0f, 0f, width, height), Texture2D.whiteTexture);
            GUI.color = color;
            var panel = new Rect(width / 2f - 330f, height / 2f - 245f, 660f, 490f);
            PixelUITheme.Panel(panel);
            var heading=PixelUITheme.Label(27,true,TextAnchor.MiddleCenter);
            var text=PixelUITheme.Label(17);
            GameLocalization.Label(new Rect(panel.x + 25f, panel.y + 18f, 610f, 45f),
                victory ? "THE CITY CAN BREATHE AGAIN" : story ? "RECYCLE KNIGHT" :
                IsTitle ? "RECYCLE KNIGHT" : "PAUSED", heading);

            if (story)
            {
                GameLocalization.Label(new Rect(panel.x + 35f, panel.y + 84f, 590f, 305f), storyText, text);
                if (Button(panel, 410f, "Continue (E / Enter)")) story = false;
            }
            else if (victory)
            {
                GameLocalization.Label(new Rect(panel.x + 35f, panel.y + 90f, 590f, 220f),
                    "Together, the HCMUT volunteer group cleared both cleanup areas and defeated the giant waste spirit.\n\nEvery small act of collection and careful sorting made the difference. The city still needs care, and now the team is ready.\n\nCampaign complete. Your progress has been saved.", text);
                if (Button(panel, 340f, "See the ending (E)")) BeginEnding();
            }
            else if (confirmNew || confirmLeave)
            {
                GameLocalization.Label(new Rect(panel.x + 40f, panel.y + 120f, 580f, 140f), confirmNew ?
                    "Start a new campaign? This replaces your saved campaign progress." :
                    "Return to title? Banked progress is saved. The unfinished map and its unsorted pickups will reset.", text);
                if (Button(panel, 300f, "Confirm"))
                {
                    if (confirmNew) StartCampaign(false);
                    else { PrototypeRunState.GetOrCreate().Save(); Time.timeScale = 1f; SceneManager.LoadScene("TitleMenu"); }
                }
                if (Button(panel, 365f, "Cancel")) confirmNew = confirmLeave = false;
            }
            else if (page == "controls")
            {
                GameLocalization.Label(new Rect(panel.x + 35f, panel.y + 90f, 590f, 300f),
                    "WASD  -  Move\nRight mouse  -  Collect nearby trash with the grabber\nSpace / Left mouse  -  Swing in your last movement direction\nE  -  Bus, collection station, completed-map return\n1 / 2 / 3  -  Select an unlocked bus destination; click Travel\nH  -  Heal with an organic treatment charge\nF  -  Talk near the student group at home\nLeft mouse drag  -  Sort an item into a labeled bin\nEsc  -  Close an interaction or pause\n\nClear every enemy AND every waste item before returning.", text);
                if (Button(panel, 410f, "Back")) page = "main";
            }
            else if (page == "settings")
            {
                DrawSettings(new Rect(panel.x+45,panel.y+104,570,36));
            }
            else if (page == "credits")
            {
                GameLocalization.Label(new Rect(panel.x + 35f, panel.y + 100f, 590f, 240f),
                    "Recycle Knight\nA Unity game-programming assignment prototype\n\nSetting: HCMUT student environmental volunteers\nDesign: supplied Game Design Document\nPrototype visuals and audio: generated in project code\n\nThank you for playing and caring for the environment.", text);
                if (Button(panel, 410f, "Back")) page = "main";
            }
            else
            {
                if (IsTitle)
                {
                    GameLocalization.Label(new Rect(panel.x + 35f, panel.y + 67f, 590f, 35f), "Collect. Sort. Prepare. Restore.", text);
                    if (Button(panel, 115f, "New Game")) { if (canContinue) confirmNew = true; else StartCampaign(false); }
                    var enabled = GUI.enabled;
                    GUI.enabled = enabled && canContinue;
                    if (Button(panel, 171f, "Continue")) StartCampaign(true);
                    GUI.enabled = enabled;
                }
                else
                {
                    if (Button(panel, 115f, "Resume")) SetPause(false);
                    if (Button(panel, 171f, "Return to title")) confirmLeave = true;
                }
                if (Button(panel, 227f, "Controls")) page = "controls";
                if (Button(panel, 283f, "Settings")) page = "settings";
                if (Button(panel, 339f, "Credits")) page = "credits";
                if (Button(panel, 395f, "Quit"))
                {
                    #if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
                    #else
                    Application.Quit();
                    #endif
                }
                GameLocalization.Label(new Rect(panel.x + 30f, panel.y + 448f, 600f, 30f),
                    GameSave.LastError ?? saveMessage ?? "Progress saves when you return, sort, upgrade, or spend a resource.",PixelUITheme.Label(13));
            }
            GUI.color = color;
            GUI.matrix = matrix;
        }

        private static bool Button(Rect panel, float y, string text)
        {
            return PixelUITheme.Button(new Rect(panel.x+100f,panel.y+y,460f,42f),text,18);
        }

        private void DrawTitle()
        {
            var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;bool enabled=GUI.enabled;
            try
            {
                GUI.depth=-100;GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;
                PixelUITheme.Fill(new Rect(0,0,Screen.width,Screen.height),new Color32(18,26,34,255));
                float scale=Mathf.Max(.01f,Mathf.Min(Screen.width/960f,Screen.height/540f));
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-960*scale)*.5f,(Screen.height-540*scale)*.5f,0),Quaternion.identity,Vector3.one*scale);
                if(titleBackground!=null)GUI.DrawTexture(new Rect(0,0,960,540),titleBackground,ScaleMode.ScaleToFit);
                else GameLocalization.Label(new Rect(180,50,600,80),"RECYCLE KNIGHT",PixelUITheme.Label(48,true,TextAnchor.MiddleCenter));
                if(page=="main"&&!confirmNew)
                {
                    if(PixelUITheme.Button(new Rect(390,230,180,46),"Start Game",22))
                    {selectedFemale=false;newCampaignUnavailable=false;if(canContinue)confirmNew=true;else page="character";}
                    GUI.enabled=enabled&&canContinue;
                    if(PixelUITheme.Button(new Rect(390,288,180,46),"Continue",22))StartCampaign(true);
                    GUI.enabled=enabled;
                    if(PixelUITheme.Button(new Rect(390,346,180,46),"Settings",22))page="settings";
                    if(PixelUITheme.Button(new Rect(390,404,180,46),"Quit",22))
                    {
                        #if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying=false;
                        #else
                        Application.Quit();
                        #endif
                    }
                    if(PixelUITheme.Button(new Rect(276,495,130,28),"Controls",16))page="controls";
                    if(PixelUITheme.Button(new Rect(414,495,140,28),"Opening Comic",15))OpeningComicUI.Show();
                    if(PixelUITheme.Button(new Rect(562,495,130,28),"Credits",16))page="credits";
                    if(!canContinue||!string.IsNullOrEmpty(GameSave.LastError))
                    {
                        PixelUITheme.Panel(new Rect(298,458,364,29));
                        GameLocalization.Label(new Rect(306,461,348,22),GameSave.LastError??"No saved campaign to continue",PixelUITheme.Label(13,false,TextAnchor.MiddleCenter));
                    }
                    return;
                }
                var panel=new Rect(205,202,550,310);PixelUITheme.Panel(panel);
                GameLocalization.Label(new Rect(225,216,510,36),confirmNew?"Start a new campaign?":page=="character"?"CHOOSE YOUR CHARACTER":page=="settings"?"SETTINGS":page=="controls"?"CONTROLS":"CREDITS",PixelUITheme.Label(25,true,TextAnchor.MiddleCenter));
                if(confirmNew)
                {
                    GameLocalization.Label(new Rect(239,273,482,84),"This replaces your saved campaign progress. Continue keeps your existing campaign.",PixelUITheme.Label(20));
                    if(PixelUITheme.Button(new Rect(239,419,226,48),"Choose Character",20)){confirmNew=false;page="character";}
                    if(PixelUITheme.Button(new Rect(495,419,226,48),"Cancel",20))confirmNew=false;
                }
                else if(page=="character")
                {
                    PixelUITheme.Slot(new Rect(264,260,170,123));PixelUITheme.Slot(new Rect(526,260,170,123));
                    StudentCharacterPreview.Draw(new Rect(274,265,150,113),false);
                    StudentCharacterPreview.Draw(new Rect(536,265,150,113),true);
                    if(PixelUITheme.Button(new Rect(239,386,226,34),"Male student",16,!selectedFemale))selectedFemale=false;
                    if(PixelUITheme.Button(new Rect(495,386,226,34),"Female student",16,selectedFemale))selectedFemale=true;
                    if(PixelUITheme.Button(new Rect(239,439,226,44),"Start Game",20))StartCampaign(false);
                    if(PixelUITheme.Button(new Rect(495,439,226,44),"Back",20))page="main";
                    if(newCampaignUnavailable)
                        GameLocalization.Label(new Rect(239,485,482,20),"New game is unavailable. Try again.",
                            PixelUITheme.Label(14,true,TextAnchor.MiddleCenter));
                }
                else if(page=="settings")
                {
                    DrawSettings(new Rect(239,260,482,36));
                }
                else
                {
                    string body=page=="controls"?
                        "WASD: move   |   Left click / Space: attack\nRight click: collect nearby trash\nE: interact / return; inventory at school only\n1 / 2 / 3: select bus destination   |   Click Travel to board\nDrag items to sort or prepare crafting\nEsc: close or pause":
                        "Recycle Knight\nA Unity game-programming assignment\nHCMUT environmental volunteers\nOriginal game artwork and generated pixel art\n\nThank you for playing!";
                    GameLocalization.Label(new Rect(235,267,490,167),body,PixelUITheme.Label(18));
                    if(PixelUITheme.Button(new Rect(339,454,282,38),"Back",20))page="main";
                }
            }
            finally{GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;GUI.enabled=enabled;}
        }
        private void DrawSettings(Rect row)
        {
            float next = DrawVolume(row, "Master volume", volume);
            if (!Mathf.Approximately(next, volume))
            {
                volume = next;
                AudioListener.volume = volume;
                PlayerPrefs.SetFloat("RecycleKnight.Volume", volume);
            }
            row.y += 42;
            DrawAudioChannel(row, "Sound effects", GameFeedback.SfxVolume, GameFeedback.SfxMuted, GameFeedback.SetSfx);
            row.y += 42;
            DrawAudioChannel(row, "Music", GameFeedback.MusicVolume, GameFeedback.MusicMuted, GameFeedback.SetMusic);
            row.y += 46;
            DrawLanguageOptions(row);
            row.y += 54;
            float buttonWidth = (row.width - 12) / 2;
            if (PixelUITheme.Button(new Rect(row.x,row.y,buttonWidth,row.height),
                Screen.fullScreen ? "Fullscreen: On" : "Fullscreen: Off", 18))
                Screen.fullScreen = !Screen.fullScreen;
            if (PixelUITheme.Button(new Rect(row.xMax-buttonWidth,row.y,buttonWidth,row.height), "Back", 18))
            {
                PlayerPrefs.Save();
                page = "main";
            }
        }

        private static float DrawVolume(Rect row, string label, float value)
        {
            GameLocalization.Label(new Rect(row.x,row.y,147,row.height),label,
                PixelUITheme.Label(17,true,TextAnchor.MiddleLeft));
            float next = GUI.HorizontalSlider(new Rect(row.x+151,row.y+11,row.width-294,20),value,0f,1f);
            GUI.Label(new Rect(row.xMax-139,row.y,50,row.height),Mathf.RoundToInt(next*100)+"%",
                PixelUITheme.Label(16,false,TextAnchor.MiddleRight));
            return next;
        }

        private static void DrawAudioChannel(Rect row, string label, float volume, bool muted,
            System.Action<float,bool> apply)
        {
            float next = DrawVolume(row,label,volume);
            bool toggle = PixelUITheme.Button(new Rect(row.xMax-80,row.y+2,80,row.height-4),
                muted ? "Unmute" : "Mute", 15, muted);
            if (toggle || !Mathf.Approximately(next,volume)) apply(next,muted^toggle);
        }

        private static void DrawLanguageOptions(Rect row)
        {
            const float labelWidth = 140, gap = 8;
            float buttonWidth = (row.width - labelWidth - 2 * gap) / 2;
            GUI.Label(new Rect(row.x, row.y, labelWidth, row.height),
                GameLocalization.Text("settings.language", "Language"), PixelUITheme.Label(19, true, TextAnchor.MiddleLeft));
            float x = row.x + labelWidth + gap;
            if (PixelUITheme.Button(new Rect(x, row.y, buttonWidth, row.height), "English", 17,
                GameLocalization.Language == GameLanguage.English))
                GameLocalization.SetLanguage(GameLanguage.English);
            if (PixelUITheme.Button(new Rect(x + buttonWidth + gap, row.y, buttonWidth, row.height), "Tiếng Việt", 17,
                GameLocalization.Language == GameLanguage.Vietnamese))
                GameLocalization.SetLanguage(GameLanguage.Vietnamese);
        }
    }
}



