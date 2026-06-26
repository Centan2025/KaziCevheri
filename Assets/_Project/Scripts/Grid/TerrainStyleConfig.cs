using UnityEngine;
using KaziCevheri.Grid;

namespace KaziCevheri.Grid
{
    [System.Serializable]
    public class TerrainStyle
    {
        public string name;
        public CellType type;
        public Color fillColor = new Color(0.1f, 0.05f, 0.2f, 1f);
        public Color edgeColor = new Color(0f, 1f, 1f, 1f);
        public float glowIntensity = 1f;
        public float hardness = 1f;
        public GameObject destructionEffect;
    }

    [CreateAssetMenu(fileName = "TerrainStyleConfig", menuName = "KaziCevheri/TerrainStyleConfig")]
    public class TerrainStyleConfig : ScriptableObject
    {
        public TerrainStyle[] styles;

        public TerrainStyle GetStyleForCellType(CellType type)
        {
            if (styles != null)
            {
                foreach (var style in styles)
                {
                    if (style.type == type)
                    {
                        return style;
                    }
                }
            }
            return null;
        }
    }
}
