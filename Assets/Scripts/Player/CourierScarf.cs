using UnityEngine;

namespace VesperTwilightCourier
{
    // The scarf is tied to the interpolated neck, independent of the collision body.
    // Equal-length links catch up behind the player on a turn. Two thread edges follow the same silk.
    internal sealed class CourierScarf
    {
        const int Count = 16;
        readonly Vector2[] links = new Vector2[Count];
        readonly LineRenderer border, cloth, edge;
        readonly SpriteRenderer aura, pin, gleam;
        readonly PlayerController player;
        readonly Rigidbody2D body;
        readonly SpriteRenderer[] stitches = new SpriteRenderer[3];
        bool settled;
        int progress = -1;

        public CourierScarf(Transform owner, PlayerController player, Sprite light, Sprite white, Material fabric)
        {
            this.player = player;
            body = player.GetComponent<Rigidbody2D>();
            aura = EclipseArt.Layer(owner, light, Vector2.zero, 3.5f, new Color(.32f, .86f, 1, .64f), 7);
            pin = EclipseArt.Layer(owner, white, Vector2.zero, .095f, new Color(1, .9f, .53f), 12);
            pin.transform.rotation = Quaternion.Euler(0, 0, 45);
            gleam = EclipseArt.Layer(owner, light, Vector2.zero, .65f, new Color(1, .72f, .2f, .83f), 11);
            border = Strip(owner, fabric, "Gilt hem", .216f, .067f, EclipseArt.Gold, new Color(.38f, .85f, 1), 8);
            cloth = Strip(owner, fabric, "Night silk", .155f, .031f, new Color(.28f, .21f, .65f), new Color(.25f, .48f, .95f), 9);
            edge = Strip(owner, fabric, "Pearl thread", .029f, .019f, Color.white, EclipseArt.Ice, 9);
            for (int i = 0; i < stitches.Length; ++i)
            {
                var gem = EclipseArt.Layer(owner, white, Vector2.zero, .073f, EclipseArt.Gold, 10);
                gem.enabled = false;
                gem.transform.rotation = pin.transform.rotation;
                stitches[i] = gem;
            }
        }

        static LineRenderer Strip(Transform owner, Material material, string name, float from, float to,
            Color start, Color end, int order)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(owner, false);
            line.sharedMaterial = material;
            line.sortingOrder = order;
            line.positionCount = Count;
            line.startWidth = from;
            line.endWidth = to;
            line.startColor = start;
            line.endColor = end;
            line.numCornerVertices = 2;
            line.numCapVertices = 3;
            return line;
        }

        public void Animate(int recovered)
        {
            if (progress != recovered)
            {
                progress = recovered;
                for (int i = 0; i < stitches.Length; i++) stitches[i].enabled = recovered >= (i+1)*3;
                border.endColor = recovered >= Letters.Count ? new Color(1, .86f, .4f) : EclipseArt.Ice;
            }

            Vector2 feet = player.transform.position;
            float facing = player.FacingDirection;
            var velocity = body.linearVelocity;
            bool quiet = CourierOptions.Calm;
            float speed = Mathf.Clamp01(velocity.magnitude / 12);
            Vector2 neck = feet + new Vector2(-.02f * facing, 1.23f * player.transform.localScale.y);
            aura.transform.position = feet + Vector2.up * .93f;
            pin.transform.position = gleam.transform.position = neck + Vector2.right * (.08f * facing);
            float shine = quiet ? 0 : .5f + .5f * Mathf.Sin(Time.time * 3.4f);
            float power = !quiet && (player.Silk.Attached || player.IsDashing) ? .82f : .16f * speed;
            gleam.transform.localScale = Vector3.one * (.66f + .14f * shine + power);
            aura.transform.localScale = new Vector3(3.05f + power + .18f * shine, 3.95f + power, 1);

            float step = (1.18f + .95f * speed + .52f * power) / (Count - 1);
            bool reset = !settled || (neck - links[0]).sqrMagnitude > 9;
            links[0] = neck;
            settled = true;
            float ease = reset || quiet ? 1 : 1 - Mathf.Exp(-22 * Time.deltaTime);
            for (int i = 1; i < Count; ++i)
            {
                float f = (float)i / (Count-1);
                float wave = quiet ? .15f : Mathf.Sin(Time.time * (4.6f + 3 * speed) - 8.3f * f) * (.28f + speed * .22f);
                Vector2 wind = new Vector2(-facing * (.95f - f*.14f), .2f - (1-speed) * (f+.19f) + wave);
                wind -= velocity * .062f;
                Vector2 link = Vector2.Lerp(links[i] - links[i-1], wind.normalized * step, ease);
                if (link.sqrMagnitude < .00001f) link = wind;
                links[i] = links[i-1] + link.normalized * step;
            }
            for (int i = 0; i < Count; ++i)
            {
                var tangent = links[Mathf.Min(Count-1, i+1)] - links[Mathf.Max(0, i-1)];
                border.SetPosition(i, links[i]);
                cloth.SetPosition(i, links[i]);
                edge.SetPosition(i, links[i] - facing * Vector2.Perpendicular(tangent).normalized *
                    Mathf.Lerp(.083f,.025f, (float)i / (Count-1)));
            }
            for (int i = 0; i < stitches.Length; i++) stitches[i].transform.position = links[14 - 3*i];
        }
    }
}
