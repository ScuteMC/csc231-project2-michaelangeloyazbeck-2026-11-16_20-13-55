using System;
using UnityEngine;
using VesperTwilightCourier;

// The campaign driver uses the same C/LB gestures as the isolated roof tests.
// It has to reach the starting roofs and survive the landings as well.
internal static partial class Project3RouteProbe
{
    static readonly float[] Approach = {25.3f, 112.4f, 219, 39, 195, 273, 78, 298, 444};
    static int reading = -1, hooks;
    static float unhooked, nearest;
    static bool swinging, parried, picture;
    static Vector2 near;

    static bool HighRoad(GameManager game, PlayerController pc, Rigidbody2D rb, float x)
    {
        PlayerController.DemoSilkHeld = false;
        if (!WithLetters) return false;
        float t = game.ElapsedTime;
        if (reading >= 0 && (Letters.Found(reading) || x < Approach[reading]-3))
        {
            if (Letters.Found(reading))
            {
                Debug.Log($"DELIVERED {reading+1} at {pc.Silk.Grip} hooks={hooks} total={Letters.Recovered()}");
                if (hooks != Letters.All[reading].Rings.Length) throw new Exception("Unexpected swing count " + hooks);
                if (photos) Capture("Run_Post_" + (reading+1));
            }
            reading = -1;
        }
        if (reading < 0)
        {
            int first = game.CurrentLevel * Letters.PerDistrict;
            for (int i = first; i < first + Letters.PerDistrict; ++i)
            {
                if (x < Approach[i] || x > Approach[i]+2 || Letters.Found(i)) continue;
                reading = i;
                Debug.Log($"MAIL {i+1} approach {pc.Silk.Grip} at {t:F2}");
                hooks = 0;
                unhooked = -1;
                nearest = 1000;
                swinging = picture = parried = false;
                break;
            }
        }
        if (reading < 0) return false;
        var silk = pc.Silk;
        var letter = Letters.All[reading];
        if (swinging && !silk.Attached)
        {
            Debug.Log($"MAIL {reading+1} release at {silk.Grip} v={rb.linearVelocity} hp={game.playerHealth.CurrentHealth}");
            unhooked = t;
        }
        if (!swinging && silk.Attached)
        {
            ++hooks;
            Debug.Log($"MAIL {reading+1} catch {hooks} at {silk.Grip}");
        }
        swinging = silk.Attached;
        if (!parried && (reading == 5 || reading == 7 || reading == 8))
        {
            foreach (var col in Physics2D.OverlapCircleAll(silk.Grip, 2.35f))
            {
                if (!col.GetComponent<SwoopEnemy>()) continue;
                parried = true;
                pc.GetComponent<ShadowStitch>().Weave();
                Debug.Log($"MAIL {reading+1} parry at {silk.Grip} hunter {col.transform.position}");
                break;
            }
        }
        if (swinging && photos && !picture && silk.Angle > -.24f && hooks == letter.Rings.Length)
        {
            picture = true;
            Capture("Run_Swing_" + (reading+1));
        }
        float distance = Vector2.Distance(silk.Grip, letter.Address);
        if (distance < nearest) { nearest = distance; near = silk.Grip; }
        if (x > letter.Address.x + 2)
            throw new Exception($"Missed letter {reading+1}, {hooks} swings, nearest {nearest:F2} at {near} target {letter.Address}");
        PlayerController.DemoSilkHeld = unhooked < 0 || t - unhooked > .14f;
        PlayerController.DemoGlideHeld = !swinging && unhooked > 0 && rb.linearVelocity.y <= .5f;
        PlayerController.DemoJumpHeld = false;
        return true;
    }
}
