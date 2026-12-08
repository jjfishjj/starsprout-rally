using System.Collections.Generic;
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
                return AIDriver.ReadPathInput(kart, ref debugWaypoint, ref debugItemTimer, 1.5f, 1.5f);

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

        public KartInput ReadInput(KartController kart) =>
            ReadPathInput(kart, ref waypoint, ref itemTimer, 2.5f, 6f);

        public static KartInput ReadPathInput(KartController kart, ref int currentWaypoint,
            ref float itemTimer, float itemCooldownMin, float itemCooldownMax)
        {
            RaceManager race = RaceManager.Instance;
            if (kart == null || race == null || race.Waypoints.Count == 0) return default;

            IList<Vector3> points = race.Waypoints;
            currentWaypoint = ((kart.NextCheckpoint % points.Count) + points.Count) % points.Count;
            float turnAngle = GetUpcomingTurnAngle(points, currentWaypoint);
            float lookAheadDistance = CalculateLookAheadDistance(turnAngle);
            Vector3 target = GetLookAheadPoint(points, currentWaypoint, kart.transform.position,
                lookAheadDistance, out float distanceToTurn);

            Vector3 localTarget = kart.transform.InverseTransformPoint(target);
            float steer = Mathf.Clamp(localTarget.x / Mathf.Max(3f, Mathf.Abs(localTarget.z) * .55f), -1f, 1f);
            float steeringAngle = Mathf.Abs(Mathf.Atan2(localTarget.x, localTarget.z) * Mathf.Rad2Deg);
            float throttle = CalculateThrottle(steeringAngle, turnAngle, distanceToTurn, lookAheadDistance);

            itemTimer -= Time.deltaTime;
            bool use = kart.HeldItem != ItemType.None && itemTimer <= 0f;
            if (use) itemTimer = Random.Range(itemCooldownMin, itemCooldownMax);

            return new KartInput
            {
                Throttle = throttle,
                Steer = steer,
                Drift = Mathf.Abs(steer) > .68f && kart.Speed > 8f,
                UseItem = use
            };
        }

        public static float GetUpcomingTurnAngle(IList<Vector3> points, int waypointIndex)
        {
            if (points == null || points.Count < 3) return 0f;
            int current = ((waypointIndex % points.Count) + points.Count) % points.Count;
            int previous = (current - 1 + points.Count) % points.Count;
            int next = (current + 1) % points.Count;
            Vector3 incoming = Flatten(points[current] - points[previous]);
            Vector3 outgoing = Flatten(points[next] - points[current]);
            if (incoming.sqrMagnitude < .001f || outgoing.sqrMagnitude < .001f) return 0f;
            return Vector3.Angle(incoming, outgoing);
        }

        public static float CalculateLookAheadDistance(float turnAngle)
        {
            float corner = Mathf.InverseLerp(15f, 90f, Mathf.Clamp(turnAngle, 0f, 180f));
            return Mathf.Lerp(12f, 7f, corner);
        }

        public static float CalculateThrottle(float steeringAngle, float turnAngle,
            float distanceToTurn, float lookAheadDistance)
        {
            float influenceRange = Mathf.Max(1f, lookAheadDistance * 2.5f);
            float proximity = Mathf.Clamp01(1f - Mathf.Max(0f, distanceToTurn) / influenceRange);
            float cornerPressure = Mathf.Max(Mathf.Abs(steeringAngle), Mathf.Clamp(turnAngle, 0f, 180f) * Mathf.Sqrt(proximity));
            float slowdown = Mathf.InverseLerp(12f, 85f, cornerPressure);
            return Mathf.Lerp(1f, .62f, slowdown);
        }

        public static Vector3 GetLookAheadPoint(IList<Vector3> points, int waypointIndex,
            Vector3 position, float lookAheadDistance, out float distanceToTurn)
        {
            distanceToTurn = 0f;
            if (points == null || points.Count == 0) return position;

            int count = points.Count;
            int current = ((waypointIndex % count) + count) % count;
            int previous = (current - 1 + count) % count;
            Vector3 segmentStart = Flatten(points[previous]);
            Vector3 corner = Flatten(points[current]);
            Vector3 segment = corner - segmentStart;
            float segmentLengthSquared = segment.sqrMagnitude;
            Vector3 projected = segmentLengthSquared > .001f
                ? segmentStart + segment * Mathf.Clamp01(Vector3.Dot(Flatten(position) - segmentStart, segment) / segmentLengthSquared)
                : corner;

            distanceToTurn = Vector3.Distance(projected, corner);
            float remaining = Mathf.Max(0f, lookAheadDistance);
            if (remaining <= distanceToTurn && distanceToTurn > .001f)
                return projected + (corner - projected).normalized * remaining;

            remaining -= distanceToTurn;
            Vector3 from = corner;
            for (int i = 0; i < count; i++)
            {
                int next = (current + i + 1) % count;
                Vector3 to = Flatten(points[next]);
                Vector3 direction = to - from;
                float length = direction.magnitude;
                if (length > .001f)
                {
                    if (remaining <= length) return from + direction / length * remaining;
                    remaining -= length;
                }
                from = to;
            }
            return from;
        }

        static Vector3 Flatten(Vector3 value) => new Vector3(value.x, 0f, value.z);
    }
}
