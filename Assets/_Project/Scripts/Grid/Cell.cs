using UnityEngine;

namespace KaziCevheri.Grid
{
    [System.Serializable]
    public struct Cell
    {
        public CellType type;
        public int gemValue;
        public bool isFalling;
        public Vector2Int gridPos;
        public int portalId;   // Portal pair ID (0/1)
        public int metadata;   // Gas counter, moving block direction, etc.

        // Helpers for Laser & Radioactive crystals
        public int RadioactiveCountdown
        {
            get => metadata;
            set => metadata = value;
        }

        public int LaserDirection
        {
            get => metadata & 3;
            set => metadata = (metadata & ~3) | (value & 3);
        }

        public int LaserColorIndex
        {
            get => (metadata >> 2) & 3;
            set => metadata = (metadata & ~(3 << 2)) | ((value & 3) << 2);
        }

        public bool IsLaserActive
        {
            get => ((metadata >> 4) & 1) == 1;
            set => metadata = (metadata & ~(1 << 4)) | ((value ? 1 : 0) << 4);
        }
    }
}
