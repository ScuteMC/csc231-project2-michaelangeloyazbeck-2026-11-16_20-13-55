using System;
using UnityEngine;

namespace VesperTwilightCourier
{
    // Both sweep tests and trigger hits use the same receiver.
    public sealed class EclipseTarget : MonoBehaviour
    {
        public Func<bool> Strike;
    }

    internal static class EclipseArt
    {
        internal static readonly Color Gold = new Color(1f, .69f, .24f);
        internal static readonly Color Ice = new Color(.32f, 1f, .98f);
        internal static readonly Color Rose = new Color(1f, .16f, .36f);

        internal static SpriteRenderer Layer(Transform parent, Sprite sprite, Vector2 local, float width,
            Color tint, int order)
        {
            var image = new GameObject(sprite.name).AddComponent<SpriteRenderer>();
            image.transform.SetParent(parent, false);
            image.transform.localPosition = local;
            image.sprite = sprite;
            image.sortingOrder = order;
            image.color = tint;
            image.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);
            return image;
        }

        internal static CircleCollider2D Receiver(Transform root, float radius, Func<bool> onStrike)
        {
            var circle = root.gameObject.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = radius;
            root.gameObject.AddComponent<EclipseTarget>().Strike = onStrike;
            return circle;
        }
    }

    // The warning and damage use exactly the same world-space rectangle.
    internal sealed class SunRay
    {
        readonly SpriteRenderer rim, heart;
        readonly Bounds bounds;
        readonly float warning;
        readonly int damage;
        float age;
        bool fired;

        public SunRay(Transform owner, Sprite white, Vector2 center, Vector2 size, float delay, int hit)
        {
            warning = delay;
            damage = hit;
            bounds = new Bounds(center, new Vector3(size.x, size.y, 4));
            rim = EclipseArt.Layer(owner, white, Vector2.zero, 1, EclipseArt.Rose, 7);
            heart = EclipseArt.Layer(owner, white, Vector2.zero, 1, Color.white, 8);
            rim.transform.position = heart.transform.position = center;
            Draw(0);
        }

        void Draw(float progress)
        {
            Vector3 dims = bounds.size;
            dims.x /= rim.sprite.bounds.size.x;
            dims.y /= rim.sprite.bounds.size.y;
            rim.transform.localScale = dims;
            rim.color = fired ? EclipseArt.Rose : new Color(1f, .25f, .14f, .12f + .28f * progress);
            float thickness = fired ? .56f : .035f + progress * .09f;
            if (bounds.size.x > bounds.size.y) dims.y *= thickness;
            else dims.x *= thickness;
            heart.transform.localScale = dims;
            heart.color = fired ? Color.white : EclipseArt.Gold;
        }

        public bool Tick(Collider2D player, PlayerHealth health)
        {
            age += Time.deltaTime;
            if (!fired && age >= warning)
            {
                fired = true;
                AudioManager.Instance?.PlayZap();
                CameraController.Instance?.TriggerShake(.12f, .09f);
            }
            Draw(Mathf.Clamp01(age / warning));
            if (fired && bounds.Intersects(player.bounds))
                health.TakeDamage(damage, bounds.center);
            if (age < warning + .32f) return false;
            Clear();
            return true;
        }

        public void Clear()
        {
            UnityEngine.Object.Destroy(rim.gameObject);
            UnityEngine.Object.Destroy(heart.gameObject);
        }
    }
}
