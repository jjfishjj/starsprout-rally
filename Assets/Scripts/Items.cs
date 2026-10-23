using UnityEngine;

namespace StarSproutRally
{
    public enum ItemType { None, Boost, Pulse, Mine, Shield }

    public sealed class ItemBox : MonoBehaviour
    {
        float readyAt;
        float baseY;
        Renderer[] renderers;

        void Start()
        {
            baseY = transform.position.y;
            renderers = GetComponentsInChildren<Renderer>();
        }

        void Update()
        {
            transform.Rotate(20f * Time.deltaTime, 45f * Time.deltaTime, 0);
            Vector3 position = transform.position;
            position.y = baseY + Mathf.Sin(Time.time * 2.5f + transform.position.x) * .18f;
            transform.position = position;
            bool ready = Time.time >= readyAt;
            foreach (Renderer itemRenderer in renderers) itemRenderer.enabled = ready;
        }
        void OnTriggerEnter(Collider other)
        {
            var kart = other.GetComponentInParent<KartController>();
            if (!kart || kart.HeldItem != ItemType.None || Time.time < readyAt) return;
            ItemType[] pool = { ItemType.Boost, ItemType.Pulse, ItemType.Mine, ItemType.Shield };
            kart.HeldItem = pool[Random.Range(0, pool.Length)]; kart.ItemsCollected++; readyAt = Time.time + 4f;
        }
    }

    public sealed class ItemProjectile : MonoBehaviour
    {
        KartController owner; bool forward; float life = 8f;
        public static void Spawn(KartController owner, bool forward)
        {
            var go = GameObject.CreatePrimitive(forward ? PrimitiveType.Sphere : PrimitiveType.Cylinder);
            go.name = forward ? "Pulse Orb" : "Glow Mine";
            go.transform.position = owner.transform.position + owner.transform.forward * (forward ? 2f : -2f) + Vector3.up * .4f;
            go.transform.rotation = owner.transform.rotation;
            go.transform.localScale = forward ? Vector3.one * .65f : new Vector3(1.1f, .18f, 1.1f);
            RuntimeArt.Apply(go.GetComponent<Renderer>(), forward ? new Color(.25f, .9f, 1f) : new Color(1f, .2f, .65f), true);
            var col = go.GetComponent<Collider>(); col.isTrigger = true;
            var p = go.AddComponent<ItemProjectile>(); p.owner = owner; p.forward = forward;
        }
        void Update()
        {
            if (forward) transform.position += transform.forward * 28f * Time.deltaTime;
            life -= Time.deltaTime; if (life <= 0) Destroy(gameObject);
        }
        void OnTriggerEnter(Collider other)
        {
            var kart = other.GetComponentInParent<KartController>();
            if (!kart || kart == owner) return;
            kart.Hit(); Destroy(gameObject);
        }
    }
}
