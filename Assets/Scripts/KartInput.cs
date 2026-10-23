using UnityEngine;

namespace StarSproutRally
{
    public struct KartInput
    {
        public float Throttle, Steer;
        public bool Brake, Drift, UseItem, Reset;
    }

    public interface IKartDriver { KartInput ReadInput(KartController kart); }

    public sealed class PlayerDriver : MonoBehaviour, IKartDriver
    {
        bool useItemQueued, resetQueued;
        int debugWaypoint = 1;
        float debugItemTimer;
        [System.NonSerialized] public bool DebugAutopilot;

        void Update()
        {
            useItemQueued |= Input.GetKeyDown(KeyCode.E);
            resetQueued |= Input.GetKeyDown(KeyCode.R);
        }

        public KartInput ReadInput(KartController kart)
        {
            if (DebugAutopilot)
            {
                var points = RaceManager.Instance.Waypoints;
                if (points.Count == 0) return default;
                Vector3 local = kart.transform.InverseTransformPoint(points[debugWaypoint]);
                if (local.magnitude < 10f) debugWaypoint = (debugWaypoint + 1) % points.Count;
                float steer = Mathf.Clamp(local.x / Mathf.Max(2f, local.magnitude * .35f), -1f, 1f);
                debugItemTimer -= Time.deltaTime;
                bool use = kart.HeldItem != ItemType.None && debugItemTimer <= 0f;
                if (use) debugItemTimer = 1.5f;
                return new KartInput { Throttle = 1f, Steer = steer, Drift = Mathf.Abs(steer) > .58f, UseItem = use };
            }

            var input = new KartInput
            {
                Throttle = Input.GetAxisRaw("Vertical"),
                Steer = Input.GetAxisRaw("Horizontal"),
                Brake = Input.GetKey(KeyCode.Space),
                Drift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                UseItem = useItemQueued,
                Reset = resetQueued
            };
            useItemQueued = false;
            resetQueued = false;
            return input;
        }
    }

    public sealed class AIDriver : MonoBehaviour, IKartDriver
    {
        public int waypoint;
        float itemTimer;

        public KartInput ReadInput(KartController kart)
        {
            var points = RaceManager.Instance.Waypoints;
            if (points.Count == 0) return default;
            Vector3 local = kart.transform.InverseTransformPoint(points[waypoint]);
            if (local.magnitude < 10f) waypoint = (waypoint + 1) % points.Count;
            float steer = Mathf.Clamp(local.x / Mathf.Max(2f, local.magnitude * .35f), -1f, 1f);
            itemTimer -= Time.deltaTime;
            bool use = kart.HeldItem != ItemType.None && itemTimer <= 0f;
            if (use) itemTimer = Random.Range(2.5f, 6f);
            return new KartInput { Throttle = 1f, Steer = steer, Drift = Mathf.Abs(steer) > .58f, UseItem = use };
        }
    }
}
