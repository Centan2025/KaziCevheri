using KaziCevheri.Grid;

namespace KaziCevheri.Progression
{
    [System.Serializable]
    public class FogPreviewData
    {
        public int shaftIndex;
        public CellType[,] previewCells; // 3x3 layout of cells
    }
}
