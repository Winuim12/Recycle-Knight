if (!UnityEditor.EditorApplication.isPlaying || RecycleKnight.Prototype.GameSave.OverridePath == null ||
    UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "FinalBoss")
    throw new System.Exception("Start an isolated Play Mode session in FinalBoss first.");

RecycleKnight.Prototype.GameFlowUI.PrepareVerification();
var original = UnityEngine.Object.FindAnyObjectByType<RecycleKnight.Prototype.BossEnemy2D>();
var player = UnityEngine.Object.FindAnyObjectByType<RecycleKnight.Prototype.PlayerHealth2D>();
var arena = UnityEngine.Object.FindAnyObjectByType<RecycleKnight.Prototype.BossArena2D>();
var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/Game/Content/Enemies/Boss/Prefabs/ScrapOverlord.prefab");
var state = RecycleKnight.Prototype.PrototypeRunState.GetOrCreate();
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var bossType = typeof(RecycleKnight.Prototype.BossEnemy2D);
var ownerField = typeof(RecycleKnight.Prototype.EnemyProjectile2D).GetField("owner", flags);
var resolvedField = typeof(RecycleKnight.Prototype.EnemyProjectile2D).GetField("resolved", flags);
var hp = player.GetType().GetProperty("CurrentHealth");
var protection = player.GetType().GetField("protectedUntil", flags);
var target = player.GetComponent<UnityEngine.Collider2D>();
var body = player.GetComponent<UnityEngine.Rigidbody2D>();
var originalPosition = body.position;
int checks = 0;
var notes = new System.Collections.Generic.List<string>();

void Check(bool condition, string message)
{
    checks++;
    if (!condition) throw new System.Exception(message);
}

void PlacePlayer(UnityEngine.Vector2 point)
{
    var position = body.position + point - (UnityEngine.Vector2)target.bounds.center;
    body.position = position;
    player.transform.position = position;
    UnityEngine.Physics2D.SyncTransforms();
}

void ReadyPlayer()
{
    hp.SetValue(player, 1000);
    protection.SetValue(player, 0f);
    state.Inventory.Unequip("armor");
    state.AbsorbDamage(state.VirtualArmor);
    PlacePlayer(new UnityEngine.Vector2(0f, -7f));
}

int Count<T>() where T : UnityEngine.Component => UnityEngine.Object.FindObjectsByType<T>().Length;
void Waves(int melee, int ranged)
{
    Check(Count<RecycleKnight.Prototype.MeleeEnemy2D>() == melee, "Wrong melee wave count");
    Check(Count<RecycleKnight.Prototype.RangedEnemy2D>() == ranged, "Wrong ranged wave count");
}

void MoveToHp(RecycleKnight.Prototype.BossEnemy2D boss, int amount)
{
    var health = boss.GetComponent<RecycleKnight.Prototype.TargetHealth2D>();
    Check(health.CurrentHealth >= amount, "A test accidentally attempted to heal the boss");
    health.TakeDamage(health.CurrentHealth - amount);
}

RecycleKnight.Prototype.EnemyProjectile2D[] Shots(RecycleKnight.Prototype.BossEnemy2D boss) =>
    System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Where(
        UnityEngine.Object.FindObjectsByType<RecycleKnight.Prototype.EnemyProjectile2D>(),
        shot => (UnityEngine.Transform)ownerField.GetValue(shot) == boss.transform && !(bool)resolvedField.GetValue(shot)));

void BeginFan(RecycleKnight.Prototype.BossEnemy2D boss) =>
    bossType.GetMethod("BeginWarning", flags).Invoke(boss, new object[] { "Fan" });

void AwakeApproach(RecycleKnight.Prototype.BossEnemy2D boss)
{
    boss.Tick(1.51f);
    Check(boss.StateName == "Approaching", "Failed to leave opening");
}

void TransitionToWheel(RecycleKnight.Prototype.BossEnemy2D boss)
{
    Check(boss.StateName == "Transition", "Expected the one-time laser transition");
    boss.Tick(1.19f);
    Check(boss.StateName == "Transition", "Laser started before transition completed");
    boss.Tick(.02f);
    Check(boss.StateName == "Warning" && boss.AttackKind == "Wheel", "Laser warning did not start");
}

void CheckStats()
{
    foreach (var enemy in UnityEngine.Object.FindObjectsByType<RecycleKnight.Prototype.MeleeEnemy2D>())
        Check(enemy.GetComponent<RecycleKnight.Prototype.TargetHealth2D>().MaximumHealth == 20 &&
            (int)enemy.GetType().GetField("damage", flags).GetValue(enemy) == 5, "Melee stats differ from Map 2");
    foreach (var enemy in UnityEngine.Object.FindObjectsByType<RecycleKnight.Prototype.RangedEnemy2D>())
        Check(enemy.GetComponent<RecycleKnight.Prototype.TargetHealth2D>().MaximumHealth == 20 &&
            (int)enemy.GetType().GetField("damage", flags).GetValue(enemy) == 5, "Ranged stats differ from Map 2");
}

void Run(string name, System.Action<RecycleKnight.Prototype.BossEnemy2D> scenario)
{
    ReadyPlayer();
    var actor = UnityEngine.Object.Instantiate(prefab);
    var boss = actor.GetComponent<RecycleKnight.Prototype.BossEnemy2D>();
    boss.SetPlayer(player);
    UnityEngine.Physics2D.SyncTransforms();
    bossType.GetMethod("Start", flags).Invoke(boss, null);
    try { scenario(boss); notes.Add(name); }
    finally
    {
        if (actor != null) UnityEngine.Object.DestroyImmediate(actor);
        foreach (var shot in UnityEngine.Object.FindObjectsByType<RecycleKnight.Prototype.EnemyProjectile2D>())
            UnityEngine.Object.DestroyImmediate(shot.gameObject);
    }
}

var stateSnapshot = state.Capture();
var savedHp = player.CurrentHealth;
var savedProtection = protection.GetValue(player);
original.gameObject.SetActive(false);
try
{
    Run("Thresholds: 75% melee, 50% laser, 25% ranged", boss =>
    {
        AwakeApproach(boss);
        MoveToHp(boss, 151); boss.Tick(.02f); Waves(0, 0);
        MoveToHp(boss, 150); boss.Tick(.02f); Waves(2, 0);
        MoveToHp(boss, 101); boss.Tick(.02f); Waves(2, 0);
        Check(!boss.IsEnraged, "Laser unlocked above 50%");
        MoveToHp(boss, 100); boss.Tick(.02f); Waves(2, 0);
        Check(boss.IsEnraged, "Laser failed to unlock at 50%");
        TransitionToWheel(boss);
        MoveToHp(boss, 51); boss.Tick(.02f); Waves(2, 0);
        MoveToHp(boss, 50); boss.Tick(.02f); Waves(2, 2);
        for (int i = 0; i < 5; i++) boss.Tick(.02f);
        Waves(2, 2);
        CheckStats();
        var summoned = UnityEngine.Object.FindObjectsByType<RecycleKnight.Prototype.TargetHealth2D>();
        foreach (var summon in summoned)
        {
            if (summon.gameObject == boss.gameObject) continue;
            var position = (UnityEngine.Vector2)summon.GetComponent<UnityEngine.Collider2D>().bounds.center;
            Check(arena.Bounds.Contains(position) && UnityEngine.Vector2.Distance(position, target.bounds.center) >= 3f,
                "Summon is outside the arena or inside the player clearance");
            foreach (var other in summoned)
                if (other != summon && other.gameObject != boss.gameObject)
                    Check(!summon.GetComponent<UnityEngine.Collider2D>().bounds.Intersects(other.GetComponent<UnityEngine.Collider2D>().bounds),
                        "Summons overlapped at spawn");
        }
    });

    Run("One hit across all thresholds during opening", boss =>
    {
        MoveToHp(boss, 49); boss.Tick(.02f); Waves(2, 2);
        Check(boss.IsEnraged && boss.StateName == "Opening", "Opening was interrupted by a threshold");
        boss.Tick(1.51f);
        TransitionToWheel(boss);
        Waves(2, 2);
    });

    Run("One hit across all thresholds while pursuing", boss =>
    {
        AwakeApproach(boss);
        boss.Tick(.02f);
        var stomp = (RecycleKnight.Prototype.BossAttackWarning2D)bossType.GetField("slamWarning", flags).GetValue(boss);
        Check(stomp.GetComponent<UnityEngine.MeshRenderer>().enabled, "No pursuit stomp to interrupt");
        MoveToHp(boss, 49); boss.Tick(.02f); Waves(2, 2);
        Check(!stomp.GetComponent<UnityEngine.MeshRenderer>().enabled, "Phase change left a pursuit stomp");
        TransitionToWheel(boss);
    });

    Run("One hit during preparation preserves all seven committed volleys", boss =>
    {
        AwakeApproach(boss);
        BeginFan(boss);
        var aim = boss.LockedAim;
        MoveToHp(boss, 49); boss.Tick(.5f); Waves(2, 2);
        Check(boss.AttackKind == "Fan" && boss.StateName == "Warning" && boss.LockedAim == aim && Shots(boss).Length == 0,
            "Threshold changed the committed warning");
        boss.Tick(.51f);
        Check(boss.StateName == "Barrage" && Shots(boss).Length == 7, "Committed fan did not launch its first volley");
        boss.Tick(4.99f);
        Check(boss.StateName == "Barrage" && Shots(boss).Length == 49, "Phase change cut off the committed barrage");
        boss.Tick(.02f);
        Check(boss.StateName == "Recovery" && Shots(boss).Length == 49, "Barrage fired at its endpoint");
        boss.Tick(1.59f);
        Check(boss.StateName == "Recovery", "Transition consumed fan recovery early");
        boss.Tick(.02f);
        Check(Shots(boss).Length == 0, "Phase transition left stale projectiles");
        TransitionToWheel(boss);
        Waves(2, 2);
    });

    Run("One hit during barrage preserves the remaining volleys", boss =>
    {
        AwakeApproach(boss);
        BeginFan(boss);
        boss.Tick(1.01f);
        boss.Tick(1.5f);
        Check(boss.StateName == "Barrage" && Shots(boss).Length == 21, "Barrage had the wrong volley count");
        MoveToHp(boss, 49); boss.Tick(.02f); Waves(2, 2);
        Check(boss.IsEnraged && boss.StateName == "Barrage", "Threshold interrupted the active barrage");
        boss.Tick(3.49f);
        Check(boss.StateName == "Recovery" && Shots(boss).Length == 49, "Active barrage failed to finish all volleys");
        boss.Tick(1.61f);
        TransitionToWheel(boss);
    });

    Run("One hit during fan recovery waits for the end of recovery", boss =>
    {
        AwakeApproach(boss);
        BeginFan(boss);
        boss.Tick(1.01f);
        boss.Tick(5.01f);
        Check(boss.StateName == "Recovery" && Shots(boss).Length == 49, "Recovery fixture did not finish the barrage");
        MoveToHp(boss, 49); boss.Tick(.02f); Waves(2, 2);
        Check(boss.StateName == "Recovery" && Shots(boss).Length == 49, "Threshold interrupted an active recovery");
        boss.Tick(1.59f);
        TransitionToWheel(boss);
    });

    Run("25% ranged wave during phase transition", boss =>
    {
        AwakeApproach(boss);
        MoveToHp(boss, 100); boss.Tick(.02f); Waves(2, 0);
        MoveToHp(boss, 50); boss.Tick(.02f); Waves(2, 2);
        Check(boss.StateName == "Transition", "Ranged wave interrupted the phase transition");
        boss.Tick(1.19f);
        Check(boss.StateName == "Warning" && boss.AttackKind == "Wheel", "Ranged wave postponed the laser warning");
    });

    Run("Double-wave retry after temporary lack of space", boss =>
    {
        AwakeApproach(boss);
        var obstruction = new UnityEngine.GameObject("Phase test obstruction");
        obstruction.transform.position = arena.Bounds.center;
        obstruction.AddComponent<UnityEngine.BoxCollider2D>().size = arena.Bounds.size;
        UnityEngine.Physics2D.SyncTransforms();
        try
        {
            MoveToHp(boss, 49); boss.Tick(.02f);
            Waves(0, 0);
            Check(boss.StateName == "Transition", "Blocked spawns prevented phase change");
        }
        finally { UnityEngine.Object.DestroyImmediate(obstruction); }
        UnityEngine.Physics2D.SyncTransforms();
        boss.Tick(.02f);
        Waves(2, 2);
        boss.Tick(.02f);
        Waves(2, 2);
    });

    Run("25% ranged wave during laser and full laser timing/geometry", boss =>
    {
        AwakeApproach(boss);
        MoveToHp(boss, 100); boss.Tick(.02f);
        TransitionToWheel(boss);
        var beam = boss.GetComponent<RecycleKnight.Prototype.BossBeam2D>();
        var axis = beam.Angle;
        PlacePlayer(beam.Origin);
        boss.Tick(1.49f);
        Check(beam.Active && !beam.Damaging && player.CurrentHealth == 1000, "Laser warning damaged early");
        boss.Tick(.02f);
        Check(beam.Damaging && boss.StateName == "Channel" && player.CurrentHealth == 990, "Laser did not start with one 10-damage hit");
        var bodies = (UnityEngine.SpriteRenderer[])beam.GetType().GetField("bodies", flags).GetValue(beam);
        Check(bodies.Length == 5, "Laser lost a spoke");
        for (int i = 0; i < 5; i++)
        {
            Check(bodies[i].enabled && beam.Touches(target, i), "Laser geometry misses its origin or hides a spoke");
            Check(System.Math.Abs(bodies[i].size.y - .8f) < .001f, "Laser width was changed");
            if (i > 0)
                Check(System.Math.Abs(UnityEngine.Mathf.DeltaAngle(bodies[i - 1].transform.eulerAngles.z,
                    bodies[i].transform.eulerAngles.z) - 72f) < .001f, "Wrong spoke angle");
        }
        MoveToHp(boss, 50);
        protection.SetValue(player, 0f);
        boss.Tick(.74f); Waves(2, 2);
        Check(player.CurrentHealth == 990 && beam.Damaging, "Shared hit interval shortened or summons interrupted laser");
        boss.Tick(.02f);
        Check(player.CurrentHealth == 980 && boss.StateName == "Channel", "Laser damage cadence changed");
        boss.Tick(5.23f);
        Check(beam.Damaging, "Channel stopped before six seconds");
        boss.Tick(.02f);
        Check(!beam.Active && boss.StateName == "Recovery" &&
            System.Math.Abs(UnityEngine.Mathf.DeltaAngle(axis, beam.Angle) - 60f) < .001f, "Laser stopped at the wrong duration or sweep");
    });

    Run("Player defeat clears both waves and hazards even while physics is stopped", boss =>
    {
        AwakeApproach(boss);
        MoveToHp(boss, 49); boss.Tick(.02f); Waves(2, 2);
        TransitionToWheel(boss);
        var beam = boss.GetComponent<RecycleKnight.Prototype.BossBeam2D>();
        RecycleKnight.Prototype.EnemyProjectile2D.Spawn(boss.transform, player, UnityEngine.Vector2.right, 4.5f, 10, UnityEngine.Color.white);
        hp.SetValue(player, 0);
        var timeScale = UnityEngine.Time.timeScale;
        try
        {
            UnityEngine.Time.timeScale = 0f;
            bossType.GetMethod("LateUpdate", flags).Invoke(boss, null);
            Waves(0, 0);
            Check(!beam.Active && Shots(boss).Length == 0, "Player defeat left boss hazards without a physics tick");
            boss.Tick(.02f);
            Waves(0, 0);
        }
        finally { UnityEngine.Time.timeScale = timeScale; }
    });

    Run("Boss defeat clears summoned units and hazards", boss =>
    {
        AwakeApproach(boss);
        MoveToHp(boss, 49); boss.Tick(.02f); Waves(2, 2);
        TransitionToWheel(boss);
        var beam = boss.GetComponent<RecycleKnight.Prototype.BossBeam2D>();
        RecycleKnight.Prototype.EnemyProjectile2D.Spawn(boss.transform, player, UnityEngine.Vector2.right, 4.5f, 10, UnityEngine.Color.white);
        MoveToHp(boss, 0);
        Waves(0, 0);
        Check(!beam.Active && Shots(boss).Length == 0 && state.BossDefeated, "Boss defeat left hazards or missed victory");
    });
    return new { checks, notes };
}
finally
{
    state.Restore(stateSnapshot);
    hp.SetValue(player, savedHp);
    protection.SetValue(player, savedProtection);
    body.position = originalPosition;
    player.transform.position = originalPosition;
    original.gameObject.SetActive(true);
    UnityEngine.Physics2D.SyncTransforms();
}
