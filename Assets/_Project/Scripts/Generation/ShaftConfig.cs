using UnityEngine;

namespace KaziCevheri.Generation
{
    [CreateAssetMenu(fileName = "ShaftConfig", menuName = "Kazi Cevheri/Shaft Config")]
    public class ShaftConfig : ScriptableObject
    {
        public int columns = 40;
        public int totalRows = 40;
        public int rowsPerChunk = 20;
        public float dirtDensity = 0.55f;
        public float boulderDensity = 0.15f;
        public float diamondDensity = 0.10f;
        public int seed;
    }
}
