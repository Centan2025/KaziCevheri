using System;
using System.Collections;
using UnityEngine;

namespace KaziCevheri.Grid
{
    public static class ChainReactionSolver
    {
        private static bool moveLeft = true;
        private static int gravityResolveCount = 0;
        private const int LavaSpreadInterval = 3;

        /// <summary>
        /// Resolves gravity on the grid step-by-step with proper Boulder Dash mechanics.
        /// playerPos is excluded from "empty" checks so objects don't fall into the player.
        /// </summary>
        public static IEnumerator ResolveGravityCoroutine(
            GridSystem gridSystem,
            Action<int> onDiamondsCrushed,
            Action onComplete,
            float stepDelay = 0.08f,
            Func<Vector2Int> getPlayerPos = null)
        {
            int rows = gridSystem.Rows;
            int cols = gridSystem.Columns;

            while (true)
            {
                bool changed = false;
                int diamondsCrushedThisStep = 0;
                Vector2Int currentPlayerPos = getPlayerPos != null ? getPlayerPos() : default;

                // 1. Cooling Stones checks
                CheckCoolingStones(gridSystem);

                // Update metal doors based on pressure plates dynamically
                UpdateMetalDoorsState(gridSystem, currentPlayerPos);

                // 2. Scan bottom-up for gravity (fall + slide)
                for (int r = rows - 2; r >= 0; r--)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        Cell cell = gridSystem.GetCell(r, c);

                        // Only Boulders, Diamonds, and CoolingStones are affected by gravity
                        if (!cell.type.IsBoulder()
                            && !cell.type.IsDiamond()
                            && cell.type != CellType.CoolingStone)
                            continue;

                        Cell below = gridSystem.GetCell(r + 1, c);

                        // --- A. Fall straight down into truly empty cell ---
                        if (below.type == CellType.Empty && (!IsPlayerAt(r + 1, c, currentPlayerPos) || cell.isFalling))
                        {
                            gridSystem.AnimateCellMove(r, c, r + 1, c);
                            SwapCellDown(gridSystem, r, c, r + 1, c, cell, true);
                            changed = true;
                            continue;
                        }

                        // --- A2. Fall into PressurePlate → activates plate, crushes plate? Or just triggers it and acts as solid.
                        // Let's make Boulders trigger PressurePlate on impact.
                        if (below.type == CellType.PressurePlate && cell.isFalling)
                        {
                            // Trigger all MetalDoors to open
                            for (int pr = 0; pr < rows; pr++)
                            {
                                for (int pc = 0; pc < cols; pc++)
                                {
                                    if (gridSystem.GetCell(pr, pc).type == CellType.MetalDoor)
                                        gridSystem.SetCellType(pr, pc, CellType.Empty);
                                }
                            }
                        }

                        // --- B. Falling boulder crushes diamond below ---
                        if (cell.type.IsBoulder() && below.type.IsDiamond()
                            && cell.isFalling && !IsPlayerAt(r + 1, c, currentPlayerPos))
                        {
                            diamondsCrushedThisStep++;
                            gridSystem.SetCellType(r + 1, c, CellType.Empty);
                            gridSystem.AnimateCellMove(r, c, r + 1, c);
                            SwapCellDown(gridSystem, r, c, r + 1, c, cell, true);
                            changed = true;
                            continue;
                        }

                        // --- C. Landing on TNT → Explode ---
                        if (below.type == CellType.TNT && cell.isFalling)
                        {
                            ExplodeGridTNT(gridSystem, r + 1, c, onDiamondsCrushed);
                            changed = true;
                            continue;
                        }

                        // --- D. SLIDE: Slide off rounded/slippery surfaces (even when stationary) ---
                        if (below.type.IsBoulder() || below.type.IsDiamond()
                            || below.type.IsWall() || below.type == CellType.Ice
                            || below.type == CellType.CoolingStone)
                        {
                            bool slid = TrySlide(gridSystem, r, c, cell, rows, cols, currentPlayerPos);
                            if (slid) changed = true;
                        }
                    }
                }

                // 3. Resolve Magnet pulling
                ResolveMagnets(gridSystem);

                if (diamondsCrushedThisStep > 0)
                {
                    onDiamondsCrushed?.Invoke(diamondsCrushedThisStep);
                }

                // If nothing changed this pass, gravity is stable
                if (!changed)
                {
                    // Reset falling flag for all cells
                    for (int r = 0; r < rows; r++)
                    {
                        for (int c = 0; c < cols; c++)
                        {
                            Cell cell = gridSystem.GetCell(r, c);
                            if (cell.isFalling)
                            {
                                cell.isFalling = false;
                                gridSystem.SetCell(r, c, cell);
                            }
                        }
                    }
                    break;
                }

                yield return new WaitForSeconds(stepDelay);
            }

            // 4. Spread Lava (only every N resolves)
            gravityResolveCount++;
            if (gravityResolveCount % LavaSpreadInterval == 0)
            {
                SpreadLava(gridSystem);
            }

            onComplete?.Invoke();
        }

        /// <summary>
        /// Check if a grid cell is occupied by the player.
        /// </summary>
        private static bool IsPlayerAt(int r, int c, Vector2Int playerPos)
        {
            return r == playerPos.y && c == playerPos.x;
        }

        /// <summary>
        /// Tries to slide a falling boulder/diamond left or right when sitting on a round surface.
        /// Only applies to objects that are already falling (isFalling == true).
        /// </summary>
        private static bool TrySlide(GridSystem gridSystem, int r, int c, Cell cell, int rows, int cols, Vector2Int playerPos)
        {
            if (r + 1 >= rows) return false;

            // Try left first, then right
            int[] dirs = { -1, 1 };
            foreach (int dir in dirs)
            {
                int sideC = c + dir;

                if (sideC < 0 || sideC >= cols) continue;

                Cell side = gridSystem.GetCell(r, sideC);
                Cell belowSide = gridSystem.GetCell(r + 1, sideC);

                // Side must be truly empty AND below-side must be truly empty
                if (side.type == CellType.Empty && !IsPlayerAt(r, sideC, playerPos)
                    && belowSide.type == CellType.Empty)
                {
                    gridSystem.AnimateCellMove(r, c, r, sideC);
                    SwapCellDown(gridSystem, r, c, r, sideC, cell, true);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Moves a cell from (fromR, fromC) to (toR, toC), clearing the source.
        /// Properly updates gridPos for both cells.
        /// </summary>
        private static void SwapCellDown(GridSystem gridSystem, int fromR, int fromC, int toR, int toC, Cell sourceCell, bool markFalling)
        {
            Cell emptied = new Cell
            {
                type = CellType.Empty,
                gemValue = 0,
                isFalling = false,
                gridPos = new Vector2Int(fromC, fromR)
            };

            Cell moved = new Cell
            {
                type = sourceCell.type,
                gemValue = sourceCell.gemValue,
                isFalling = markFalling,
                gridPos = new Vector2Int(toC, toR),
                portalId = sourceCell.portalId,
                metadata = sourceCell.metadata
            };

            gridSystem.SetCell(fromR, fromC, emptied);
            gridSystem.SetCell(toR, toC, moved);
        }

        public static void ExplodeGridTNT(GridSystem gridSystem, int r, int c, Action<int> onDiamondsCrushed)
        {
            int radius = 1;
            gridSystem.SetCellType(r, c, CellType.Empty);
            for (int dy = -radius; dy <= radius; dy++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    int nr = r + dy;
                    int nc = c + dx;
                    if (gridSystem.IsValidCoords(nr, nc))
                    {
                        Cell cell = gridSystem.GetCell(nr, nc);
                        if (cell.type.IsDirt() || cell.type.IsBoulder() || cell.type == CellType.Ice)
                        {
                            gridSystem.SetCellType(nr, nc, CellType.Empty);
                        }
                        else if (cell.type == CellType.TNT)
                        {
                            ExplodeGridTNT(gridSystem, nr, nc, onDiamondsCrushed);
                        }
                        else if (cell.type == CellType.Crystal)
                        {
                            gridSystem.SetCellType(nr, nc, CellType.Empty);
                            onDiamondsCrushed?.Invoke(2);
                        }
                    }
                }
            }
        }

        public static void CheckCoolingStones(GridSystem gridSystem)
        {
            int rows = gridSystem.Rows;
            int cols = gridSystem.Columns;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (gridSystem.GetCell(r, c).type == CellType.CoolingStone)
                    {
                        int[] dr = { -1, 1, 0, 0 };
                        int[] dc = { 0, 0, -1, 1 };
                        bool consumed = false;
                        for (int i = 0; i < 4 && !consumed; i++)
                        {
                            int nr = r + dr[i];
                            int nc = c + dc[i];
                            if (gridSystem.IsValidCoords(nr, nc) && gridSystem.GetCell(nr, nc).type == CellType.Lava)
                            {
                                gridSystem.SetCellType(nr, nc, CellType.Wall);
                                gridSystem.SetCellType(r, c, CellType.Empty);
                                consumed = true;
                            }
                        }
                    }
                }
            }
        }

        public static void ResolveMagnets(GridSystem gridSystem)
        {
            int rows = gridSystem.Rows;
            int cols = gridSystem.Columns;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (gridSystem.GetCell(r, c).type == CellType.Magnet)
                    {
                        int[] dr = { -1, 1, 0, 0 };
                        int[] dc = { 0, 0, -1, 1 };
                        for (int i = 0; i < 4; i++)
                        {
                            for (int dist = 1; dist <= 2; dist++)
                            {
                                int nr = r + dr[i] * dist;
                                int nc = c + dc[i] * dist;
                                if (gridSystem.IsValidCoords(nr, nc))
                                {
                                    Cell target = gridSystem.GetCell(nr, nc);
                                    if (target.type.IsBoulder())
                                    {
                                        int stepR = r + dr[i] * (dist - 1);
                                        int stepC = c + dc[i] * (dist - 1);
                                        if (gridSystem.GetCell(stepR, stepC).type == CellType.Empty)
                                        {
                                            gridSystem.SetCellType(nr, nc, CellType.Empty);
                                            gridSystem.SetCellType(stepR, stepC, target.type);
                                            OpenAdjacentMetalDoors(gridSystem, r, c);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private static void OpenAdjacentMetalDoors(GridSystem gridSystem, int r, int c)
        {
            int[] dr = { -1, 1, 0, 0 };
            int[] dc = { 0, 0, -1, 1 };
            for (int i = 0; i < 4; i++)
            {
                int nr = r + dr[i];
                int nc = c + dc[i];
                if (gridSystem.IsValidCoords(nr, nc) && gridSystem.GetCell(nr, nc).type == CellType.MetalDoor)
                {
                    gridSystem.SetCellType(nr, nc, CellType.Empty);
                }
            }
        }

        public static void SpreadLava(GridSystem gridSystem)
        {
            int rows = gridSystem.Rows;
            int cols = gridSystem.Columns;
            bool[,] toSpread = new bool[rows, cols];

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (gridSystem.GetCell(r, c).type == CellType.Lava)
                    {
                        toSpread[r, c] = true;
                    }
                }
            }

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (toSpread[r, c])
                    {
                        int[] dr = { -1, 1, 0, 0 };
                        int[] dc = { 0, 0, -1, 1 };
                        for (int i = 0; i < 4; i++)
                        {
                            int nr = r + dr[i];
                            int nc = c + dc[i];
                            if (gridSystem.IsValidCoords(nr, nc))
                            {
                                Cell adj = gridSystem.GetCell(nr, nc);
                                if (adj.type == CellType.Empty)
                                {
                                    gridSystem.SetCellType(nr, nc, CellType.Lava);
                                }
                            }
                        }
                    }
                }
            }
        }

        public static void ResolveMovingBlocks(GridSystem gridSystem, Vector2Int playerPos = default)
        {
            int rows = gridSystem.Rows;
            int cols = gridSystem.Columns;
            moveLeft = !moveLeft;

            for (int r = 0; r < rows; r++)
            {
                if (moveLeft)
                {
                    for (int c = 0; c < cols; c++)
                        TryShiftBlock(gridSystem, r, c, -1, playerPos);
                }
                else
                {
                    for (int c = cols - 1; c >= 0; c--)
                        TryShiftBlock(gridSystem, r, c, 1, playerPos);
                }
            }
        }

        private static void TryShiftBlock(GridSystem gridSystem, int r, int c, int dir, Vector2Int playerPos)
        {
            Cell block = gridSystem.GetCell(r, c);
            if (block.type == CellType.MovingBlock)
            {
                int targetC = c + dir;
                if (gridSystem.IsValidCoords(r, targetC)
                    && gridSystem.GetCell(r, targetC).type == CellType.Empty)
                {
                    gridSystem.SetCellType(r, c, CellType.Empty);
                    gridSystem.SetCellType(r, targetC, CellType.MovingBlock);
                }
            }
        }

        public static bool ResolveGravityStepSync(GridSystem gridSystem, out int diamondsCrushed)
        {
            int rows = gridSystem.Rows;
            int cols = gridSystem.Columns;
            bool changed = false;
            diamondsCrushed = 0;

            for (int r = rows - 2; r >= 0; r--)
            {
                for (int c = 0; c < cols; c++)
                {
                    Cell cell = gridSystem.GetCell(r, c);
                    if (!cell.type.IsBoulder() && !cell.type.IsDiamond())
                        continue;

                    Cell below = gridSystem.GetCell(r + 1, c);

                    if (below.type == CellType.Empty)
                    {
                        SwapCellDown(gridSystem, r, c, r + 1, c, cell, true);
                        changed = true;
                    }
                    else if (cell.type.IsBoulder() && below.type.IsDiamond() && cell.isFalling)
                    {
                        diamondsCrushed++;
                        gridSystem.SetCellType(r + 1, c, CellType.Empty);
                        SwapCellDown(gridSystem, r, c, r + 1, c, cell, true);
                        changed = true;
                    }
                }
            }

            return changed;
        }
        public static void UpdateMetalDoorsState(GridSystem gridSystem, Vector2Int playerPos)
        {
            int rows = gridSystem.Rows;
            int cols = gridSystem.Columns;

            // 1. Check if any pressure plate is occupied
            bool anyPlatePressed = false;
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    if (gridSystem.GetCell(r, c).type == CellType.PressurePlate)
                    {
                        // Player is standing on it
                        if (playerPos.y == r && playerPos.x == c)
                        {
                            anyPlatePressed = true;
                            break;
                        }

                        // Heavy object is resting on it (in the cell above)
                        if (r - 1 >= 0)
                        {
                            CellType aboveType = gridSystem.GetCell(r - 1, c).type;
                            if (aboveType.IsBoulder() || aboveType == CellType.CoolingStone || aboveType.IsDiamond() || aboveType == CellType.Crystal || aboveType == CellType.AncientCrystal)
                            {
                                anyPlatePressed = true;
                                break;
                            }
                        }
                    }
                }
                if (anyPlatePressed) break;
            }

            // 2. Open or close the recorded metal doors
            var doorPositions = gridSystem.MetalDoorPositions;
            if (doorPositions == null) return;

            foreach (var door in doorPositions)
            {
                Cell cell = gridSystem.GetCell(door.y, door.x);
                if (anyPlatePressed)
                {
                    // Open door
                    if (cell.type == CellType.MetalDoor)
                    {
                        gridSystem.SetCellType(door.y, door.x, CellType.Empty);
                    }
                }
                else
                {
                    // Close door, but only if no player/boulder/etc is occupying it
                    if (cell.type == CellType.Empty)
                    {
                        if (playerPos.y != door.y || playerPos.x != door.x)
                        {
                            gridSystem.SetCellType(door.y, door.x, CellType.MetalDoor);
                        }
                    }
                }
            }
        }
    }
}
