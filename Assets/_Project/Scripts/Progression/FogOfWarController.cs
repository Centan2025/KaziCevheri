using UnityEngine;
using KaziCevheri.Grid;
using KaziCevheri.Generation;

namespace KaziCevheri.Progression
{
    public static class FogOfWarController
    {
        /// <summary>
        /// Generates the 3x3 center preview cells of the next level using deterministic random state simulation.
        /// </summary>
        public static FogPreviewData GeneratePreview(int nextShaftIndex, ShaftConfig config)
        {
            int seed = nextShaftIndex * 7919;
            Random.InitState(seed);

            CellType[,] preview = new CellType[3, 3];
            int cols = config.columns;

            // Simulate the exact generator loop for the first 3 rows (r = 0, 1, 2)
            for (int r = 0; r < 3; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    float roll = Random.value;
                    CellType type;

                    if (roll < config.diamondDensity)
                    {
                        type = CellType.Diamond;
                    }
                    else if (roll < config.diamondDensity + config.boulderDensity)
                    {
                        type = CellType.Boulder;
                    }
                    else if (roll < config.diamondDensity + config.boulderDensity + config.dirtDensity)
                    {
                        type = CellType.Dirt;
                    }
                    else
                    {
                        type = CellType.Empty;
                    }

                    // Grab the center columns (cols 2, 3, 4 for a 7-column wide grid)
                    if (c >= 2 && c <= 4)
                    {
                        preview[r, c - 2] = type;
                    }
                }
            }

            return new FogPreviewData
            {
                shaftIndex = nextShaftIndex,
                previewCells = preview
            };
        }
    }
}
