using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VesperTwilightCourier;

public static partial class LevelBuilder
{
    private sealed class District
    {
        readonly BuiltAssets a;
        readonly Transform root;
        readonly bool archive;
        readonly Sprite deck;
        readonly List<PlatformFootprint> path = new();
        int count, checkpoint;

        public District(BuiltAssets art, Transform route, bool library)
        {
            a=art;
            root=route;
            archive=library;
            string asset="Assets/Resources/Visions/"+(library ? "Shelf" : "Perch")+".png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(asset);
            if (importer.textureType!=TextureImporterType.Sprite || importer.spriteImportMode!=SpriteImportMode.Single)
            {
                importer.textureType=TextureImporterType.Sprite;
                importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true;
                importer.mipmapEnabled=true;
                importer.textureCompression=TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            deck=AssetDatabase.LoadAssetAtPath<Sprite>(asset);
            if(!deck) throw new System.Exception("Cannot load district deck "+asset);
        }

        public void Floor(string name,float start,float end,float y,bool shard=true)
        {
            float width=end-start;
            float thickness=archive ? 1.5f : 1.1f;
            path.Add(new PlatformFootprint { name=name,minX=start,maxX=end,minY=y-thickness,maxY=y });
            var floor=new GameObject(name);
            floor.transform.SetParent(root,false);
            floor.transform.position=new Vector2((start+end)*.5f,y-thickness*.5f);
            floor.AddComponent<BoxCollider2D>().size=new Vector2(width,thickness);
            // The art includes transparent padding. Align the painted walking edge to the collider.
            int tiles=Mathf.Max(1,Mathf.RoundToInt(width/13));
            float span=width/tiles;
            for(int i=0;i<tiles;i++)
            {
                var panel=new GameObject("Carved span").AddComponent<SpriteRenderer>();
                panel.transform.SetParent(floor.transform,false);
                panel.sprite=deck;
                float h=Mathf.Clamp(span/3.05f,2.8f,5.6f);
                panel.transform.localScale=new Vector3(span*1.013f/deck.bounds.size.x,h/deck.bounds.size.y,1);
                panel.transform.localPosition=new Vector2(span*(i+.5f)-width*.5f,thickness*.5f-h*(archive?.216f:.199f));
                panel.sortingOrder=1;
                panel.flipX=i%2==1;
            }
            if(shard) Gem(start+width*.61f,y+1.16f);
        }

        public void Gem(float x,float y) => CreateShard(++count,new Vector2(x,y),a,root);
        public void Save(string title,float x,float y) => PlaceLantern(++checkpoint,title,x,y,a,root);
        public void Sign(string title,float x,float y,string text) => MarkSection(title,x,y,text,a,root);
        public void Break(string title,float l,float r,float y) => CreateCrumblingPlatform(title,l,r,y,.84f,a,root,path);
        public void Scythe(float x,float y,float length,float speed,float phase=0) =>
            CreatePendulumScythe("Clock blade",new Vector2(x,y+length+1.15f),length,46,speed,phase,a,root);
        public void Spikes(float x,float y,float width,float phase) =>
            CreatePopUpSpikes("Teeth",new Vector2(x,y),width,PopUpSpikes.TrapMode.TimedCycle,phase,a,root);
        public void Hunter(float x,float y) => CreateGargoyle("Winged debt",new Vector2(x,y),5.5f,4.35f,a,root);
        public void Caster(float x,float y) => CreatePlagueCaster("Ash scribe",new Vector2(x,y),a,root);
        public void Warden(float x,float y,int pips,bool flying) => Keeper(x,y,pips,flying,a,root);
        public GameObject Wind(float l,float r,float y,float speed=6.5f) =>
            CreateWind("Slipstream",l,r,y-1.4f,y+6,speed,a,root);
        public StormRelay Switch(string name,float x,float gate,float y,GameObject gust=null) =>
            BuildRelayGate(name,x,gate,y,a,root,gust);
        public void Vent(float x,float y,float rise) =>
            CreateRooftopUpdraft("Lift",new Vector2(x,y),5,rise+.6f,9,a,root);

        public void Prism(float x,float y,float radius=1.48f,float motion=0,bool flight=false)
        {
            var gate=new GameObject(flight ? "Sky needle" : "Glass lock").AddComponent<PrismLock>();
            gate.transform.SetParent(root,false);
            gate.transform.position=new Vector2(x,y);
            var wall=gate.GetComponent<BoxCollider2D>();
            wall.size=new Vector2(.36f,flight?19:12);
            wall.offset=flight ? Vector2.zero : Vector2.up*2;
            gate.halfWindow=radius;
            gate.drift=motion;
            gate.relay=flight;
            gate.overAbyss=flight && !path.Exists(span => span.minX<=x && x<=span.maxX);
            gate.gleam=a.softParticleSprite;
            gate.facet=a.uiWardDiamond;
            gate.white=a.uiWhiteSprite;
            gate.seal=a.propEclipseSeal;
        }

        public void Race(float start,float y,float end,float seconds,StormRelay valve=null)
        {
            var wave=new GameObject(valve ? "Ink well" : "Nightfall").AddComponent<Undertow>();
            wave.transform.SetParent(root,false);
            wave.transform.position=new Vector2(start,y);
            wave.finishX=end;
            wave.duration=seconds;
            wave.drain=valve;
            wave.rise=valve ? valve.transform.position.y-y+.6f : 0;
            wave.horizontal=!valve;
            wave.white=a.uiWhiteSprite;
            wave.foam=a.waterFrames[0];
            wave.glow=a.softParticleSprite;
        }

        public LevelGoal Finish(float x,float y,float wall) => FinishRoute(a,root,path,x,y,wall,
            archive ? new Color(.52f,.94f,.79f) : new Color(1,.65f,.88f));
    }

    private static void BuildFloodgateArchive(BuiltAssets a,Transform root,float exit)
    {
        var d=new District(a,root,true);
        d.Floor("Intake",-2,25,0);
        d.Sign("THE BORROWED KEY",5,0,"JUMP  ·  X / B TO DASH THROUGH GOLD");
        d.Prism(17,3.1f,2);
        d.Floor("Index",31,44,1.5f);
        d.Spikes(38,1.5f,2.5f,.17f);
        d.Floor("Locksmith",51,76,2);
        d.Sign("COUNTERWEIGHT",54,2,"E / CLICK  ·  SHOOT THE RED SEAL");
        d.Switch("Clerk",66,73,2);
        d.Break("Paper I",82,87,3);
        d.Break("Paper II",93,98,4);
        d.Floor("The lower stacks",104,127,4);
        d.Save("First stack",107,4);
        d.Sign("SUNKEN STACKS",113,4,"HOLD GLIDE IN STEAM  ·  TURN LEFT ABOVE");
        d.Floor("First pump",132,144,5);
        d.Spikes(138,5,3,.45f);
        d.Floor("Chimney",150,167,4);
        d.Vent(162,4,11);
        d.Floor("East gallery",141,157,15);
        d.Floor("West gallery",117,134,15);
        d.Scythe(146,15,4.5f,2.15f);
        d.Gem(137.5f,17.8f);
        var first=d.Switch("West drain",121,168,15);
        first.message="DRAIN OPEN  ·  RETURN EAST";
        d.Race(120,4,168,15,first);
        StackWall(168,4,15,a,root);

        d.Floor("Ferryman",173,198,15);
        d.Save("Ferryman",176,15);
        d.Sign("THE TOLL",181,15,"JUMP THE SWEEP  ·  SHOOT ON BLUE");
        d.Warden(193,15,4,false);
        d.Floor("Broken clock",206,215,16);
        d.Scythe(211,16,4.8f,2.55f);
        d.Floor("Folio",221,231,17.6f);
        d.Caster(228,17.6f);
        d.Floor("Hinge",238,258,18);
        d.Prism(249,21.25f,1.36f,.6f);
        d.Floor("Bindery",265,285,18);
        d.Save("Bindery",268,18);
        d.Sign("THE LEDGER",274,18,"A THOUSAND COURIERS  ·  NONE RETURNED");
        d.Hunter(283,22.5f);
        d.Break("Paper III",292,297,19);
        d.Break("Paper IV",303,308,20.3f);
        d.Break("Paper V",315,320,19);
        d.Floor("Ledger guard",327,351,18);
        d.Warden(345,18,5,true);
        d.Floor("Drowned census",358,376,18);
        d.Save("Drowned census",361,18);
        d.Sign("SECOND STACK",365,18,"THE LAST NAME IS YOURS");
        d.Floor("Index wheel",382,392,19.5f);
        d.Scythe(388,19.5f,4.2f,2.75f,.4f);
        d.Floor("Piston",398,409,18);
        d.Floor("Flood chamber",416,432,19);
        d.Vent(427,19,12);
        d.Floor("Return bridge",409,422,31);
        d.Floor("Reverse gears",391,402,32.4f);
        d.Spikes(396,32.4f,3,.33f);
        d.Floor("The signature",368,384,31);
        var drain=d.Switch("Last drain",372,433,31);
        drain.message="SIGNED BY MALAKOR  ·  RETURN EAST";
        d.Race(373,18,433,14.4f,drain);
        StackWall(433,18,31,a,root);
        d.Gem(405.5f,34.2f);
        d.Floor("Foundry",438,456,31);
        d.Save("Foundry",441,31);
        d.Prism(451,34.3f,1.34f,.85f);
        d.Break("Torn leaf",463,468,32.5f);
        d.Floor("The keeper",475,496,34);
        d.Warden(490,34,5,false);
        d.Floor("Brass key",503,514,35.4f);
        d.Hunter(509,39);
        d.Floor("Vault",521,584,ArchiveFloor,false);
        d.Sign("THE ARCHIVIST",523,37,"BREAK ITS WATCH  ·  FREE THE NAMES");
        d.Save("Vault",533,37);
        d.Gem(529,38);
        var owl = new GameObject("The Archivist").AddComponent<Archivist>();
        owl.transform.SetParent(root,false);
        owl.transform.position=new Vector2(550,37);
        owl.entrance=Chains(537,37,a,root);
        owl.entrance.SetActive(false);
        owl.exit=Chains(563,37,a,root);
        owl.glow=a.softParticleSprite;
        owl.white=a.uiWhiteSprite;
        owl.orb=a.vfxEclipseOrb;
        owl.diamond=a.uiWardDiamond;
        owl.seal=a.propEclipseSeal;
        foreach (int side in new[] {-1,1})
        {
            CreateArenaAmmoSpawner("Vault wisp", new Vector2(550+side*6,38), a, root);
            root.GetChild(root.childCount-1).GetComponent<ArenaAmmoSpawner>().healAmount = 7;
        }
        d.Finish(exit,37,584);
    }

    // The west switch sits on the balcony behind the lift. A lower wall prevents bypassing it.
    private static void StackWall(float x,float bottom,float top,BuiltAssets a,Transform root)
    {
        float height=top-bottom+12;
        var wall=Chains(x,bottom,a,root);
        wall.transform.position=new Vector2(x,top-height*.5f);
        wall.GetComponent<BoxCollider2D>().size=new Vector2(1.5f,height);
        wall.GetComponent<SpriteRenderer>().size=new Vector2(1.5f,height);
    }
}
