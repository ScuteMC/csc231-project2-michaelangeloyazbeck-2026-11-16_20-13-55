using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VesperTwilightCourier;

[InitializeOnLoad]
internal static partial class Project3RouteProbe
{
    private const string Prefix = "Vesper.RouteProbe.";
    private const string SaveKey = "Vesper_CompletedLevels";
    private static float entered;
    private static int stage;
    private static bool photos = Environment.GetCommandLineArgs().Contains("-actionShots");
    static void Shot(int id, bool trigger, string title)
    {
        if(trigger && seen[id]==0) { seen[id]=1; Capture(title); }
    }
    private static bool visuals = Environment.GetCommandLineArgs().Contains("-sunVisual");
    private static void Capture(string file)
    {
        var cam=Camera.main;
        var view = cam.WorldToViewportPoint(GameManager.Instance.playerController.transform.position + Vector3.up);
        Debug.Log($"FRAMING {file} {view} dt={Time.deltaTime} real={Time.unscaledDeltaTime}");
        var sound = AudioManager.Instance.bgmSource;
        Debug.Log($"SCORE {file} {sound.clip.name} loaded {sound.clip.loadState} active {sound.isPlaying} gain {sound.volume}");
        PlaytestCapture.Frame(file);
    }
    private static Archivist owl;
    private static PrismLock[] locks;
    private static int[] seen;
    private static SealKeeper[] guards;
    private static HollowSun sun;
    private static int lastHp = -1;
    private static float jumpUntil;
    private static float report;
    private static int currentLevel = -1;
    private static int movingFrom = -1;
    private static bool leftGround;
    private static bool holdGlide;
    private static bool AllLevels => Environment.GetCommandLineArgs().Contains("-fullCampaign") || Vigil;
    private static bool Vigil => Environment.GetCommandLineArgs().Contains("-vigil");
    private static bool WithLetters => Environment.GetCommandLineArgs().Contains("-withLetters");
    private static readonly bool CounterRoute = Environment.GetCommandLineArgs().Contains("-counterRoute");
    private static Bookmite[] books;
    private static StormRay[] rays;
    private static bool frozeInk;
    private static float nextShot;
    private static float stalled;
    private static float previousX;
    private static float previousY;
    private static float timeLimit;
    private static int lastFrame = -1;
    private static int respawns;
    private static BoxCollider2D[] roofs;
    private static StormRelay[] relays;
    private static int previousCheckpoint;
    private static int previousDeaths;
    private static bool selectingNext;
    private static bool loadingNext;

    static Project3RouteProbe()
    {
        if (SessionState.GetBool(Prefix + "Active", false)) EditorApplication.update += Tick;
    }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use batch mode for isolated test saves.");
        if (Environment.GetCommandLineArgs().Contains("-rebuildCampaign")) LevelBuilder.BuildCampaignScenes();
        EditorSceneManager.OpenScene(AllLevels ? "Assets/Scenes/SampleScene.unity" :
            Environment.GetCommandLineArgs().Contains("-crown") ? "Assets/Scenes/EclipseCrown.unity" : "Assets/Scenes/FloodgateArchive.unity");
        CourierSave.SetInt(SaveKey, Vigil ? 3 : AllLevels ? 0 :
            visuals || Environment.GetCommandLineArgs().Contains("-crown") ? 2 : 1);
        SessionState.SetBool(Prefix + "Active", true);
        if (EditorSettings.enterPlayModeOptionsEnabled &&
            EditorSettings.enterPlayModeOptions.HasFlag(EnterPlayModeOptions.DisableDomainReload))
        {
            EditorApplication.update += Tick;
        }
        EditorApplication.EnterPlaymode();
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        if (Time.frameCount == lastFrame) return;
        lastFrame = Time.frameCount;
        try { Step(); }
        catch (Exception error) { Debug.LogException(error); Finish(1); }
    }

    private static void Step()
    {
        if (timeLimit == 0f)
        {
            Time.captureFramerate = visuals ? 30 : 50;
            Application.targetFrameRate = -1;
            timeLimit = Time.realtimeSinceStartup + (visuals ? 65f : 360f);
        }
        if (Time.realtimeSinceStartup > timeLimit) throw new Exception("Route probe timed out");

        GameManager game = GameManager.Instance;
        if (game == null || game.playerController == null) return;
        if (Vigil && game.CurrentState == GameState.Title)
        {
            game.StartVigil();
            return;
        }
        if (game.CurrentLevel != currentLevel && !selectingNext)
        {
            currentLevel = game.CurrentLevel;
            Transform route = GameObject.Find(currentLevel == 0 ? "Level_TwilightRooftops" :
                Campaign.SceneName(currentLevel)).transform;
            loadingNext = false;
            holdGlide = false;
            PlayerController.DemoSilkHeld = false;
            if (Vigil && (!game.IsVigil || game.CurrentLives != 1)) throw new Exception("Vigil setup failed");
            roofs = Enumerable.Range(0, route.childCount).Select(route.GetChild)
                .Where(child => child.Find("Carved span") != null || child.GetComponent<CrumblingPlatform>()!=null)
                .Select(child => child.GetComponent<BoxCollider2D>()).OrderBy(roof => roof.bounds.min.x).ToArray();
            locks = route.GetComponentsInChildren<PrismLock>();
            owl = route.GetComponentInChildren<Archivist>();
            seen = new int[24];
            frozeInk = false;
            books = UnityEngine.Object.FindObjectsByType<Bookmite>().OrderBy(b => b.transform.position.x).ToArray();
            rays = UnityEngine.Object.FindObjectsByType<StormRay>().OrderBy(r => r.transform.position.x).ToArray();
            if (books.Length != (currentLevel == 1 ? 5 : currentLevel == 2 ? 3 : 0) ||
                rays.Length != (currentLevel == 2 ? 6 : 0))
                throw new Exception("Unexpected enemy count in " + Campaign.Title(currentLevel));
            Debug.Log($"ENCOUNTERS level {currentLevel + 1} books={books.Length} rays={rays.Length}");
            reading = -1;
            jumpUntil = 0;
            guards = route.GetComponentsInChildren<SealKeeper>();
            sun = route.GetComponentInChildren<HollowSun>();
            report = 0;
            relays = route.GetComponentsInChildren<StormRelay>();
            previousCheckpoint = 0;
            previousDeaths = 0;
            movingFrom = -1;
            nextShot = 0;
            previousX = 0;
            previousY = 0;
            stalled = 0;
            respawns = 0;
            if (game.CurrentState == GameState.Title) game.StartGame();
            Debug.Log($"ROUTE: started {Campaign.SceneName(currentLevel)} at {game.playerController.transform.position} with {roofs.Length} roofs");
        }

        if (game.CurrentState == GameState.Victory)
        {
            if(photos && ++stage<32) return;
            if(photos) {Capture(currentLevel==0?"Run_NoctisEnd":currentLevel==1?"Run_Exit":"Run_End");stage=0;}
            var all = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include);
            if(all.Count(c=>c.name=="Air Dash")!=(currentLevel>0 ? 1 : 0) || all.Count(c=>c.name=="Shadow Stitch")!=1)
                throw new Exception("Unexpected HUD count");
            Debug.Log($"HUD PASS {currentLevel} count={all.Length} completed={Campaign.CompletedLevels}");
            if (Campaign.CompletedLevels < currentLevel+1) throw new Exception("Missing completion");
            if (!Vigil && !game.Record.NewBest) throw new Exception("No first run record");
            if (Vigil && DeliveryRecord.Best(currentLevel) != 0) throw new Exception("Vigil wrote campaign time");
            if (!Vigil && previousCheckpoint != 5 + currentLevel)
                throw new Exception("Missing final lantern in " + Campaign.Title(currentLevel));
            if (WithLetters && Letters.Recovered(currentLevel) < 3)
                throw new Exception($"Letters missed on route {currentLevel} mask={Letters.Mask}");
            if (CounterRoute && currentLevel == 1 && !books[0].Broken)
                throw new Exception("Missed the stamp lesson");
            if (CounterRoute && currentLevel == 1 && !frozeInk)
                throw new Exception("Missed the stamp in both flooding stacks");
            if (CounterRoute && currentLevel == 2 && (!rays[0].Returned || !rays[^1].Returned))
                throw new Exception("Missed a star return at the chapel or the arena");
            if (currentLevel == 2)
            {
                if (sun.Health!=0 || sun.exit.activeSelf || sun.beacon.isLockedByBoss) throw new Exception("Finale incomplete");
                Debug.Log($"ROUTE: Crown cleared in {game.ElapsedTime:F1}s, respawns={respawns}, lives lost={game.DeathsCount}");
                Debug.Log("ROUTE PROBE PASSED");
                Finish(0);
            }
            else if (!loadingNext)
            {
                Debug.Log($"ROUTE: {Campaign.Title(currentLevel)} cleared in {game.ElapsedTime:F1}s, respawns={respawns}, lives lost={game.DeathsCount}");
                selectingNext = true;
                loadingNext = true;
                game.ContinueCampaign();
            }
            return;
        }
        if (selectingNext)
        {
            if (game.CurrentLevel == currentLevel || !game.IsPlaying) return;
            selectingNext = false;
            return;
        }
        if (game.CurrentState == GameState.GameOver)
        {
            if (game.DeathsCount > 4) throw new Exception("Too many deaths");
            if (Vigil) throw new Exception("Vigil failed against " + currentLevel);
            game.RetryFromCheckpoint();
            movingFrom = -1;
            return;
        }
        if(!game.IsPlaying && !(visuals && stage==3)) return;

        PlayerController player = game.playerController;
        float elapsed = game.ElapsedTime;
        Vector3 pos = player.transform.position;
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        PlayerController.DemoInputOverrideActive = true;
        PlayerController.DemoMoveX = 1;
        PlayerController.DemoGlideHeld = holdGlide;
        PlayerController.DemoJumpHeld = movingFrom >= 0;
        if (HighRoad(game, player, body, pos.x)) return;
        if (currentLevel == 0)
        {
            Noctis(game, player, body, pos);
            return;
        }

        if (photos)
        {
            Camera.main.aspect = 16f/9f;
            var viewport = Camera.main.WorldToViewportPoint(pos+Vector3.up);
            if(viewport.x<0 || viewport.x>1 || viewport.y<0 || viewport.y>1)
                Debug.LogWarning("PLAYER OUTSIDE "+pos+" at "+elapsed+" screen "+viewport);
            float x=pos.x;
            if(currentLevel==1)
            {
                Shot(0,x>6,"Run_Entry");
                Shot(1,x>17 && player.IsDashing,"Run_Dash");
                Shot(2,x>152 && pos.y>15.7f,"Run_Tide");
                Shot(3,x>270,"Run_Print");
                Shot(4,x>330,"Run_Watch");
                Shot(11,x>150 && pos.y<6,"Run_Well");
                Shot(5,x>410 && pos.y>32.3f,"Run_Upper");
                Shot(6,owl && owl.Fighting && x>544 && owl.Health==12 && elapsed>report-.7f,"Run_Stamp");
                Shot(7,owl && owl.Fighting && owl.Health==11,"Run_Key");
                Shot(8,owl && owl.Fighting && owl.Health==5,"Run_Owl");
                Shot(9,x>566,"Run_Ledger");
                Shot(10,x>52,"Run_Bookmite");
                Shot(12,player.IsStamping,"Run_Dive");
                Shot(13,books[0].Broken && pos.y>5,"Run_Bounce");
                Shot(14,owl && owl.Fighting && UIManager.Instance.bossStateText.text.Contains("STEP ASIDE"),"Run_StampLanes");
                Shot(15,x>146 && x<150 && pos.y<10,"Run_StampHint");
                Shot(16,frozeInk,"Run_HeldInk");
            }
            else
            {
                Shot(0,x>4,"Run_Cloud");
                Shot(1,x>39,"Run_Thread");
                Shot(2,x>89,"Run_Bell");
                Shot(3,x>137,"Run_Chapel");
                Shot(4,x>214,"Run_Chase");
                Shot(5,x>351,"Run_Choir");
                Shot(6,x>485,"Run_Storm");
                Shot(7,x>543,"Run_Needles");
                Shot(8,x>637,"Run_Race");
                Shot(9,x>649,"Run_LastBell");
                Shot(10,sun && sun.Fighting && x>738,"Run_Moth");
                Shot(11,sun && sun.Fighting && sun.Health==15,"Run_Heart");
                Shot(12,sun && sun.Fighting && sun.Health==10,"Run_Mid");
                Shot(13,sun && sun.Fighting && sun.Health==6 && sun.Remaining==0 && pos.y>28,"Run_Flood");
                Shot(14,sun && sun.Fighting && sun.Health==3,"Run_Sun");
                Shot(15,x>754,"Run_Dawn");
                Shot(16,sun && sun.Fighting && sun.Health==1 && Mathf.Abs(sun.HeartPosition.x-743.55f)<.08f,"Run_Door");
                Shot(17,sun && sun.Health==0 && x>749,"Run_Rescue");
                Shot(18,sun && sun.AttackName=="BLACK MERIDIAN" && sun.WarningTime is >.24f and <.32f,"Run_Meridian");
                Shot(19,sun && sun.AttackName=="COUNTERPOINT" && sun.WarningTime is >.14f and <.24f,"Run_Counterpoint");
                Shot(20,rays[0].Outbound,"Run_Star");
                Shot(21,rays[^1].Outbound,"Run_StarSeal");
                Shot(22,x>112 && x<115,"Run_Watcher");
                Shot(23,x>413 && x<418,"Run_Crossing");
            }
        }
        if (visuals)
        {
            Camera.main.aspect=16f/9f;
            PlayerController.DemoMoveX=0;
            if (stage==0 && elapsed>.6f)
            {
                Capture(currentLevel==1 ? "S_Stack" : "S_Crown");
                game.playerHealth.TeleportTo(currentLevel==1 ? new Vector3(126,4.15f,0) : new Vector3(198,4.15f,0));
                stage++;
            }
            else if(stage==1 && elapsed>1.65f)
            {
                Capture(currentLevel==1 ? "S_Tide" : "S_Gale");
                stage=5;
            }
            else if(stage==5)
            {
                if(elapsed>18) throw new Exception("Race did not catch idle player");
                if(player.transform.position.x<10 && game.playerHealth.CurrentHealth==70)
                {
                    entered=elapsed;
                    Debug.Log("RACE RETURN OK "+currentLevel+" at "+elapsed);
                    if(currentLevel==2)
                    {
                        game.playerHealth.TeleportTo(new Vector3(38.52f,.14f,0));
                        stage=6;
                    }
                    else
                    {
                        game.playerHealth.TeleportTo(new Vector3(541,37.12f,0));
                        stage=2;
                    }
                }
            }
            else if(stage==6)
            {
                if(elapsed>entered+2) throw new Exception("Missed needle recovery failed");
                if(player.transform.position.x<10 && game.playerHealth.CurrentHealth==40)
                {
                    entered=elapsed;
                    Debug.Log("MISSED DASH RETURN OK");
                    game.playerHealth.TeleportTo(new Vector3(731,24.5f,0));
                    stage=2;
                }
            }
            else if(stage==2 && elapsed>entered+2.12f)
            {
                Capture(currentLevel==1 ? "S_Owl" : "S_Moth");
                game.TogglePause();
                game.OpenTutorialFromPause();
                stage++;
            }
            else if(stage==3 && ++lastHp>270)
            {
                Capture("S_Help");
                game.CloseSubScreen();
                game.ResumeGame();
                game.playerHealth.TeleportTo(currentLevel==1 ? new Vector3(533,37.12f,0) : new Vector3(724,24.5f,0));
                stage++;
            }
            else if(stage==4 && elapsed>entered+2.85f)
            {
                if (currentLevel==1)
                {
                    if(owl.Fighting || owl.entrance.activeSelf || !owl.exit.activeSelf) throw new Exception("owl reset");
                    game.EnterLevel(2);
                    selectingNext=true;
                    stage=0;
                    lastHp=-1;
                }
                else
                {
                    if(sun.Fighting || sun.entrance.activeSelf || !sun.exit.activeSelf) throw new Exception("arena reset");
                    Debug.Log("ARENA RESET PASSED");
                    Finish(0);
                }
            }
            return;
        }
        if (game.DeathsCount != previousDeaths || pos.x < previousX - 7f)
        {
            Debug.Log($"ROUTE: fell or died near x={previousX:F1}, now {pos}, deaths {game.DeathsCount}, platform {movingFrom}");
            movingFrom = -1;
            previousDeaths = game.DeathsCount;
            stalled = 0f;
            respawns++;
        }
        if (game.HighestCheckpointIndex != previousCheckpoint)
        {
            if (!Vigil && game.HighestCheckpointIndex != previousCheckpoint + 1)
                throw new Exception($"Skipped lantern after {previousCheckpoint} in level {currentLevel + 1}");
            previousCheckpoint = game.HighestCheckpointIndex;
            Debug.Log($"ROUTE: {Campaign.SceneName(currentLevel)} checkpoint {previousCheckpoint} at {elapsed:F1}s, x={pos.x:F1}");
        }
        if (Mathf.Abs(previousX - pos.x) < 0.005f && Mathf.Abs(previousY - pos.y) < 0.01f && movingFrom < 0)
        {
            stalled += Time.deltaTime;
            if (stalled > 9 && !(sun && sun.Fighting)) throw new Exception($"Stalled at x={pos.x:F2}, y={pos.y:F2}, ammo={game.LightningAmmo}");
        }
        else stalled = 0f;
        previousX = pos.x;
        previousY = pos.y;

        if (elapsed > report)
        {
            Debug.Log($"TRACK {elapsed:F1}: {pos}, hp {game.playerHealth.CurrentHealth} ammo {game.LightningAmmo} guards {guards.Count(g=>g)}");
            report = elapsed + 2;
        }
        if(elapsed>460) throw new Exception("Driver stalled");
        if (CounterRoute && DriveCounters(player, pos, elapsed)) return;
        if (owl && owl.Fighting)
        {
            float lane=550+Mathf.Sin(elapsed*1.76f)*7;
            PlayerController.DemoMoveX=Mathf.Clamp(lane-pos.x,-1,1);
            if(player.IsGrounded && elapsed>jumpUntil+.33f)
            {
                PlayerController.DemoJumpDown=true;
                jumpUntil=elapsed+.44f;
            }
            PlayerController.DemoJumpHeld=elapsed<jumpUntil;
            PlayerController.DemoGlideHeld=false;
            var eye=owl.GetComponentsInChildren<EclipseTarget>().FirstOrDefault(t=>t.GetComponent<CircleCollider2D>().enabled);
            if(eye && elapsed>nextShot && (eye.transform.position.x-pos.x)*player.FacingDirection>0)
            {
                PlayerController.DemoFlashDown=true;
                nextShot=elapsed+.32f;
            }
            if(owl.Health!=lastHp) {Debug.Log($"ARCHIVIST {elapsed} hp={owl.Health}");lastHp=owl.Health;}
            return;
        }
        if (sun && sun.Fighting)
        {
            if (lastHp != sun.Health)
            {
                Debug.Log($"FIGHT {elapsed:F2}: {pos} phase {sun.Phase}, remaining {sun.Remaining}, hp {sun.Health}");
                lastHp = sun.Health;
            }
            float x = pos.x - 740;
            if(sun.Health == 1)
            {
                bool ready = Mathf.Abs(pos.y+.85f - sun.HeartPosition.y)<1.14f &&
                    Mathf.Abs(sun.HeartPosition.x - 743.55f)<.12f && elapsed>nextShot+.6f;
                PlayerController.DemoMoveX=ready && Mathf.Abs(x)<1 ? 1 : Mathf.Clamp(-x*2,-1,1);
                PlayerController.DemoJumpDown=player.IsGrounded;
                PlayerController.DemoJumpHeld=PlayerController.DemoGlideHeld=true;
                if(ready && player.CanDash && !player.IsGrounded && Mathf.Abs(x)<1)
                {
                    Debug.Log("GOLDEN DASH "+pos);
                    PlayerController.DemoDashDown=true;
                }
                return;
            }
            var targets = sun.GetComponentsInChildren<EclipseTarget>().Where(t=>t.GetComponent<CircleCollider2D>().enabled).ToArray();
            if (targets.Length == 0)
            {
                float lane = Mathf.Sin(elapsed * 2) * 6.5f;
                PlayerController.DemoMoveX = Mathf.Clamp((lane-x)*2,-1,1);
                if (player.IsGrounded && elapsed>jumpUntil+.36f)
                {
                    PlayerController.DemoJumpDown=true;
                    jumpUntil=elapsed+.44f;
                }
                PlayerController.DemoJumpHeld=elapsed<jumpUntil;
                PlayerController.DemoGlideHeld=sun.Phase==3;
                return;
            }
            var aim = targets.OrderBy(t=>Mathf.Abs(t.transform.position.x-pos.x)).First().transform.position;
            float dir = Mathf.Sign(aim.x-pos.x);
            float goal = sun.Remaining>0 ? 0 : sun.Phase==3 ? 0 : aim.x>740 ? -5 : 5;
            if (game.LightningAmmo < 2) goal = x>0 ? -5 : 5;
            PlayerController.DemoMoveX = Mathf.Clamp((goal-x)*2,-1,1);
            if (Mathf.Abs(x-goal)<.6f && player.FacingDirection!=dir) PlayerController.DemoMoveX=dir;
            bool lift = sun.Phase==3 && sun.Remaining==0;
            if (player.IsGrounded && (lift || elapsed > jumpUntil+.9f))
            {
                PlayerController.DemoJumpDown=true;
                jumpUntil=elapsed+.45f;
            }
            PlayerController.DemoJumpHeld=lift || elapsed<jumpUntil;
            PlayerController.DemoGlideHeld=lift;
            if (player.FacingDirection==dir && elapsed>=nextShot && Mathf.Abs(aim.y-pos.y-1)<4.1f)
            {
                PlayerController.DemoFlashDown=true;
                nextShot=elapsed+.37f;
            }
            return;
        }
        var guard=guards.FirstOrDefault(g=>g && g.transform.position.x>pos.x-2 && g.transform.position.x<pos.x+12);
        if (guard && movingFrom<0)
        {
            float dx=guard.transform.position.x-pos.x;
            if (dx<5.7f && pos.y>guard.floor-.5f)
            {
                PlayerController.DemoMoveX=dx<4.4f ? -.65f : dx>5.1f || player.FacingDirection<0 ? .6f : 0;
                if (player.IsGrounded && elapsed>jumpUntil+.68f)
                {
                    PlayerController.DemoJumpDown=true;
                    jumpUntil=elapsed+.42f;
                }
                PlayerController.DemoJumpHeld=elapsed<jumpUntil;
                PlayerController.DemoGlideHeld=false;
            }
            if (elapsed>=nextShot && player.FacingDirection>0 && guard.transform.GetChild(1).GetComponent<SpriteRenderer>().color.g>.95f)
            {
                PlayerController.DemoFlashDown=true;
                nextShot=elapsed+.25f;
            }
        }
        if(guard && guard.transform.position.x-pos.x <6.2f && pos.y>=guard.floor-.3f) return;
        // A fast glide off a letter route can land to the right of a switch.
        // Face back and shoot it, even if the gate is directly in front of us.
        var behind = relays.FirstOrDefault(r => !r.IsCharged && r.gate.activeSelf &&
            r.transform.position.x < pos.x-1 && r.transform.position.x >= pos.x-9 &&
            Mathf.Abs(r.transform.position.y - pos.y - 1f) < .7f);
        if (behind && player.IsGrounded)
        {
            PlayerController.DemoMoveX = -.32f;
            if (player.FacingDirection < 0 && elapsed >= nextShot)
            {
                Debug.Log($"TURN BACK {elapsed:F1}: {pos} at {behind.name}");
                PlayerController.DemoFlashDown = true;
                nextShot = elapsed + .32f;
            }
            return;
        }
        StormRelay target = relays.FirstOrDefault(relay => relay.gate.activeSelf &&
            relay.transform.position.x >= pos.x - 1f && relay.transform.position.x <= pos.x + 10f &&
            Mathf.Abs(relay.transform.position.y - pos.y - 1f) < 0.7f);
        if (target != null && elapsed >= nextShot)
        {
            PlayerController.DemoFlashDown = true;
            nextShot = elapsed + 0.27f;
        }
        if (target == null && game.LightningAmmo > 6 && elapsed >= nextShot &&
            UnityEngine.Object.FindObjectsByType<PatrolEnemy>().Any(enemy => enemy.transform.position.x > pos.x + 2f &&
                enemy.transform.position.x < pos.x + 9f && Mathf.Abs(enemy.transform.position.y - pos.y - 1f) < 1.25f))
        {
            PlayerController.DemoFlashDown = true;
            nextShot = elapsed + 0.4f;
        }
        float px=pos.x;
        float py=pos.y;
        int dirX=1;
        if (currentLevel==2 && px>=640 && px<679)
        {
            // Silence the bell before it can knock the courier back in the timed sprint.
            if(px<648 && elapsed>=nextShot && player.FacingDirection>0)
            {
                PlayerController.DemoFlashDown=true;
                nextShot=elapsed+.32f;
            }
            if(!player.IsGrounded && player.CanDash && player.FacingDirection>0 &&
                ((px>654 && px<659 && py>25.55f) || (px>666 && px<671 && py>26)))
            {
                PlayerController.DemoDashDown=true;
                Debug.Log($"SPRINT {elapsed:F2} at {pos}");
            }
        }
        bool stack1=currentLevel==1 && px>108 && px<168;
        bool stack2=currentLevel==1 && px>355 && px<433;
        bool stack3=currentLevel==2 && px>330 && px<349;
        if(stack1 || stack2 || stack3)
        {
            float vent=stack1?162:stack2?427:343;
            float upper=stack1?15:stack2?31:18.5f;
            bool shut=!stack3 && relays.Any(r=>!r.IsCharged && Mathf.Abs(r.transform.position.y-upper-1.15f)<.2f);
            if(Mathf.Abs(px-vent)<3.5f && py<upper+.75f)
            {
                PlayerController.DemoMoveX=Mathf.Clamp((vent-px)*2,-1,1);
                PlayerController.DemoGlideHeld=true;
                PlayerController.DemoJumpHeld=true;
                PlayerController.DemoJumpDown=player.IsGrounded;
                return;
            }
            if(shut && py>=upper-.2f)
            {
                dirX=-1;
                if(px < vent-18 && player.FacingDirection<0 && elapsed>nextShot && player.IsGrounded)
                {
                    PlayerController.DemoFlashDown=true;
                    nextShot=elapsed+.29f;
                }
            }
        }
        PlayerController.DemoMoveX=dirX;
        var prism=locks.FirstOrDefault(l=>!l.Broken && l.transform.position.x>=px-.1f && l.transform.position.x<px+6.25f);
        if(prism)
        {
            float dx=prism.transform.position.x-px;
            bool lined=Mathf.Abs(py+.78f-prism.EyeY)<prism.halfWindow;
            if(player.IsGrounded && dx<5.95f)
            {
                PlayerController.DemoJumpDown=true;
                jumpUntil=elapsed+.56f;
            }
            if(dx<2.85f && !player.IsGrounded && lined && player.CanDash)
            {
                PlayerController.DemoDashDown=true;
                Debug.Log($"DASH {elapsed:F2}: {pos} at {prism.transform.position.x}");
            }
            if(dx<1.1f && !lined && py>prism.EyeY) { PlayerController.DemoGlideHeld=false;PlayerController.DemoJumpHeld=false;return;}
        }
        if(!player.IsGrounded)
        {
            PlayerController.DemoJumpHeld=true;
            PlayerController.DemoGlideHeld=true;
            var landing=roofs.FirstOrDefault(r=>r.enabled && px>r.bounds.min.x && px<r.bounds.max.x &&
                py>r.bounds.max.y && py<r.bounds.max.y+5.2f);
            if(landing && !prism && body.linearVelocity.y<.2f)
            {
                PlayerController.DemoGlideHeld=false;
                PlayerController.DemoJumpHeld=false;
                float space=(dirX>0 ? landing.bounds.max.x-px : px-landing.bounds.min.x);
                if(space<4.1f)PlayerController.DemoMoveX=space<2?-dirX:0;
            }
            return;
        }
        PlayerController.DemoGlideHeld=false;
        PlayerController.DemoJumpHeld=elapsed<jumpUntil;
        foreach(var r in roofs)
        {
            if(!r.enabled || px<r.bounds.min.x-.3f || px>r.bounds.max.x+.3f || Mathf.Abs(py-r.bounds.max.y)>.35f) continue;
            float edge=dirX>0 ? r.bounds.max.x-px : px-r.bounds.min.x;
            if(edge<.68f)
            {
                PlayerController.DemoJumpDown=true;
                PlayerController.DemoJumpHeld=true;
                jumpUntil=elapsed+.51f;
            }
            break;
        }
    }

    // Exercise the new actions on the ordinary route, using input and game state only.
    private static bool DriveCounters(PlayerController player, Vector3 pos, float elapsed)
    {
        if (currentLevel == 1 && !books[0].Broken && pos.x is > 51 and < 63)
        {
            float dx = books[0].transform.position.x - pos.x;
            if (dx < 4.3f && player.IsGrounded) PlayerController.DemoJumpDown = true;
            PlayerController.DemoJumpHeld = true;
            if (dx < 1.05f && pos.y > books[0].Floor + 1.65f && !player.IsStamping)
            {
                PlayerController.DemoStampDown = true;
                Debug.Log($"STAMP input at {pos} t={elapsed:F2}");
            }
            return true;
        }
        if (currentLevel == 1)
        {
            foreach (var mite in books)
            {
                if (!mite.Flood || !mite.Flood.Running) continue;
                if (mite.Broken)
                {
                    if (!frozeInk && mite.Flood.InkFrozen)
                    {
                        Debug.Log($"INK HELD at {pos} with {mite.Flood.SecondsLeft:F2}s left");
                        frozeInk = true;
                    }
                    continue;
                }
                float dx = mite.transform.position.x - pos.x;
                float height = pos.y - mite.Floor;
                if (dx < -.1f || dx > 8 || height < 1.4f || height > 7 || player.IsGrounded) continue;
                // Carry the glide across the gap, then drop onto the moving book.
                PlayerController.DemoGlideHeld = PlayerController.DemoJumpHeld = true;
                if (dx < 1.35f && !player.IsStamping)
                {
                    PlayerController.DemoStampDown = true;
                    Debug.Log($"FLOOD STAMP at {pos} over {mite.transform.position}");
                }
                return true;
            }
        }
        if (currentLevel != 2) return false;
        var watcher = rays[0];
        if (sun.Fighting && sun.Phase == 3 && sun.Remaining > 0)
            watcher = rays[^1];
        else if (pos.x < 112 || pos.x > 116) return false;
        if (watcher.Returned) return false;
        PlayerController.DemoMoveX = 0;
        PlayerController.DemoGlideHeld = PlayerController.DemoJumpHeld = false;
        if (watcher.Outbound && Vector2.Distance(watcher.StarPosition, pos + Vector3.up * .82f) < 2.4f)
        {
            player.GetComponent<ShadowStitch>().Weave();
            Debug.Log($"RETURN input at {pos} t={elapsed:F2} seals={sun.Remaining}");
        }
        return true;
    }

    private static void Finish(int result)
    {
        EditorApplication.update -= Tick;
        SessionState.SetBool(Prefix + "Active", false);
        Time.captureFramerate = 0;
        PlayerController.DemoInputOverrideActive = false;
        EditorApplication.Exit(result);
    }
}
