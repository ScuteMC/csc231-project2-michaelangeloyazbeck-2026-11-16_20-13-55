using UnityEngine;

namespace VesperTwilightCourier
{
    // Authored spans use the same roof coordinates as DistrictBuilder and CrownBuilder.
    // Each creature stays with its ledge. No encounters are picked at random.
    public sealed class RouteEncounters : MonoBehaviour
    {
        Sprite book, ray;

        static Sprite ReadArt(string name, float pivotY)
        {
            var t = Resources.Load<Texture2D>("Visions/" + name);
            var sprite = Sprite.Create(t, new Rect(0, 0, t.width, t.height),
                new Vector2(.5f, pivotY), t.width, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        public void Build(GameManager game)
        {
            var art = Object.FindAnyObjectByType<PrismLock>();
            var route = new GameObject("Keepers of the post").transform;
            var floods = Object.FindObjectsByType<Undertow>();
            book = ReadArt("Bookmite", .04f);
            void Mite(float left, float right, float floor, bool lesson = false)
            {
                var beetle = new GameObject("Bookmite").AddComponent<Bookmite>();
                beetle.transform.SetParent(route, false);
                beetle.Prepare(game, book, art, left, right, floor, lesson);
                foreach (var pool in floods)
                    if (!pool.horizontal && left >= pool.transform.position.x && right <= pool.finishX)
                        beetle.Flood = pool;
            }
            if (game.CurrentLevel == 1)
            {
                Mite(56, 61, 2, true);  // Locksmith
                Mite(154, 159, 4);     // Approach to the first steam lift
                Mite(331, 338, 18);    // Ledger guard
                Mite(400, 407, 18);    // Flood chamber
                Mite(478, 484, 34);    // Below the last keeper
                return;
            }

            ray = ReadArt("StormRay", .695f);
            void Watch(float x, float y, bool lesson = false, HollowSun boss = null)
            {
                var watcher = new GameObject("Storm Ray").AddComponent<StormRay>();
                watcher.transform.SetParent(route, false);
                watcher.Prepare(game, ray, art, new Vector2(x, y), lesson, boss);
            }

            Watch(119, 8.7f, true);  // Wind chapel
            Mite(189, 195, 4);
            Watch(242, 11.6f);       // Comet, first eclipse
            Watch(340, 14.3f);       // Sky well
            Mite(415, 421, 20.2f);
            Watch(424, 26);          // The counterwind
            Watch(511, 28);          // High nave
            Mite(589, 595, 22.9f);
            Watch(748.5f, 30.8f, boss: Object.FindAnyObjectByType<HollowSun>());
        }

        void OnDestroy()
        {
            if (book) Destroy(book);
            if (ray) Destroy(ray);
        }
    }
}
