using UnityEngine;
using VesperTwilightCourier;

public static partial class LevelBuilder
{
    private static void Bell(float x, float y, BuiltAssets a, Transform route, bool quick = false)
    {
        var cantor = new GameObject("Cantor").AddComponent<Cantor>();
        cantor.transform.SetParent(route, false);
        cantor.transform.position = new Vector2(x,y);
        cantor.quick = quick;
        cantor.white = a.uiWhiteSprite;
        cantor.glow = a.softParticleSprite;
        cantor.facet = a.uiWardDiamond;
    }

    private static LevelGoal BuildEclipseCrown(BuiltAssets a,Transform root,float exit)
    {
        var d=new District(a,root,false);
        d.Floor("Cloud harbor",-2,27,0);
        d.Sign("CLOUD HARBOR",4,0,"DASH THROUGH BLUE  ·  IT REFILLS YOUR DASH");
        d.Prism(15,3.35f,1.88f,0,true);
        d.Sign("FLY THE THREAD",23,0,"JUMP  ·  HOLD GLIDE  ·  X / B AT EACH BLUE");
        d.Wind(25,63,0);
        d.Prism(39,3.55f,1.72f,0,true);
        d.Prism(53,3.25f,1.68f,0,true);
        d.Gem(46,3.6f);
        d.Floor("Gale",61,81,.4f);
        d.Save("Gale",64,.4f);
        d.Warden(76,.4f,4,true);
        d.Floor("The bell",89,100,2);
        d.Sign("FIRST BELL",80,.4f,"SHOOT THE BELL OR DASH THROUGH ITS EYE");
        Bell(96,4.35f,a,root);
        d.Floor("Wind chapel",107,132,3.3f);
        d.Sign("WIND CHAPEL",110,3.3f,"SHOOT THE SEAL TO WAKE THE CURRENT");
        d.Switch("Bell",122,128,3.3f,d.Wind(130,181,3.3f,7.8f));
        d.Prism(146,6.9f,1.55f,.6f,true);
        d.Prism(163,6.45f,1.55f,.5f,true);
        d.Gem(155,6.7f);
        d.Floor("Ninth bell",179,199,4);
        d.Save("Ninth bell",182,4);
        d.Sign("NIGHTFALL",190,4,"OUTRUN THE ECLIPSE  ·  KEEP MOVING");
        d.Race(197,4,286,10.6f);
        d.Break("Glass stair",205,212,5.3f);
        d.Break("Broken arch",219,224,6.5f);
        d.Floor("Comet",232,245,5.8f);
        d.Spikes(239,5.8f,2.7f,.57f);
        d.Wind(243,285,5.8f);
        d.Prism(256,9.4f,1.57f,.65f,true);
        d.Prism(272,9.1f,1.5f,.55f,true);
        d.Gem(262,9);
        d.Floor("The aether",283,305,6);
        d.Save("Aether",291,6);
        d.Sign("FALLEN CHOIR",299,6,"THE WIND CARRIES A THOUSAND VOICES");
        d.Floor("Counterpoint",312,325,7.4f);
        d.Caster(322,7.4f);
        d.Hunter(318,11.6f);
        d.Floor("Gust",332,348,9);
        d.Vent(343,9,10);
        d.Sign("SKY WELL",335,9,"RIDE THE VENT  ·  LEAVE HIGH TO THE RIGHT");
        d.Floor("Flying buttress",349,370,18.5f);
        Bell(364,21.1f,a,root);
        d.Floor("Crown ward",377,404,19);
        d.Save("Crown ward",380,19);
        d.Warden(398,19,5,true);
        d.Spikes(389,19,2.2f,.29f);

        d.Floor("The rain",411,427,20.2f);
        d.Sign("COUNTERWIND",414,20.2f,"AMBER PUSHES BACK  ·  DASH AT THE CREST");
        d.Wind(425,440,20.2f,-4.8f);
        d.Prism(434,23.6f,1.4f,.52f,true);
        d.Floor("Last chime",441,451,20);
        d.Hunter(448,24);
        d.Break("Glass spine",458,464,21.5f);
        d.Floor("The wheel",471,489,22);
        d.Scythe(476,22,4.7f,2.9f,.75f);
        Bell(487,24.25f,a,root,true);
        d.Floor("High nave",496,518,22.5f);
        d.Save("High nave",499,22.5f);
        d.Sign("HIGH NAVE",503,22.5f,"TIME THE THREE NEEDLES IN ONE FLIGHT");
        d.Switch("Nave",510,515,22.5f,d.Wind(516,582,22.5f,7.5f));
        d.Prism(531,26.1f,1.4f,.72f,true);
        d.Prism(548,25.9f,1.34f,.75f,true);
        d.Prism(566,25.55f,1.32f,.67f,true);
        d.Gem(539,26);
        d.Gem(557,25.6f);

        d.Floor("Tempest",580,604,22.9f);
        d.Save("Tempest",584,22.9f);
        d.Sign("THE LAST COURIER",590,22.9f,"“THIS TIME I BRING THE LIGHT BACK.”");
        d.Switch("Tempest",597,602,22.9f,d.Wind(602,645,22.9f,8));
        d.Race(604,22.9f,718,10.1f);
        d.Prism(618,26.5f,1.52f,.52f,true);
        d.Prism(634,26.1f,1.42f,.6f,true);
        d.Floor("Sunfall",643,653,23.4f);
        Bell(651,26,a,root,true);
        d.Break("Dust",660,665,24.8f);
        d.Floor("Rift",672,681,24);
        d.Wind(680,718,24,7.8f);
        d.Prism(692,27.6f,1.42f,.76f,true);
        d.Prism(707,27.37f,1.32f,.58f,true);
        d.Floor("The last altar",715,771,24.4f,false);
        d.Save("Hollow Sun",724,24.4f);
        d.Gem(721,25.5f);
        var goal=d.Finish(exit,24.4f,771);
        BuildSunArena(a,root,goal);
        return goal;
    }
}
