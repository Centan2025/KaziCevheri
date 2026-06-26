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
    }
}
