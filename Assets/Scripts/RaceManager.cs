using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StarSproutRally
{
    public enum RaceState { Menu, Countdown, Racing, Finished }

    public sealed class RaceManager : MonoBehaviour
    {
        public static RaceManager Instance { get; private set; }
        public readonly List<Vector3> Waypoints = new();
        public readonly List<KartController> Racers = new();
        public RaceState State = RaceState.Menu;
        public float RaceTime { get; private set; }
        public float Countdown { get; private set; }
        public KartController Player { get; set; }
        public const int TotalLaps = 3;
        public const int FinishCheckpointIndex = 0;
        const float GateHalfWidth = 7f;
        const float GateHalfHeight = 3.5f;
        const float MaxGateCrossingDistance = 20f;

        readonly List<Transform> checkpoints = new();
        readonly Dictionary<KartController, Vector3> previousPositions = new();

        public int CheckpointCount => checkpoints.Count;

        void Awake() => Instance = this;

        public void RegisterCheckpoint(Transform point)
        {
            if (point == null || checkpoints.Contains(point)) return;
            checkpoints.Add(point);
            Waypoints.Add(point.position);
        }

        public Transform GetCheckpoint(int index) => checkpoints[index];

        public void ResetTrackedPosition(KartController racer)
        {
            if (racer != null && previousPositions.ContainsKey(racer))
                previousPositions[racer] = racer.transform.position;
        }

        public void RegisterRacer(KartController racer)
        {
            if (racer == null || Racers.Contains(racer)) return;
            Racers.Add(racer);
            racer.NextCheckpoint = checkpoints.Count > 1 ? 1 : 0;
            previousPositions[racer] = racer.transform.position;
        }

        public void Begin()
        {
            State = RaceState.Countdown;
            Countdown = 3.7f;
            RaceTime = 0f;
            foreach (var racer in Racers)
            {
                racer.Lap = 0;
                racer.NextCheckpoint = checkpoints.Count > 1 ? 1 : 0;
                racer.RaceProgress = 0f;
                racer.Finished = false;
                previousPositions[racer] = racer.transform.position;
            }
        }

        public void Restart() => UnityEngine.SceneManagement.SceneManager.LoadScene(0);

        void Update()
        {
            if (State == RaceState.Countdown)
            {
                Countdown -= Time.deltaTime;
                if (Countdown <= 0f) State = RaceState.Racing;
            }

            if (State != RaceState.Racing)
            {
                SyncPreviousPositions();
                return;
            }

            RaceTime += Time.deltaTime;
            if (checkpoints.Count == 0) return;

            for (int racerIndex = 0; racerIndex < Racers.Count; racerIndex++)
            {
                var racer = Racers[racerIndex];
                if (!racer.HasFiniteState())
                {
                    racer.Respawn();
                    previousPositions[racer] = racer.transform.position;
                    continue;
                }

                Vector3 currentPosition = racer.transform.position;
                if (!racer.Finished && previousPositions.TryGetValue(racer, out Vector3 previousPosition))
                {
                    int expectedCheckpoint = racer.NextCheckpoint;
                    if (expectedCheckpoint >= 0 && expectedCheckpoint < checkpoints.Count)
                        TryProcessCheckpointCrossing(racer, expectedCheckpoint, previousPosition, currentPosition, racerIndex);
                }

                previousPositions[racer] = racer.transform.position;
                UpdateRaceProgress(racer);
            }

            var ordered = Racers.OrderByDescending(r => r.RaceProgress).ToList();
            for (int i = 0; i < ordered.Count; i++) ordered[i].Place = i + 1;
        }

        void SyncPreviousPositions()
        {
            foreach (var racer in Racers)
                if (racer != null) previousPositions[racer] = racer.transform.position;
        }

        public bool TryProcessCheckpointCrossing(KartController racer, int checkpointIndex,
            Vector3 previousPosition, Vector3 currentPosition, int racerIndex = 0)
        {
            if (State != RaceState.Racing || racer == null || racer.Finished || checkpoints.Count == 0) return false;
            if (checkpointIndex != racer.NextCheckpoint || checkpointIndex < 0 || checkpointIndex >= checkpoints.Count) return false;

            Transform gate = checkpoints[checkpointIndex];
            float previousSide = Vector3.Dot(previousPosition - gate.position, gate.forward);
            float currentSide = Vector3.Dot(currentPosition - gate.position, gate.forward);
            if (previousSide >= 0f || currentSide < 0f) return false;
            if (Vector3.Distance(previousPosition, currentPosition) > MaxGateCrossingDistance) return false;

            float sideChange = previousSide - currentSide;
            if (sideChange <= Mathf.Epsilon) return false;
            float crossingFraction = previousSide / sideChange;
            Vector3 crossingPoint = Vector3.Lerp(previousPosition, currentPosition, crossingFraction);
            Vector3 offset = crossingPoint - gate.position;
            if (Mathf.Abs(Vector3.Dot(offset, gate.right)) > GateHalfWidth) return false;
            if (Mathf.Abs(Vector3.Dot(offset, Vector3.up)) > GateHalfHeight) return false;

            float lane = Racers.Count > 0
                ? (Mathf.Clamp(racerIndex, 0, Racers.Count - 1) - (Racers.Count - 1) * .5f) * 1.5f
                : 0f;
            racer.SetRespawn(gate.position + gate.right * lane, gate.rotation);

            if (checkpointIndex == FinishCheckpointIndex)
            {
                racer.Lap++;
                racer.NextCheckpoint = checkpoints.Count > 1 ? 1 : FinishCheckpointIndex;
                if (racer.Lap >= TotalLaps)
                {
                    racer.Finished = true;
                    if (racer == Player) State = RaceState.Finished;
                }
            }
            else
            {
                racer.NextCheckpoint = (checkpointIndex + 1) % checkpoints.Count;
            }

            return true;
        }

        void UpdateRaceProgress(KartController racer)
        {
            if (racer.Finished)
            {
                racer.RaceProgress = racer.Lap * checkpoints.Count;
                return;
            }

            int next = Mathf.Clamp(racer.NextCheckpoint, 0, checkpoints.Count - 1);
            int previous = (next - 1 + checkpoints.Count) % checkpoints.Count;
            Vector3 from = checkpoints[previous].position;
            Vector3 to = checkpoints[next].position;
            Vector3 segmentVector = to - from;
            float segment = segmentVector.sqrMagnitude > .01f
                ? Mathf.Clamp01(Vector3.Dot(racer.transform.position - from, segmentVector) / segmentVector.sqrMagnitude)
                : 0f;
            racer.RaceProgress = racer.Lap * checkpoints.Count + previous + segment;
        }
    }
}
