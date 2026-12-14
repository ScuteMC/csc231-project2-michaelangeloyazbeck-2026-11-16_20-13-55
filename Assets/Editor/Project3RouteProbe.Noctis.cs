using System;
using UnityEngine;
using VesperTwilightCourier;

// Traverse the actual original roofs without moving the transform, granting resources or bypassing boss hits.
internal static partial class Project3RouteProbe
{
    static readonly (float start, float end)[] Leaps =
    {
        (11.65f,14), (21,23), (29.3f,31.5f), (48.5f,53),
        (70.5f,74), (78,86), (95.4f,99), (124,127), (131,134),
        (146.1f,148.5f), (150,164), (175.5f,178.5f), (188,190.5f),
        (200,202), (222,226), (228,239), (260,264), (273,287),
        (307,310), (313,322), (347,349), (350,365), (385.8f,389),
        (405,408), (411,415), (422,438)
    };
    static readonly (float center, float y)[] Vents =
    {
        (53.5f, 8.1f), (102.2f, 9), (193.8f, 9.6f), (205.5f, 11.3f),
        (242.8f, 10), (267.5f, 9.2f), (326, 9), (418, 10.6f), (440.2f, 11.6f)
    };

    static void Noctis(GameManager game, PlayerController pc, Rigidbody2D rb, Vector3 p)
    {
        float t = game.ElapsedTime, x = p.x, y = p.y;
        var boss = game.finalBoss;
        if (game.DeathsCount != previousDeaths || x < previousX - 7)
        {
            Debug.Log($"ROUTE: Noctis retry {previousX:F1} to {x:F1} hp={game.playerHealth.CurrentHealth}");
            respawns++;
            previousDeaths = game.DeathsCount;
        }
        if (game.HighestCheckpointIndex != previousCheckpoint)
        {
            if (!Vigil && game.HighestCheckpointIndex != previousCheckpoint + 1)
                throw new Exception($"Skipped lantern after {previousCheckpoint} in Noctis");
            previousCheckpoint = game.HighestCheckpointIndex;
            Debug.Log($"ROUTE: Noctis lantern {previousCheckpoint} at {t:F1}s x={x:F1}");
        }
        if (t >= report)
        {
            Debug.Log($"NOCTIS {t:F1} {p} hp {game.playerHealth.CurrentHealth} shots {game.LightningAmmo} shards {game.CollectedShards} boss {boss.CurrentHealth} {boss.currentState}");
            report = t + 1.7f;
        }
        stalled = Mathf.Abs(previousX - x) < .009f && x < 454 ? stalled + Time.deltaTime : 0;
        if (stalled > 5 || t > 300 || respawns > 12) throw new Exception("Noctis route stalled at " + p);
        previousX = x;
        if (photos)
        {
            Camera.main.aspect = 16f / 9f;
            Shot(0, x > 7, "Run_City");
            Shot(1, x > 63, "Run_Gate");
            Shot(2, x > 205, "Run_Belfry");
            Shot(3, x > 396, "Run_Bridge");
            Shot(4, x > 461 && boss.CurrentHealth > 0, "Run_Malakor");
            Shot(5, boss.CurrentPhase == 2, "Run_Ward");
        }

        PlayerController.DemoMoveX = 1;
        PlayerController.DemoGlideHeld = false;
        PlayerController.DemoJumpHeld = t < jumpUntil;
        if (x >= 456.1f && !boss.IsDefeated)
        {
            Duel(game, pc, rb, p);
            return;
        }
        if (x > 442) return;

        bool gust = false;
        foreach (var (center, rise) in Vents)
        {
            if (x < center - 1.55f || x > center + 1.7f || y >= rise) continue;
            gust = true;
            PlayerController.DemoMoveX = Mathf.Clamp((center-x) * 2, -.86f, 1);
            if (pc.IsGrounded && t > jumpUntil) JumpAt(t);
            break;
        }
        if (pc.IsGrounded && t > jumpUntil)
        {
            foreach (var (start,end) in Leaps)
                if (x >= start && x <= end) { JumpAt(t); break; }
        }
        bool crossing = (x > 29 && x < 44) || (x > 50 && x < 96) || (x > 96 && x < 112) ||
            (x > 124 && x < 139) || (x > 146 && x < 169) || (x > 175 && x < 183) ||
            (x > 187 && x < 212) || (x > 222 && x < 246) || (x > 260 && x < 292) ||
            (x > 307 && x < 333) || (x > 345 && x < 371) || (x > 385 && x < 394) || (x > 405 && x < 447);
        PlayerController.DemoGlideHeld = !pc.IsGrounded && (gust || crossing && rb.linearVelocity.y <= 0);
        if (game.LightningAmmo > 2 && t > nextShot && x < 423)
        {
            bool threat = false;
            foreach (var col in Physics2D.OverlapBoxAll((Vector2)p + new Vector2(6, 1.5f), new Vector2(10, 7), 0))
            {
                if (col.GetComponent<PatrolEnemy>() || col.GetComponent<SwoopEnemy>() || col.GetComponent<AetherShooterEnemy>())
                { threat = true; break; }
            }
            if (threat)
            {
                PlayerController.DemoFlashDown = true;
                nextShot = t + .46f;
            }
        }
    }

    static void JumpAt(float t)
    {
        PlayerController.DemoJumpHeld = PlayerController.DemoJumpDown = true;
        jumpUntil = t + .51f;
    }

    static void Duel(GameManager game, PlayerController pc, Rigidbody2D rb, Vector3 p)
    {
        var boss = game.finalBoss;
        float t = game.ElapsedTime;
        float dx = boss.transform.position.x - p.x;
        float direction = Mathf.Sign(dx), gap = Mathf.Abs(dx);
        bool stunned = boss.currentState == FinalBossAI.BossState.Stunned;
        bool danger = boss.currentState is FinalBossAI.BossState.Attacking or FinalBossAI.BossState.Dashing
            or FinalBossAI.BossState.Leaping;
        float walk = gap > 8 ? direction : gap < 4 ? -direction : direction * .14f;
        if (game.LightningAmmo < 2 || game.playerHealth.CurrentHealth < 46)
            walk = Mathf.Sin(t * .86f) > 0 ? 1 : -1;
        if (stunned) walk = Mathf.Clamp(dx * 1.6f, -1, 1);
        if (p.x < 457.7f) walk = 1;
        if (p.x > 478.7f) walk = -1;
        if (pc.IsGrounded && t > jumpUntil && (danger && gap < 8 || stunned && gap < 5 || game.LightningAmmo == 0))
            JumpAt(t);
        if (danger && gap < 3.1f) pc.GetComponent<ShadowStitch>().Weave();
        PlayerController.DemoGlideHeld = false;
        if (game.LightningAmmo > 0 && t > nextShot && gap > 1.25f && gap < 14 && p.y < 13)
        {
            walk = direction * .35f;
            PlayerController.DemoFlashDown = true;
            nextShot = t + (stunned ? .335f : .404f);
        }
        PlayerController.DemoMoveX = walk;
    }
}
