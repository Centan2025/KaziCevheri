using UnityEngine;
using KaziCevheri.Core;

namespace KaziCevheri.Grid
{
    public enum MagnetPolarity
    {
        Pull = 0, // Blue magnet, pulls magnetic objects
        Push = 1  // Red magnet, repels magnetic objects
    }

    public static class MagnetismSolver
    {
        private const int BaseMagnetRange = 3;

        /// <summary>
        /// Calculates the net gravity direction (deltaRow, deltaCol) acting on a cell due to magnetism.
        /// If no magnetic force is present, returns Vector2Int(1, 0) (which corresponds to falling down: deltaRow = 1, deltaCol = 0).
        /// Note: In row/col space, falling down is row + 1 (1, 0).
        /// </summary>
        public static Vector2Int GetMagneticGravityDirection(GridSystem grid, int r, int c, CellType objectType)
        {
            // Crystals are unaffected by magnetism
            if (objectType == CellType.Crystal || objectType == CellType.AncientCrystal || objectType == CellType.CrystalEnergy)
            {
                return new Vector2Int(1, 0); // Normal gravity (down)
            }

            // If the object is not magnetic, return normal gravity (down)
            if (!objectType.IsMagnetic())
            {
                return new Vector2Int(1, 0); // Normal gravity (down)
            }

            int range = BaseMagnetRange;
            if (SaveManager.Instance != null && SaveManager.Instance.Progress != null)
            {
                // We will add magnetForceUpgradeLevel to PlayerProgressData soon.
                // For now, we will handle a fallback to prevent compilation errors if it's not added yet.
                // range += SaveManager.Instance.Progress.magnetForceUpgradeLevel;
            }

            Vector2Int netForce = Vector2Int.zero;
            int rows = grid.Rows;
            int cols = grid.Columns;

            // Find all active Magnet cells in the grid
            for (int mr = 0; mr < rows; mr++)
            {
                for (int mc = 0; mc < cols; mc++)
                {
                    Cell magnetCell = grid.GetCell(mr, mc);
                    if (magnetCell.type == CellType.Magnet)
                    {
                        // Check if the object is in line of sight (same row or column)
                        if (mr == r || mc == c)
                        {
                            int dist = Mathf.Abs(mr - r) + Mathf.Abs(mc - c);
                            if (dist > 0 && dist <= range)
                            {
                                // Calculate direction vector from object (r, c) to magnet (mr, mc)
                                int dr = mr - r;
                                int dc = mc - c;
                                Vector2Int dirToMagnet = new Vector2Int(
                                    dr == 0 ? 0 : (dr > 0 ? 1 : -1),
                                    dc == 0 ? 0 : (dc > 0 ? 1 : -1)
                                );

                                // Check polarity (0 = Pull/Attract, 1 = Push/Repel)
                                MagnetPolarity polarity = (magnetCell.metadata == 1) ? MagnetPolarity.Push : MagnetPolarity.Pull;

                                // Gold has reverse polarity
                                bool isReversed = (objectType == CellType.Gold);
                                bool shouldPull = (polarity == MagnetPolarity.Pull && !isReversed) ||
                                                 (polarity == MagnetPolarity.Push && isReversed);

                                Vector2Int force = shouldPull ? dirToMagnet : -dirToMagnet;

                                // Scale effect by distance (stronger when closer)
                                netForce += force;
                            }
                        }
                    }
                }
            }

            if (netForce != Vector2Int.zero)
            {
                // Clamp to -1, 1 for direction
                return new Vector2Int(
                    Mathf.Clamp(netForce.x, -1, 1),
                    Mathf.Clamp(netForce.y, -1, 1)
                );
            }

            return new Vector2Int(1, 0); // Default down (deltaRow = 1, deltaCol = 0)
        }
    }
}
