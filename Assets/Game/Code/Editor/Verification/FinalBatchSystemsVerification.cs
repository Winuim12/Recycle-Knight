using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using RecycleKnight.Prototype;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

[InitializeOnLoad]
public static class FinalBatchSystemsVerification
{
    const string Key="RK.FinalSystems",Dir="docs/reports/final-batch-2026-11-02/";
    const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static Stack<IEnumerator> work;static bool running;static int checks,frame;
    static readonly List<string> log=new List<string>();
    static PrototypeRunState S=>PrototypeRunState.GetOrCreate();
    static T Find<T>()where T:Component=>Object.FindAnyObjectByType<T>();
    static T Get<T>(object o,string field)=>(T)o.GetType().GetField(field,F).GetValue(o);
    static void Set(object o,string field,object value)=>o.GetType().GetField(field,F).SetValue(o,value);
    static object Call(object o,string method,params object[] args)=>o.GetType().GetMethod(method,F).Invoke(o,args);
    static FinalBatchSystemsVerification()
    {
        EditorApplication.update+=Tick;
        EditorApplication.playModeStateChanged+=s=>
        {
            if(!SessionState.GetBool(Key,false))return;
            if(s==PlayModeStateChange.EnteredPlayMode){work=new Stack<IEnumerator>();work.Push(All());running=true;frame=-1;}
            if(s==PlayModeStateChange.EnteredEditMode){running=false;SessionState.SetBool(Key,false);Application.runInBackground=SessionState.GetBool(Key+"bg",false);}
        };
    }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Isolate(){if(SessionState.GetBool(Key,false)){RecyclingDebugTools.BeginIsolatedSession();GameFlowUI.PrepareVerification();S.Guidance.arrived=S.Guidance.briefed=S.Guidance.tutorialDone=true;}}
    public static string Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Stop Play first");
        checks=0;log.Clear();Directory.CreateDirectory(Dir);SessionState.SetBool(Key+"bg",Application.runInBackground);SessionState.SetBool(Key,true);
        Application.runInBackground=true;EditorApplication.isPlaying=true;return "Started isolated live systems verification";
    }
    static void Tick()
    {
        if(!running||!EditorApplication.isPlaying)return;EditorApplication.QueuePlayerLoopUpdate();
        if(frame==Time.frameCount)return;frame=Time.frameCount;
        try{if(work.Count==0){Finish("PASS");return;}var i=work.Peek();if(!i.MoveNext()){work.Pop();return;}if(i.Current is IEnumerator child)work.Push(child);}
        catch(Exception e){Finish("FAIL "+e);}
    }
    static void Finish(string status){log.Add(status+" assertions="+checks);File.WriteAllLines(Dir+"systems.txt",log);running=false;Time.timeScale=1;EditorApplication.isPlaying=false;}
    static void Check(bool value,string message){checks++;if(!value)throw new Exception(message);}
    static void Note(string text){log.Add(text);File.WriteAllLines(Dir+"systems.txt",log);}
    static IEnumerator Delay(float seconds){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)yield return null;}
    static IEnumerator Load(string scene){SceneManager.LoadScene(scene);yield return Delay(.3f);GameFlowUI.PrepareVerification();QuestDialogueUI.Cancel();yield return null;}
    static void Move(Vector3 point){var p=Find<PlayerMovement2D>();p.transform.position=point;var b=p.GetComponent<Rigidbody2D>();b.position=point;b.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();}
    static void Equip(string id,string kind)
    {S.Inventory.Add(id,id,kind,1);var item=S.Inventory.Items.Last(x=>x.id==id);Check(S.TryEquipItem(item.Key,kind),"equip "+id);}
    static CampaignSave Fresh()=>new CampaignSave{map1=true,points=100,guidance=new QuestOneProgress{version=1,arrived=true,briefed=true,tutorialDone=true,companionParked=true,treeUnlocked=true,craftingUnlocked=true}};
    static IEnumerator All()
    {
        yield return Delay(.3f);Note("five-item autosort / duplicate record identities / capacity rejection");
        yield return Load("HCMUTHome");var batch=Fresh();batch.autosorterBuilt=true;batch.guidance.version=0;
        batch.bag=Enumerable.Range(0,7).Select(i=>new SavedWaste{id="duplicate",name="Used tissues",category=0}).ToArray();S.Restore(batch);
        var station=Find<HomeStation2D>();Check(station.OpenForGuide(),"autosort menu opens");
        Call(station,"AutoSortDisplayedBatch");Check(S.UnsortedCount==2,"first press sorts exactly five duplicate-ID records");
        Call(station,"AutoSortDisplayedBatch");Check(S.UnsortedCount==2,"same-frame repeat cannot consume replenished batch");
        yield return null;Call(station,"AutoSortDisplayedBatch");Check(S.UnsortedCount==0,"second press sorts remaining two");
        station.CloseForGuide();batch=Fresh();batch.autosorterBuilt=true;batch.points=1000000;batch.guidance.version=0;
        batch.bag=Enumerable.Range(0,5).Select(i=>new SavedWaste{id="blocked"+i,name="Used tissues",category=0}).ToArray();S.Restore(batch);
        yield return null;Check(station.OpenForGuide(),"capacity test menu opens");Call(station,"AutoSortDisplayedBatch");
        Check(S.UnsortedCount==5&&S.CleanupPoints==1000000,"capacity-blocked autosort keeps all items");station.CloseForGuide();
        Note("economy / pending payouts / old saves / corruption recovery");
        var save=Fresh();save.fertilizer=1000000;save.recyclingPending[2]=2;S.Restore(save);
        Check(S.SettlePendingRecyclingOutputs()==0&&S.PendingRecyclingRewards(WasteCategory.Organic)==2,"full fertilizer retains pending receipts");
        save=S.Capture();save.fertilizer=0;S.Restore(save);Check(S.SettlePendingRecyclingOutputs()==2&&S.Fertilizer==2,"pending receipts settle exactly once");
        Check(S.SettlePendingRecyclingOutputs()==0&&S.Fertilizer==2,"repeat settlement no duplicate");
        save=Fresh();save.recyclingFill[0]=3;save.recyclingPending[0]=2;S.Restore(save);
        int before=S.CleanupPoints;S.SettlePendingRecyclingOutputs();Check(S.CleanupPoints==before+23,"legacy Other credits convert exact items");
        S.Restore(JsonUtility.FromJson<CampaignSave>("{\"version\":1,\"points\":12,\"map1\":true}"));
        Check(S.CleanupPoints==12&&S.Map1Completed&&S.Map1Available,"legacy save preserves earned access");
        Check(!S.DiamondTree&&S.TreeFertilizerApplications==0,"old tree counters migrate to zero");
        var golden=Fresh();golden.treeRestored=true;golden.fertilizer=2;S.Restore(golden);
        Check(S.TryFertilizeTree()&&S.TryFertilizeTree()&&S.GoldenApples==2&&S.Fertilizer==0,"golden tree exchanges exact fertilizer for apples");
        Check(S.TryConsumeGoldenApple()&&S.GoldenApples==1&&S.AppleHealthBonus==1,"golden apple adds exactly one permanent HP");
        S.Save();S.Save();string path=GameSave.SavePath,valid=File.ReadAllText(path);File.WriteAllText(path,"{bad json");
        Check(GameSave.TryLoad(out var recovered,out var error)&&recovered.map1,"corrupt primary recovers safe backup");File.WriteAllText(path,valid);
        S.Restore(Fresh());
        foreach(var recipe in CraftingRecipes.Forge)
        {int cost=recipe.id=="plastic-tube"?0:recipe.id=="recycle-broom"||recipe.id=="plastic-armor"?10:recipe.id=="mighty-sword"||recipe.id=="metal-armor"?20:40;Check(recipe.knowledgeCost==cost,"knowledge cost "+recipe.id);}
        Note("live player attack damage / ranged hit / armor invincibility and reflection");
        yield return Load("PrototypeMap2");
        foreach(var e in Object.FindObjectsByType<MeleeEnemy2D>())e.enabled=false;
        foreach(var e in Object.FindObjectsByType<RangedEnemy2D>())e.enabled=false;
        Move(new Vector3(100,100));var p=Find<PlayerMovement2D>();var health=p.GetComponent<PlayerHealth2D>();
        Set(health,"maximumHealth",1000);Set(health,"<CurrentHealth>k__BackingField",1000);
        var appleSave=S.Capture();appleSave.goldenApples=1;S.Restore(appleSave);Set(health,"<CurrentHealth>k__BackingField",995);
        Check(S.TryConsumeGoldenApple(),"golden apple available during damaged-health fixture");
        health.RefreshPermanentHealthBonus();Check(health.CurrentHealth==995,"maximum-health reward does not heal current damage");
        var target=new GameObject("isolated combat target");target.transform.position=new Vector3(100.65f,100);
        target.AddComponent<SpriteRenderer>();target.AddComponent<BoxCollider2D>().size=Vector2.one*.5f;
        var th=target.AddComponent<TargetHealth2D>();th.Configure(1000);Physics2D.SyncTransforms();
        var attack=p.GetComponent<PlayerAttack2D>();
        foreach(var pair in new[]{("plastic-tube",2),("recycle-broom",5),("mighty-sword",10),("air-gun",10)})
        {
            Equip(pair.Item1,"weapon");p.Face(Vector2.right);int hp=th.CurrentHealth;
            Call(attack,"Attack");yield return Delay(.65f);Check(th.CurrentHealth==hp-pair.Item2,"actual attack damage "+pair.Item1);
        }
        Equip("energy-armor","armor");S.BeginEquipmentRun();Set(health,"protectedUntil",0f);
        int h=health.CurrentHealth,enemy=th.CurrentHealth;health.TakeDamage(5,th);
        Check(health.CurrentHealth==h&&S.EquippedArmorRemaining==2&&th.CurrentHealth==enemy-5,"energy blocks and reflects full attack");
        health.TakeDamage(99,th);Check(S.EquippedArmorRemaining==2&&th.CurrentHealth==enemy-5,"same-frame overlap blocked by shared invincibility");
        yield return Delay(.8f);health.TakeDamage(5,th);Check(S.EquippedArmorRemaining==2,"protection lasts at least .8sec");
        yield return Delay(.25f);health.TakeDamage(5,th);Check(S.EquippedArmorRemaining==1,"protection expires after 1sec");
        yield return Delay(1.05f);health.TakeDamage(5,th);Check(S.EquippedArmorRemaining==0,"last charge consumed");
        yield return Delay(1.05f);health.TakeDamage(5,th);Check(health.CurrentHealth==h-5,"exhausted armor lets damage through");
        S.EndEquipmentRun();Check(S.EquippedArmorRemaining==3,"run end refills armor");
        Object.Destroy(target);
        Note("acid stable trigger / shared cooldown / restoration damage thresholds");
        Set(health,"protectedUntil",0f);var acid=Find<AcidPool2D>();Check(acid!=null,"map2 pool exists");
        Move(acid.transform.position);var exposure=p.GetComponent<PlayerAcidExposure2D>();
        exposure.Contact(acid);h=health.CurrentHealth;exposure.Tick(.02f);int after=health.CurrentHealth;
        Check(after==h-2,"polluted acid deals 2 health");Check(S.EquippedArmorRemaining==3,"hazard does not consume equipment charge");
        exposure.Leave(acid);exposure.Contact(acid);exposure.Tick(.01f);Check(health.CurrentHealth==after,"pool reentry cannot burst cooldown");
        Check(AcidPool2D.DamageAt(.5f)==1&&AcidPool2D.DamageAt(.8f)==0,"restoration thresholds");
        Note("boss warning / spokes / active channel / summons / victory cleanup");
        yield return Load("FinalBoss");p=Find<PlayerMovement2D>();health=p.GetComponent<PlayerHealth2D>();
        Set(health,"maximumHealth",10000);Set(health,"<CurrentHealth>k__BackingField",10000);
        var boss=Find<BossEnemy2D>();boss.enabled=false;var bossHealth=boss.GetComponent<TargetHealth2D>();
        Check(bossHealth.MaximumHealth==200,"boss max health");bossHealth.TakeDamage(50);boss.Tick(.01f);
        Check(Object.FindObjectsByType<MeleeEnemy2D>().Length==2,"75 percent spawns 2 melee");
        boss.Tick(.01f);Check(Object.FindObjectsByType<MeleeEnemy2D>().Length==2,"75 percent wave once");
        Call(boss,"BeginWarning","Fan");Check(boss.StateName=="Warning","normal phase commits a barrage after warning");
        bossHealth.TakeDamage(50);boss.Tick(.01f);Check(boss.IsEnraged&&boss.StateName=="Warning","50 percent threshold preserves committed warning");
        boss.Tick(1.01f);Check(boss.StateName=="Barrage"&&Object.FindObjectsByType<EnemyProjectile2D>().Length==7,"first committed volley launches");
        boss.Tick(5.01f);Check(boss.StateName=="Recovery"&&Object.FindObjectsByType<EnemyProjectile2D>().Length==49,"committed barrage completes all seven volleys");
        boss.Tick(1.7f);boss.Tick(.01f);Check(boss.StateName=="Transition","natural phase transition after recovery");
        boss.Tick(1.21f);Check(boss.AttackKind=="Wheel"&&boss.StateName=="Warning","natural transition starts wheel");var beams=boss.GetComponent<BossBeam2D>();
        var origin=beams.Origin;Check(beams.Active&&!beams.Damaging,"wheel warning harmless");
        boss.Tick(1.4f);Check(!beams.Damaging,"wheel warning not early");boss.Tick(.11f);Check(beams.Damaging&&boss.StateName=="Channel","wheel warning ends around 1.5seconds");
        Check(Vector2.Distance(origin,boss.GetComponent<Collider2D>().bounds.center)<.01f,"wheel starts at current boss footprint");
        float angle=beams.Angle;boss.Tick(5.5f);Check(beams.Damaging,"wheel firing lasts beyond 5 seconds");
        Check(Mathf.Abs(Mathf.DeltaAngle(angle,beams.Angle)-55)<.1f,"wheel sweeps 55 degrees in 5.5 seconds");
        var bodies=Get<SpriteRenderer[]>(beams,"bodies");Check(bodies.Length==5,"five visible ray bodies");
        for(int i=1;i<5;i++)Check(Mathf.Abs(Mathf.DeltaAngle(bodies[i-1].transform.eulerAngles.z,bodies[i].transform.eulerAngles.z)-72)<.1f,"72-degree spoke spacing");
        boss.Tick(.6f);Check(!beams.Active,"wheel channel stops after 6 seconds");
        S.Inventory.Unequip("armor");Set(health,"protectedUntil",0f);Move((Vector3)origin+Vector3.right*3);h=health.CurrentHealth;
        beams.Begin(health,Find<BossArena2D>().Bounds,origin,0);Check(beams.Touches(p.GetComponent<Collider2D>(),0),"beam tests actual player footprint");
        beams.Tick(.01f,true,0);Check(health.CurrentHealth==h-10,"beam accepted hit deals 10");
        beams.Tick(.01f,true,72);Check(health.CurrentHealth==h-10,"overlapping spokes share damage cooldown");
        yield return Delay(.8f);beams.Tick(.8f,true,0);Check(health.CurrentHealth==h-20,"beam shared cooldown expires");
        bossHealth.TakeDamage(50);boss.Tick(.01f);Check(Object.FindObjectsByType<RangedEnemy2D>().Length==2,"25 percent spawns 2 ranged");
        foreach(var e in Object.FindObjectsByType<TargetHealth2D>())if(e!=bossHealth)Check(e.MaximumHealth==20,"summons use Map2 health");
        bossHealth.TakeDamage(50);yield return null;Check(S.BossDefeated&&Object.FindObjectsByType<TargetHealth2D>().Length==0,"victory clears summons and saves");
        Check(!beams.Active,"victory clears beams");
        Note("systems complete");
    }
}
