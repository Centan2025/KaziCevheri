using UnityEditor;
using UnityEngine;
using KaziCevheri.Grid;
using KaziCevheri.Generation;

namespace KaziCevheri.EditorTools
{
    public static class Run50ShaftSmokeTest
    {
        [MenuItem("Tools/Run 50 Shaft Smoke Test")]
        public static void RunSmokeTest()
        {
            Debug.Log("<b>Starting Smoke Test...</b> Simulating 50 consecutive shafts (Indices 0 to 49) for infinite loops and out-of-bounds errors.");

            // Create temporary test environment
            GameObject tempGo = new GameObject("TempSmokeTestGrid");
            GridSystem gridSystem = tempGo.AddComponent<GridSystem>();
            
            ShaftConfig config = ScriptableObject.CreateInstance<ShaftConfig>();
            config.columns = 7;
            config.rowsPerChunk = 20;
            config.dirtDensity = 0.55f;
            config.boulderDensity = 0.15f;
            config.diamondDensity = 0.10f;

            bool testPassed = true;
            int totalInfiniteLoops = 0;
            int totalIndexExceptions = 0;

            for (int i = 0; i < 50; i++)
            {
                try
                {
                    // Generate shaft deterministically
                    Cell[,] generatedGrid = ShaftGenerator.GenerateShaft(i, config, 50);
                    gridSystem.SetGrid(generatedGrid);

                    // Verify bounds
                    if (gridSystem.Rows != 50 || gridSystem.Columns != 7)
                    {
                        Debug.LogError($"Shaft {i}: Grid size mismatch! Expected 7x50, got {gridSystem.Columns}x{gridSystem.Rows}");
                        testPassed = false;
                        continue;
                    }

                    // Resolve gravity synchronously with safety threshold to detect infinite loops
                    int stepsCount = 0;
                    int maxAllowedSteps = 200; // A 7x50 grid should easily stabilize in under 50-100 steps
                    int diamondsCrushed = 0;

                    while (true)
                    {
                        int crushed;
                        bool changed = ChainReactionSolver.ResolveGravityStepSync(gridSystem, out crushed);
                        diamondsCrushed += crushed;

                        if (!changed)
                            break;

                        stepsCount++;
                        if (stepsCount >= maxAllowedSteps)
                        {
                            Debug.LogError($"<color=red>Shaft {i}: Infinite loop detected!</color> Gravity resolver did not stabilize after {maxAllowedSteps} steps.");
                            totalInfiniteLoops++;
                            testPassed = false;
                            break;
                        }
                    }
                }
                catch (System.IndexOutOfRangeException ex)
                {
                    Debug.LogError($"<color=red>Shaft {i}: Grid overflow / Index Out Of Range Exception occurred!</color>\n{ex}");
                    totalIndexExceptions++;
                    testPassed = false;
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"<color=red>Shaft {i}: Unexpected exception occurred!</color>\n{ex}");
                    testPassed = false;
                }
            }

            // Cleanup
            Object.DestroyImmediate(tempGo);

            if (testPassed)
            {
                Debug.Log("<color=green><b>SMOKE TEST PASSED!</b></color> 50 consecutive shafts simulated successfully with no infinite loops or grid overflows.");
            }
            else
            {
                Debug.LogError($"<color=red><b>SMOKE TEST FAILED!</b></color> Infinite loops: {totalInfiniteLoops}, Index exceptions: {totalIndexExceptions}. See Console logs for details.");
            }
        }
    }
}
