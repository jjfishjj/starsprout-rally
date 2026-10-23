using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StarSproutRally.Editor
{
    [InitializeOnLoad]
    public static class RaceSmokeTest
    {
        const string RequestPath = "Temp/StarSproutSmoke.request";
        static bool active;
        static double startedAt;
        static double nextSampleAt;

        static RaceSmokeTest()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.update += Update;
        }

        [MenuItem("StarSprout/執行自動驗收")]
        public static void Run()
        {
            Directory.CreateDirectory("Temp");
            File.WriteAllText(RequestPath, "smoke");
            EditorSceneManager.OpenScene("Assets/Scenes/Main.unity");
            EditorApplication.isPlaying = true;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(RequestPath)) return;
            File.Delete(RequestPath);
            active = true;
            startedAt = EditorApplication.timeSinceStartup;
            nextSampleAt = startedAt + 5d;
            Time.timeScale = 3f;

            var race = RaceManager.Instance;
            if (race == null || race.Player == null)
            {
                Fail("場景沒有建立 RaceManager 或玩家車手");
                return;
            }

            race.Player.GetComponent<PlayerDriver>().DebugAutopilot = true;
            race.Begin();
            Debug.Log("STARSPROUT_SMOKE_START");
        }

        static void Update()
        {
            if (!active || !EditorApplication.isPlaying) return;
            var race = RaceManager.Instance;
            if (race == null || race.Player == null) return;

            if (EditorApplication.timeSinceStartup >= nextSampleAt)
            {
                nextSampleAt += 5d;
                Debug.Log($"STARSPROUT_SMOKE_SAMPLE state={race.State} lap={race.Player.Lap} next={race.Player.NextCheckpoint} progress={race.Player.RaceProgress:0.00} pos={race.Player.transform.position} speed={race.Player.Speed:0.00} yaw={race.Player.transform.eulerAngles.y:0.0}");
            }

            if (race.State == RaceState.Finished)
            {
                var player = race.Player;
                bool aiMoved = race.Racers.TrueForAll(r => r == player || r.RaceProgress > 1f);
                if (player.Lap < RaceManager.TotalLaps) Fail("玩家未完成指定圈數");
                else if (!aiMoved) Fail("至少一名 AI 沒有通過第一個路段");
                else if (player.ItemsCollected == 0 || player.ItemsUsed == 0) Fail("玩家沒有完成道具拾取與使用循環");
                else Pass(player);
            }
            else if (EditorApplication.timeSinceStartup - startedAt > 30d)
            {
                Fail($"30 秒內未完賽；目前圈數 {race.Player.Lap}、進度 {race.Player.RaceProgress:0.00}");
            }
        }

        static void Pass(KartController player)
        {
            Debug.Log($"STARSPROUT_SMOKE_PASS laps={player.Lap} place={player.Place} items={player.ItemsCollected}/{player.ItemsUsed}");
            Stop();
        }

        static void Fail(string reason)
        {
            Debug.LogError($"STARSPROUT_SMOKE_FAIL {reason}");
            Stop();
        }

        static void Stop()
        {
            active = false;
            Time.timeScale = 1f;
            EditorApplication.isPlaying = false;
        }
    }
}
