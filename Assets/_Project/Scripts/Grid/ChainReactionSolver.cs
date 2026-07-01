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
                bool[,] processed = new bool[rows, cols];

                // 1. Cooling Stones checks
                CheckCoolingStones(gridSystem);

                // Update metal doors based on pressure plates dynamically
                UpdateMetalDoorsState(gridSystem, currentPlayerPos);

                // 2. Scan entire grid for gravity (fall + slide)
                for (int r = rows - 1; r >= 0; r--)
                {
                    for (int c = 0; c < cols; c++)
                    {
                        if (processed[r, c]) continue;

                        Cell cell = gridSystem.GetCell(r, c);

                        // Check if affected by gravity
                        if (!cell.type.IsAffectedByGravity())
                            continue;

                        // Get dynamic gravity direction
                        Vector2Int gravDir = MagnetismSolver.GetMagneticGravityDirection(gridSystem, r, c, cell.type);
                        int targetR = r + gravDir.x;
                        int targetC = c + gravDir.y;

                        if (!gridSystem.IsValidCoords(targetR, targetC)) continue;

                        Cell targetCell = gridSystem.GetCell(targetR, targetC);

                        // --- A. Fall straight into truly empty cell ---
                        if (targetCell.type == CellType.Empty && !processed[targetR, targetC])
                        {
                            if (IsPlayerAt(targetR, targetC, currentPlayerPos))
                            {
                                if (ShouldWobbleBeforeFall(cell.type))
                                {
                                    gridSystem.SetWiggle(r, c, true); // Warn player by shaking/wiggling
                                }
                                changed = true; // Keep gravity loop alive so boulder drops the frame player moves
                                continue;
                            }

                            if (ShouldWobbleBeforeFall(cell.type))
                            {
                                gridSystem.SetWiggle(r, c, false); // Clear wiggle and drop instantly
                            }

                            gridSystem.AnimateCellMove(r, c, targetR, targetC);
                            SwapCellDown(gridSystem, r, c, targetR, targetC, cell, true);
                            processed[targetR, targetC] = true;
                            
                            if (IsPlayerAt(targetR, targetC, currentPlayerPos))
                            {
                                var player = UnityEngine.Object.FindFirstObjectByType<KaziCevheri.Core.PlayerCharacter>();
                                if (player != null)
                                {
                                    player.Crush();
                                }
                            }

                            changed = true;
                            continue;
                        }

                        // --- A2. Fall into PressurePlate → activates pressure plate
                        if (targetCell.type == CellType.PressurePlate && cell.isFalling)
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
                        if (cell.type.IsBoulder() && targetCell.type.IsDiamond()
                            && cell.isFalling && !IsPlayerAt(targetR, targetC, currentPlayerPos))
                        {
                            diamondsCrushedThisStep++;
                            gridSystem.SetCellType(targetR, targetC, CellType.Empty);
                            gridSystem.AnimateCellMove(r, c, targetR, targetC);
                            SwapCellDown(gridSystem, r, c, targetR, targetC, cell, true);
                            processed[targetR, targetC] = true;
                            changed = true;
                            continue;
                        }

                        // --- C. Landing on TNT → Explode ---
                        if (targetCell.type == CellType.TNT && cell.isFalling)
                        {
                            ExplodeGridTNT(gridSystem, targetR, targetC, onDiamondsCrushed);
                            changed = true;
                            continue;
                        }

                        // --- D. SLIDE: Slide off rounded/slippery surfaces (even when stationary) ---
                        if (targetCell.type.IsBoulder() || targetCell.type.IsDiamond()
                            || targetCell.type.IsWall() || targetCell.type == CellType.Ice
                            || targetCell.type == CellType.CoolingStone)
                        {
                            bool slid = TrySlideDynamic(gridSystem, r, c, cell, gravDir, rows, cols, currentPlayerPos, processed);
                            if (slid) changed = true;
                        }
                    }
                }

                // 3. Resolve Magnet pulling
                ResolveMagnets(gridSystem);

                // 4. Resolve Laser interactions
                bool lasersChanged = LaserSolver.UpdateLasers(gridSystem);
                if (lasersChanged) changed = true;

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
                                 if (ShouldWobbleBeforeFall(cell.type))
                                 {
                                     cell.metadata = 0;
                                     gridSystem.SetWiggle(r, c, false);
                                 }
                                 gridSystem.SetCell(r, c, cell);
                             }
                        }
                    }
                    break;
                }

                yield return null; // One frame per gravity step — smooth continuous falling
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
        /// Tries to slide a falling boulder/diamond perpendicular to gravity when sitting on a round surface.
        /// </summary>
        private static bool TrySlideDynamic(
            GridSystem gridSystem,
            int r,
            int c,
            Cell cell,
            Vector2Int gravDir,
            int rows,
            int cols,
            Vector2Int playerPos,
            bool[,] processed)
        {
            // Perpendicular direction offsets to slide into
            Vector2Int[] perps = {
                new Vector2Int(-gravDir.y, gravDir.x),
                new Vector2Int(gravDir.y, -gravDir.x)
            };

            foreach (var perp in perps)
            {
                int sideR = r + perp.x;
                int sideC = c + perp.y;

                if (!gridSystem.IsValidCoords(sideR, sideC)) continue;

                int belowSideR = sideR + gravDir.x;
                int belowSideC = sideC + gravDir.y;

                if (!gridSystem.IsValidCoords(belowSideR, belowSideC)) continue;

                Cell side = gridSystem.GetCell(sideR, sideC);
                Cell belowSide = gridSystem.GetCell(belowSideR, belowSideC);

                // Side must be truly empty AND gravity-target from side must be truly empty
                if (side.type == CellType.Empty && !IsPlayerAt(sideR, sideC, playerPos) && !processed[sideR, sideC]
                    && belowSide.type == CellType.Empty && !IsPlayerAt(belowSideR, belowSideC, playerPos) && !processed[belowSideR, belowSideC])
                {
                    gridSystem.AnimateCellMove(r, c, sideR, sideC);
                    SwapCellDown(gridSystem, r, c, sideR, sideC, cell, true);
                    processed[sideR, sideC] = true;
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
            gridSystem.SetWiggle(fromR, fromC, false);
            gridSystem.SetWiggle(toR, toC, false);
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

        public static void ExplodeRadioactive(GridSystem gridSystem, int r, int c, Action<int> onDiamondsCrushed = null)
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
                        if (cell.type.IsDirt() || cell.type.IsBoulder() || cell.type == CellType.Ice || cell.type == CellType.RadioactiveCrystal)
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

        private static bool ShouldWobbleBeforeFall(CellType type)
        {
            return type.IsBoulder() || type.IsDiamond() || type == CellType.IronBall || type == CellType.Gold;
        }
    }
}
