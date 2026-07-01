using UnityEngine;
using System.Collections.Generic;

namespace KaziCevheri.Grid
{
    public enum LaserColor
    {
        Red = 0,
        Blue = 1,
        Green = 2
    }

    public static class LaserSolver
    {
        // Keep track of the active laser paths for rendering
        public static List<List<Vector3>> ActiveLaserPaths = new List<List<Vector3>>();
        public static List<LaserColor> ActiveLaserColors = new List<LaserColor>();

        public static bool UpdateLasers(GridSystem grid)
        {
            ActiveLaserPaths.Clear();
            ActiveLaserColors.Clear();

            int rows = grid.Rows;
            int cols = grid.Columns;
            bool boardChanged = false;

            // Find all LaserSource cells in the grid
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    Cell cell = grid.GetCell(r, c);
                    if (cell.type == CellType.LaserSource)
                    {
                        // Extract direction from metadata (Bit 0-1)
                        int dirIdx = cell.LaserDirection;
                        Vector2Int dir = GetDirectionVector(dirIdx);

                        // Extract color from metadata (Bit 2-3)
                        LaserColor color = (LaserColor)cell.LaserColorIndex;

                        // Start tracing the path
                        List<Vector3> pathPoints = new List<Vector3>();
                        pathPoints.Add(grid.GridToLocalPosition(r, c));

                        bool changed = TraceLaserPath(grid, r, c, dir, color, pathPoints);
                        if (changed) boardChanged = true;

                        ActiveLaserPaths.Add(pathPoints);
                        ActiveLaserColors.Add(color);
                    }
                }
            }

            return boardChanged;
        }

        private static Vector2Int GetDirectionVector(int dirIdx)
        {
            switch (dirIdx)
            {
                case 0: return new Vector2Int(-1, 0); // Up
                case 1: return new Vector2Int(0, 1);  // Right
                case 2: return new Vector2Int(1, 0);  // Down
                case 3: return new Vector2Int(0, -1); // Left
                default: return new Vector2Int(1, 0); // Default Down
            }
        }

        private static bool TraceLaserPath(GridSystem grid, int startR, int startC, Vector2Int startDir, LaserColor color, List<Vector3> pathPoints)
        {
            int currentR = startR + startDir.x;
            int currentC = startC + startDir.y;
            Vector2Int currentDir = startDir;
            int maxSteps = 100; // Prevent infinite loops
            bool changed = false;

            var player = UnityEngine.Object.FindFirstObjectByType<KaziCevheri.Core.PlayerCharacter>();
            Vector2Int playerPos = player != null ? player.GridPos : new Vector2Int(-99, -99);

            while (grid.IsValidCoords(currentR, currentC) && maxSteps > 0)
            {
                pathPoints.Add(grid.GridToLocalPosition(currentR, currentC));
                Cell cell = grid.GetCell(currentR, currentC);

                // If empty or player is there, keep going
                bool isPlayer = (currentR == playerPos.y && currentC == playerPos.x);
                if (cell.type == CellType.Empty || isPlayer)
                {
                    if (isPlayer && color == LaserColor.Red)
                    {
                        // Red laser crushes player
                        player.Crush();
                    }
                    currentR += currentDir.x;
                    currentC += currentDir.y;
                }
                else if (cell.type.IsMirror())
                {
                    // Reflect
                    currentDir = ReflectLaser(currentDir, cell.type);
                    currentR += currentDir.x;
                    currentC += currentDir.y;
                }
                else
                {
                    // Hit obstacle, trigger interaction and stop path
                    bool interactionChanged = ApplyLaserInteraction(grid, currentR, currentC, color);
                    if (interactionChanged) changed = true;
                    break;
                }

                maxSteps--;
            }

            return changed;
        }

        private static Vector2Int ReflectLaser(Vector2Int currentDir, CellType mirrorType)
        {
            if (mirrorType == CellType.MirrorBackslash) // \ mirror
            {
                return new Vector2Int(currentDir.y, currentDir.x);
            }
            else if (mirrorType == CellType.MirrorSlash) // / mirror
            {
                return new Vector2Int(-currentDir.y, -currentDir.x);
            }
            return currentDir;
        }

        private static bool ApplyLaserInteraction(GridSystem grid, int r, int c, LaserColor color)
        {
            Cell cell = grid.GetCell(r, c);
            bool changed = false;

            if (color == LaserColor.Red)
            {
                // Red laser destroys dirt and boulders over time/instantly
                if (cell.type.IsDirt() || cell.type.IsBoulder() || cell.type == CellType.Ice)
                {
                    grid.SetCellType(r, c, CellType.Empty);
                    changed = true;
                }
            }
            else if (color == LaserColor.Blue)
            {
                // Blue laser freezes lava into cooling stone, empty into ice
                if (cell.type == CellType.Lava)
                {
                    grid.SetCellType(r, c, CellType.CoolingStone);
                    changed = true;
                }
            }
            else if (color == LaserColor.Green)
            {
                // Green laser grows small crystals into Diamonds
                if (cell.type == CellType.Crystal || cell.type == CellType.CrystalEnergy)
                {
                    grid.SetCellType(r, c, CellType.Diamond);
                    changed = true;
                }
            }

            return changed;
        }
    }
}
