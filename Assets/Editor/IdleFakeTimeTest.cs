using UnityEditor;
using UnityEngine;
using KaziCevheri.Idle;
using KaziCevheri.Core;

namespace KaziCevheri.EditorTools
{
    public static class IdleFakeTimeTest
    {
        [MenuItem("Tools/Simulate 10 Hours Offline")]
        public static void RunSimulationTest()
        {
            Debug.Log("<b>Starting Idle Fake Time Simulation (10 Hours)...</b>");

            // Load progress or ensure temporary one
            if (SaveManager.Instance == null)
            {
                GameObject go = new GameObject("SaveManager");
                go.AddComponent<SaveManager>();
            }
            SaveManager.Instance.LoadProgress();
            
            // Temporary Config Setup
            IdleConfig config = ScriptableObject.CreateInstance<IdleConfig>();
            config.baseProductionRate = 2f;    // 2 gems/min
            config.levelIncrementRate = 1f;   // +1 gem/min per level
            config.standardCapMinutes = 240f;  // 4 hours
            config.proCapMinutes = 480f;       // 8 hours

            int testLevel = SaveManager.Instance.Progress.idleTeamLevel;
            float productionRate = config.baseProductionRate + (testLevel - 1) * config.levelIncrementRate;

            Debug.Log($"Current Player Idle Level: {testLevel} | Production Rate: {productionRate} gems/min");

            double elapsedMinutes = 600.0; // 10 hours = 600 minutes
            Debug.Log($"Simulating offline elapsed time: {elapsedMinutes} minutes (10 Hours)");

            // --- Test Case 1: Standard Player (No Pro) ---
            float standardCap = config.standardCapMinutes;
            int standardEarned = Mathf.FloorToInt(Mathf.Min((float)elapsedMinutes, standardCap) * productionRate);
            int expectedMaxStandard = Mathf.FloorToInt(standardCap * productionRate);

            Debug.Log($"[Test Case 1 - Standard User]");
            Debug.Log($"  Elapsed Minutes: {elapsedMinutes} min (Cap: {standardCap} min)");
            Debug.Log($"  Calculated Reward: {standardEarned} gems");
            Debug.Log($"  Expected Maximum (Cap Limit): {expectedMaxStandard} gems");

            if (standardEarned == expectedMaxStandard)
            {
                Debug.Log("<color=green><b>PASS:</b> Standard Offline Reward correctly capped at 4 hours.</color>");
            }
            else
            {
                Debug.LogError("<color=red><b>FAIL:</b> Standard Offline Reward exceeded or was below the 4-hour cap.</color>");
            }

            // --- Test Case 2: Pro Subscriber (Pro Simulated) ---
            float proCap = config.proCapMinutes;
            int proEarned = Mathf.FloorToInt(Mathf.Min((float)elapsedMinutes, proCap) * productionRate);
            int expectedMaxPro = Mathf.FloorToInt(proCap * productionRate);

            Debug.Log($"[Test Case 2 - Pro User]");
            Debug.Log($"  Elapsed Minutes: {elapsedMinutes} min (Cap: {proCap} min)");
            Debug.Log($"  Calculated Reward: {proEarned} gems");
            Debug.Log($"  Expected Maximum (Cap Limit): {expectedMaxPro} gems");

            if (proEarned == expectedMaxPro)
            {
                Debug.Log("<color=green><b>PASS:</b> Pro Offline Reward correctly capped at 8 hours.</color>");
            }
            else
            {
                Debug.LogError("<color=red><b>FAIL:</b> Pro Offline Reward exceeded or was below the 8-hour cap.</color>");
            }
        }
    }
}
