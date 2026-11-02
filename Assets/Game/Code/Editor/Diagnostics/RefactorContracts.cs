using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using RecycleKnight.Prototype;

// Maintained contracts for the reorganized game. Historical one-off checks are archived separately.
[InitializeOnLoad]
public static class RefactorContracts
{
    const string Key="RecycleKnight.RefactorContracts";
    static readonly string[] Scenes={"HCMUTHome","PrototypeMap","PrototypeMap2","FinalBoss"};
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static int index,checks,readyFrame;static bool running;static double deadline;
    static readonly List<string> receipt=new List<string>();
    static RefactorContracts()
    {
        EditorApplication.update+=Tick;
        EditorApplication.playModeStateChanged+=s=>
        {
            if(!SessionState.GetBool(Key,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode){index=checks=0;receipt.Clear();running=true;Load();}
            if(s==PlayModeStateChange.EnteredEditMode){SessionState.SetBool(Key,false);running=false;Application.runInBackground=SessionState.GetBool(Key+".Background",false);}
        };
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Isolate()
    {
        if(!SessionState.GetBool(Key,false))return;
        RecyclingDebugTools.BeginIsolatedSession();GameFlowUI.PrepareVerification();
        var g=PrototypeRunState.GetOrCreate().Guidance;g.arrived=g.briefed=g.tutorialDone=true;
    }
    public static string Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first.");
        if(SceneManager.GetActiveScene().isDirty)throw new Exception("Save authored scene first.");
        Directory.CreateDirectory("docs/reports/project-refactor-2026-11-02");
        File.WriteAllText("docs/reports/project-refactor-2026-11-02/contracts.txt","Pending isolated contracts.\n");
        SessionState.SetBool(Key+".Background",Application.runInBackground);Application.runInBackground=true;
        SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;return "Started isolated refactor contracts.";
    }
    static void Load()
    {
        GameFlowUI.PrepareVerification();SceneManager.LoadScene(Scenes[index]);readyFrame=Time.frameCount+8;
        deadline=EditorApplication.timeSinceStartup+90;
    }
    static void Require(bool ok,string message){checks++;if(!ok)throw new Exception(Scenes[index]+": "+message);}
    static void Tick()
    {
        if(!running||!EditorApplication.isPlaying)return;
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Scene contract timeout.");
            if(SceneManager.GetActiveScene().name!=Scenes[index]||Time.frameCount<readyFrame){EditorApplication.QueuePlayerLoopUpdate();return;}
            GameFlowUI.PrepareVerification();QuestDialogueUI.Cancel();Time.timeScale=0;
            var scene=SceneManager.GetActiveScene();var player=SceneReferences.Find<PlayerMovement2D>();
            Require(player!=null&&player.gameObject.scene==scene,"scene-local player cache");
            Require(player.GetComponent<ModularStudentRig2D>()!=null,"modular player preserved");
            var map=UnityEngine.Object.FindAnyObjectByType<MiniMapHUD2D>();
            Require(map!=null&&map.GetType().GetField("terrain",Private).GetValue(map)!=null,"minimap terrain");
            Require((Scene)map.GetType().GetField("scene",Private).GetValue(map)==scene,"minimap scene binding");
            int count=0;foreach(var enemy in SceneActors.Enemies)if(enemy!=null&&enemy.gameObject.scene==scene)count++;
            int expected=0;foreach(var enemy in UnityEngine.Object.FindObjectsByType<TargetHealth2D>())if(enemy.gameObject.scene==scene)expected++;
            Require(count==expected,"registered enemies match actual scene");
            count=0;foreach(var item in SceneActors.Waste)if(item!=null&&item.gameObject.scene==scene)count++;
            expected=0;foreach(var item in UnityEngine.Object.FindObjectsByType<WasteItem2D>())if(item.gameObject.scene==scene)expected++;
            Require(count==expected,"registered trash matches actual scene");
            if(index==0){Services();Economy();Generation();Reinforcements(player);}
            receipt.Add("PASS "+Scenes[index]+" scene/cache/actor/minimap contracts");
            if(++index<Scenes.Length){Time.timeScale=1;Load();return;}
            receipt.Add("PASS total assertions="+checks);Finish();
        }
        catch(Exception e){receipt.Add("FAIL "+e);Finish();}
    }
    static void Services()
    {
        var scene=SceneManager.CreateScene("Cache contract isolated scene");
        var host=new GameObject("cache contract");SceneManager.MoveGameObjectToScene(host,scene);
        var collider=host.AddComponent<BoxCollider2D>();
        Require(SceneReferences.Find<BoxCollider2D>(scene)==collider,"explicit scene lookup");
        int before=SceneReferences.SearchCount;
        for(int i=0;i<10000;i++)Require(SceneReferences.Find<BoxCollider2D>(scene)==collider,"cache repeated result");
        Require(SceneReferences.SearchCount==before,"10000 cache hits without a global search");
        UnityEngine.Object.DestroyImmediate(host);
        host=new GameObject("cache replacement");SceneManager.MoveGameObjectToScene(host,scene);collider=host.AddComponent<BoxCollider2D>();
        Require(SceneReferences.Find<BoxCollider2D>(scene)==collider,"destroy/replacement invalidation");
        Require(SceneReferences.Find<SphereCollider>(scene)==null,"missing component");
        var sphere=host.AddComponent<SphereCollider>();SceneReferences.Register(sphere);
        Require(SceneReferences.Find<SphereCollider>(scene)==sphere,"same-frame dynamic registration after miss");
        UnityEngine.Object.DestroyImmediate(host);SceneManager.UnloadSceneAsync(scene);
        var art=GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt");
        Require(art!=null&&art==GameAssets.Load<ModularStudentRigArt>("Characters/ModularStudentRigArt"),"resource cache identity");
        Require(GameAssets.Load<Texture2D>("intentionally-missing-contract")==null,"missing resources remain nullable");

        var player=SceneReferences.Find<PlayerMovement2D>();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<5000;i++)UnityEngine.Object.FindAnyObjectByType<PlayerMovement2D>();
        timer.Stop();double native=timer.Elapsed.TotalMilliseconds;
        SceneReferences.Find<PlayerMovement2D>();timer.Restart();
        for(int i=0;i<5000;i++)SceneReferences.Find<PlayerMovement2D>();
        timer.Stop();receipt.Add("LOOKUP benchmark 5000 calls: native="+native.ToString("F3")+"ms cached="+timer.Elapsed.TotalMilliseconds.ToString("F3")+"ms; microbenchmark, not whole-game FPS.");
    }
    static CampaignSave Fresh()=>new CampaignSave{points=1000,guidance=new QuestOneProgress{version=1,arrived=true,briefed=true,tutorialDone=true}};
    static void Economy()
    {
        var state=PrototypeRunState.GetOrCreate();var original=state.Capture();
        try
        {
            foreach(var recipe in CraftingRecipes.Forge)
            {
                state.Restore(Fresh());if(recipe.knowledgeCost>0)Require(state.TryLearnRecipe(recipe.id),"learn "+recipe.id);
                for(int i=0;i<4;i++)if(recipe.cost[i]>0)state.Inventory.Add(CraftingRecipes.MaterialIds[i],CraftingRecipes.MaterialNames[i],"material",recipe.cost[i]);
                Require(state.TryForgeRecipe(recipe.id),"forge "+recipe.id);
                Require(state.Inventory.Quantity(recipe.id,recipe.kind)==1,"single forge output");
                for(int i=0;i<4;i++)Require(state.Inventory.Quantity(CraftingRecipes.MaterialIds[i],"material")==0,"exact ingredient debit");
                Require(!state.TryForgeRecipe(recipe.id),"reject insufficient ingredients");
            }
            var save=Fresh();save.map1=true;save.guidance.specialistQuestStep=5;save.guidance.craftingQuestStep=4;save.guidance.autosorterQuestStep=1;
            state.Restore(save);var machine=CraftingRecipes.Find("autosorting-machine");
            for(int i=0;i<4;i++)state.Inventory.Add(CraftingRecipes.MaterialIds[i],CraftingRecipes.MaterialNames[i],"material",machine.cost[i]);
            int points=state.CleanupPoints;
            Require(state.TryAcceptAutosorterQuestMaterials(),"Q6 material acceptance");
            Require(!state.TryAcceptAutosorterQuestMaterials()&&state.CleanupPoints==points,"no duplicate charge/no point fee");
            state.Guidance.autosorterQuestStep=3;Require(state.CompleteAutosorterQuestConstruction()&&state.AutosorterBuilt,"Q6 construction milestone");
            save=Fresh();save.treeRestored=true;save.treeFertilizerApplications=9;save.fertilizer=2;state.Restore(save);
            Require(state.TryFertilizeTree()&&state.DiamondTree&&state.DiamondApples==1,"tenth fertilizer diamond reward");
            Require(state.TryFertilizeTree()&&state.DiamondApples==2&&state.Fertilizer==0,"repeat diamond reward");
            int bonus=state.AppleHealthBonus;Require(state.TryConsumeDiamondApple()&&state.AppleHealthBonus==bonus+5,"permanent diamond health");
            state.Restore(Fresh());state.Inventory.Add("recycled-plastic","Recycled plastic","material",2000);
            var slots=InventoryViewData.Backpack(state);int stacks=0,sum=0;
            foreach(var slot in slots)if(slot.icon=="recycled-plastic"){stacks++;sum+=slot.count;Require(slot.count<=999,"stack cap");}
            Require(stacks==3&&sum==2000,"stack overflow conservation");
            foreach(var armor in new[]{"plastic-armor","metal-armor","energy-armor"})
            {
                state.Restore(Fresh());state.Inventory.Add(armor,armor,"armor",1);
                var item=state.Inventory.Items[0];Require(state.TryEquipItem(item.Key,"armor"),"equip armor");state.BeginEquipmentRun();
                int capacity=EquipmentRules.Armor(armor);
                for(int i=0;i<capacity;i++)Require(state.TryBlockWithEquipment(),"armor charge");
                Require(!state.TryBlockWithEquipment(),"armor exhausted");state.EndEquipmentRun();Require(state.EquippedArmorRemaining==capacity,"run-end armor refill");
            }
            state.Restore(Fresh());state.Guidance.briefed=false;Require(!BusDestinationMenu.Available(1,state),"Q1 travel locked");
            state.Guidance.briefed=true;Require(BusDestinationMenu.Available(1,state),"Q1 complete travel unlock");
            save=Fresh();save.map1=true;save.guidance.specialistQuestStep=5;save.guidance.craftingQuestStep=4;state.Restore(save);
            Require(state.Map2Available,"Map2 unlocked when Q6 available");
            save.map2=true;state.Restore(save);Require(!BusDestinationMenu.Available(3,state),"boss needs An briefing");
            state.Guidance.bossUnlocked=true;Require(BusDestinationMenu.Available(3,state),"boss briefing gate");
            var saved=JsonUtility.ToJson(state.Capture());state.Restore(JsonUtility.FromJson<CampaignSave>(saved));Require(state.Map2Completed&&state.Guidance.bossUnlocked,"save roundtrip");
        }
        finally{state.Restore(original);state.Save();}
    }
    static void Generation()
    {
        foreach(string destination in new[]{"PrototypeMap","PrototypeMap2"})for(int seed=1701;seed<1717;seed++)
        {
            var config=new ProceduralCleanupConfig();config.ApplyDistribution(destination);
            var map=ProceduralCleanupLayout.Generate(seed,config);bool second=destination=="PrototypeMap2";
            Require(map.Waste.Count>=(second?15:10)&&map.Waste.Count<=(second?20:15),"ground count range");
            Require(map.Enemies.Count==(second?6:5),"enemy total");
            int ranged=0,drops=0;
            foreach(var kind in map.EnemyKinds)if(kind==CleanupEnemyKind.Ranged)ranged++;
            Require(ranged==(second?3:0),"enemy composition");
            foreach(var batch in map.EnemyDrops){Require(batch.Length>=(second?2:1)&&batch.Length<=(second?4:2),"drop count");foreach(var item in batch){Require(second||item!=WasteCategory.Hazardous,"Map1 drop category");drops++;}}
            foreach(var item in map.GroundCategories)Require(second||item!=WasteCategory.Hazardous,"Map1 ground category");
            Require(drops==map.TotalDrops,"pending-drop objective total");
        }
    }
    static void Reinforcements(PlayerMovement2D player)
    {
        var host=new GameObject("isolated summon contract");host.transform.position=new Vector3(212,212);
        host.AddComponent<SpriteRenderer>();var health=host.AddComponent<TargetHealth2D>();health.Configure(200);
        var summons=host.AddComponent<BossReinforcements2D>();
        var actor=new GameObject("isolated health contract");actor.AddComponent<SpriteRenderer>();actor.AddComponent<Rigidbody2D>();var playerHealth=actor.AddComponent<PlayerHealth2D>();
        var field=typeof(BossReinforcements2D).GetField("spawned",Private);
        try
        {
            var bounds=new Rect(200,200,24,24);
            summons.Tick(health,playerHealth,bounds);Require(((List<GameObject>)field.GetValue(summons)).Count==0,"no early summons");
            health.TakeDamage(50);summons.Tick(health,playerHealth,bounds);summons.Tick(health,playerHealth,bounds);
            Require(((List<GameObject>)field.GetValue(summons)).Count==2,"one melee wave at 75 percent");
            health.TakeDamage(100);summons.Tick(health,playerHealth,bounds);summons.Tick(health,playerHealth,bounds);
            var spawned=(List<GameObject>)field.GetValue(summons);Require(spawned.Count==4,"one ranged wave at 25 percent");
            foreach(var enemy in spawned)Require(enemy.GetComponent<TargetHealth2D>().MaximumHealth==20,"summon Map2 HP");
            summons.Clear();Require(spawned.Count==0,"summon cleanup");
        }
        finally{UnityEngine.Object.DestroyImmediate(host);UnityEngine.Object.DestroyImmediate(actor);}
    }
    static void Finish()
    {
        File.WriteAllLines("docs/reports/project-refactor-2026-11-02/contracts.txt",receipt);
        running=false;Time.timeScale=1;EditorApplication.isPlaying=false;
    }
}
