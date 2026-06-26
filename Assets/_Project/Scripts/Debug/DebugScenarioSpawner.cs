using UnityEngine;
using KaziCevheri.Grid;
using KaziCevheri.Core;

namespace KaziCevheri.DebugTools
{
    public class DebugScenarioSpawner : MonoBehaviour
    {
        [SerializeField] private GridSystem gridSystem;
        [SerializeField] private PrototypeController prototypeController;

        private void Start()
        {
            if (gridSystem == null) gridSystem = FindObjectOfType<GridSystem>();
            if (prototypeController == null) prototypeController = FindObjectOfType<PrototypeController>();
        }

        public void SpawnScenario1()
        {
            // Test 1: Boulder on Diamond on Empty in Column 3
            // Row 0: Boulder, Row 1: Diamond, Row 2: Empty.
            ClearGrid();

            gridSystem.SetCellType(0, 3, CellType.Boulder);
            gridSystem.SetCellType(1, 3, CellType.Diamond);
            gridSystem.SetCellType(2, 3, CellType.Empty);

            Debug.Log("<color=green>Spawned Scenario 1:</color> Column 3 has Boulder (R0) -> Diamond (R1) -> Empty (R2). Click 'Trigger Gravity' to resolve.");
        }

        public void SpawnScenario2()
        {
            // Test 2: Boulder -> Diamond -> Boulder -> Diamond -> Empty in Column 3
            ClearGrid();

            gridSystem.SetCellType(0, 3, CellType.Boulder);
            gridSystem.SetCellType(1, 3, CellType.Diamond);
            gridSystem.SetCellType(2, 3, CellType.Boulder);
            gridSystem.SetCellType(3, 3, CellType.Diamond);
            gridSystem.SetCellType(4, 3, CellType.Empty);

            Debug.Log("<color=green>Spawned Scenario 2:</color> Column 3 has Boulder (R0) -> Diamond (R1) -> Boulder (R2) -> Diamond (R3) -> Empty (R4).");
        }

        public void SpawnScenario3()
        {
            // Test 3: Boulder/Boulder -> Diamond/Diamond -> Empty/Empty in Columns 2 and 3
            ClearGrid();

            gridSystem.SetCellType(0, 2, CellType.Boulder);
            gridSystem.SetCellType(0, 3, CellType.Boulder);

            gridSystem.SetCellType(1, 2, CellType.Diamond);
            gridSystem.SetCellType(1, 3, CellType.Diamond);

            gridSystem.SetCellType(2, 2, CellType.Empty);
            gridSystem.SetCellType(2, 3, CellType.Empty);

            Debug.Log("<color=green>Spawned Scenario 3:</color> Columns 2 & 3 have Boulder (R0) -> Diamond (R1) -> Empty (R2).");
        }

        private void ClearGrid()
        {
            if (gridSystem == null) return;

            for (int r = 0; r < gridSystem.Rows; r++)
            {
                for (int c = 0; c < gridSystem.Columns; c++)
                {
                    gridSystem.SetCellType(r, c, CellType.Empty);
                }
            }
        }

        private void TriggerGravity()
        {
            if (prototypeController == null || gridSystem == null) return;
            
            // We can resolve gravity by starting the coroutine on prototypeController
            // We use the same callbacks to update combo multiplier and gems
            // We access the internal coroutine trigger through a helper or reflection or directly.
            // Let's add a public method or trigger it here.
            // Let's check: we can trigger it using the coroutine.
            StartCoroutine(ChainReactionSolver.ResolveGravityCoroutine(
                gridSystem,
                (crushedAmount) => {
                    // Call the prototype controller's method using reflection or public method
                    // We can just invoke it or we can implement it directly in PrototypeController.
                    // To do it cleanly, let's call a public method on prototypeController:
                    var method = prototypeController.GetType().GetMethod("OnDiamondsCrushed", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    method?.Invoke(prototypeController, new object[] { crushedAmount });
                },
                () => {
                    Debug.Log("Gravity Resolution Complete");
                }
            ));
        }

    }
}
