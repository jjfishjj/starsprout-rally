using System;
using System.Collections.Generic;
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

            try
            {
                RunProgressRegressionChecks(race);
                RunAIPathingRegressionChecks();
            }
            catch (Exception exception)
            {
                Fail($"自動回歸測試失敗：{exception.Message}");
                return;
            }

            race.Player.GetComponent<PlayerDriver>().DebugAutopilot = true;
            race.Begin();
            Debug.Log("STARSPROUT_SMOKE_START");
        }

        static void RunProgressRegressionChecks(RaceManager race)
        {
            Check(race.CheckpointCount >= 3, "賽道需要至少三個方向性檢查點");
            RaceState originalState = race.State;
            var testObject = new GameObject("Race Progress Regression Kart");
            KartController testKart = null;
            try
            {
                testObject.transform.position = new Vector3(900f, 5f, 900f);
                var body = testObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.useGravity = false;
                testKart = testObject.AddComponent<KartController>();
                testKart.NextCheckpoint = 1;
                testKart.Lap = 0;
                testKart.RaceProgress = 123.45f;

                Vector3 originalRespawn = testKart.RespawnPosition;
                float originalProgress = testKart.RaceProgress;

                race.State = RaceState.Menu;
                Check(!TryPassGate(race, testKart, 1), "菜單狀態不可通過檢查點");
                CheckUnchanged(testKart, originalRespawn, originalProgress, "菜單狀態");

                race.State = RaceState.Countdown;
                Check(!TryPassGate(race, testKart, 1), "倒數狀態不可通過檢查點");
                CheckUnchanged(testKart, originalRespawn, originalProgress, "倒數狀態");

                race.State = RaceState.Racing;
                Check(!TryPassGate(race, testKart, 2), "跳過下一個檢查點不可增加進度");
                Check(!TryPassGate(race, testKart, 1, reverse: true), "反方向穿越不可增加進度");
                CheckUnchanged(testKart, originalRespawn, originalProgress, "無效穿越");

                Transform firstCheckpoint = race.GetCheckpoint(1);
                Check(TryPassGate(race, testKart, 1), "正確方向通過下一個檢查點應有效");
                float lane = race.Racers.Count > 0
                    ? (0 - (race.Racers.Count - 1) * .5f) * 1.5f
                    : 0f;
                Vector3 expectedRespawn = firstCheckpoint.position + firstCheckpoint.right * lane + Vector3.up * .8f;
                Check(Vector3.Distance(testKart.RespawnPosition, expectedRespawn) < .05f,
                    "有效通過後應把重生點更新到檢查點");
                Check(Quaternion.Angle(testKart.RespawnRotation, firstCheckpoint.rotation) < .1f,
                    "有效通過後應把重生方向更新為檢查點方向");

                testKart.transform.position = expectedRespawn + Vector3.up * 10f;
                testKart.Respawn();
                Check(Vector3.Distance(testKart.transform.position, expectedRespawn) < .05f,
                    "車手重生時應回到最近一次有效通過的檢查點");

                for (int expectedLap = 1; expectedLap <= RaceManager.TotalLaps; expectedLap++)
                {
                    int guard = 0;
                    while (testKart.NextCheckpoint != RaceManager.FinishCheckpointIndex && guard++ < race.CheckpointCount)
                    {
                        int nextCheckpoint = testKart.NextCheckpoint;
                        Check(TryPassGate(race, testKart, nextCheckpoint), $"第 {expectedLap} 圈未能依序通過檢查點 {nextCheckpoint}");
                    }
                    Check(testKart.NextCheckpoint == RaceManager.FinishCheckpointIndex, "所有路段完成後應等待通過終點門");
                    Check(TryPassGate(race, testKart, RaceManager.FinishCheckpointIndex), $"第 {expectedLap} 圈未能通過終點門");
                    Check(testKart.Lap == expectedLap, $"通過終點後圈數應為 {expectedLap}");
                    if (expectedLap < RaceManager.TotalLaps)
                        Check(!testKart.Finished && race.State == RaceState.Racing, "未滿三圈不可判定比賽結束");
                }

                Check(testKart.Finished, "完成第三圈後應標記車手完賽");
                Check(race.State == RaceState.Racing, "測試車手完賽不可結束玩家的正式賽事");
                Check(!TryPassGate(race, testKart, testKart.NextCheckpoint), "完賽車手不可再累計進度");
                Debug.Log("STARSPROUT_PROGRESS_REGRESSION_PASS menu=countdown=blocked order=forward-only finish=3-laps respawn=last-valid-gate");
            }
            finally
            {
                race.State = originalState;
                if (testKart != null) testKart.enabled = false;
                UnityEngine.Object.Destroy(testObject);
            }
        }

        static bool TryPassGate(RaceManager race, KartController kart, int gateIndex, bool reverse = false)
        {
            Transform gate = race.GetCheckpoint(gateIndex);
            Vector3 behind = gate.position - gate.forward * 5f;
            Vector3 ahead = gate.position + gate.forward * 5f;
            return race.TryProcessCheckpointCrossing(kart, gateIndex,
                reverse ? ahead : behind,
                reverse ? behind : ahead,
                0);
        }

        static void RunAIPathingRegressionChecks()
        {
            var points = new List<Vector3>
            {
                new Vector3(0f, 0f, 0f),
                new Vector3(0f, 0f, 10f),
                new Vector3(10f, 0f, 10f),
                new Vector3(10f, 0f, 20f)
            };

            Vector3 target = AIDriver.GetLookAheadPoint(points, 1,
                new Vector3(0f, 0f, 8f), 5f, out float distanceToTurn);
            Check(Vector3.Distance(target, new Vector3(3f, 0f, 10f)) < .01f,
                "AI 前瞻目標應沿著折線路徑通過彎角，而非直線切角");
            Check(Mathf.Abs(distanceToTurn - 2f) < .01f,
                "AI 應能計算到下一個彎點的剩餘距離");

            float turnAngle = AIDriver.GetUpcomingTurnAngle(points, 1);
            Check(Mathf.Abs(turnAngle - 90f) < .1f, "AI 應正確辨識 90 度彎道");

            float straightLookAhead = AIDriver.CalculateLookAheadDistance(0f);
            float cornerLookAhead = AIDriver.CalculateLookAheadDistance(turnAngle);
            Check(cornerLookAhead < straightLookAhead,
                "急彎時 AI 應縮短前瞻距離以減少切角");

            float straightThrottle = AIDriver.CalculateThrottle(0f, 0f, 30f, straightLookAhead);
            float approachingCornerThrottle = AIDriver.CalculateThrottle(0f, 90f, 15f, straightLookAhead);
            float cornerThrottle = AIDriver.CalculateThrottle(0f, 90f, 0f, cornerLookAhead);
            Check(Mathf.Approximately(straightThrottle, 1f), "直線行駛應維持全油門");
            Check(approachingCornerThrottle < straightThrottle,
                "接近彎道時應提前降低油門");
            Check(cornerThrottle < approachingCornerThrottle && cornerThrottle >= .62f,
                "進入急彎時應進一步減速但保留前進動力");

            Debug.Log("STARSPROUT_AI_PATHING_REGRESSION_PASS lookahead=polyline corner-speed=adaptive");
        }

        static void CheckUnchanged(KartController kart, Vector3 respawn, float progress, string context)
        {
            Check(kart.NextCheckpoint == 1 && kart.Lap == 0, $"{context}不可改變圈數或下一檢查點");
            Check(Mathf.Approximately(kart.RaceProgress, progress), $"{context}不可增加賽事進度");
            Check(Vector3.Distance(kart.RespawnPosition, respawn) < .05f, $"{context}不可改變安全重生點");
        }

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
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
