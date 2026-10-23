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
        readonly List<Transform> checkpoints = new();

        void Awake() => Instance = this;
        public void RegisterCheckpoint(Transform point) { checkpoints.Add(point); Waypoints.Add(point.position); }
        public void RegisterRacer(KartController racer) => Racers.Add(racer);
        public void Begin() { State = RaceState.Countdown; Countdown = 3.7f; RaceTime = 0; }
        public void Restart() { UnityEngine.SceneManagement.SceneManager.LoadScene(0); }

        void Update()
        {
            if (State == RaceState.Countdown) { Countdown -= Time.deltaTime; if (Countdown <= 0) State = RaceState.Racing; }
            else if (State == RaceState.Racing) RaceTime += Time.deltaTime;
            if (checkpoints.Count == 0) return;
            for (int racerIndex = 0; racerIndex < Racers.Count; racerIndex++)
            {
                var racer = Racers[racerIndex];
                if (!racer.HasFiniteState()) { racer.Respawn(); continue; }
                int index = Mathf.Clamp(racer.NextCheckpoint, 0, checkpoints.Count - 1);
                float distance = Vector3.Distance(racer.transform.position, checkpoints[index].position);
                if (distance < 9f)
                {
                    float lane = (racerIndex - (Racers.Count - 1) * .5f) * 1.5f;
                    racer.SetRespawn(checkpoints[index].position + checkpoints[index].right * lane, checkpoints[index].rotation);
                    racer.NextCheckpoint++;
                    if (racer.NextCheckpoint >= checkpoints.Count)
                    {
                        racer.NextCheckpoint = 0; racer.Lap++;
                        if (racer.Lap >= TotalLaps) { racer.Finished = true; if (racer == Player) State = RaceState.Finished; }
                    }
                }
                int next = racer.NextCheckpoint;
                int previous = (next - 1 + checkpoints.Count) % checkpoints.Count;
                Vector3 from = checkpoints[previous].position;
                Vector3 to = checkpoints[next].position;
                Vector3 segmentVector = to - from;
                float segment = segmentVector.sqrMagnitude > .01f
                    ? Mathf.Clamp01(Vector3.Dot(racer.transform.position - from, segmentVector) / segmentVector.sqrMagnitude)
                    : 0f;
                racer.RaceProgress = racer.Lap * checkpoints.Count + racer.NextCheckpoint + segment;
            }
            var ordered = Racers.OrderByDescending(r => r.RaceProgress).ToList();
            for (int i = 0; i < ordered.Count; i++) ordered[i].Place = i + 1;
        }
    }
}
