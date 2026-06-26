using UnityEngine;

namespace KaziCevheri.Idle
{
    [CreateAssetMenu(fileName = "IdleConfig", menuName = "Kazi Cevheri/Idle Config")]
    public class IdleConfig : ScriptableObject
    {
        public float baseProductionRate = 2f;    // 2 gems/min at Level 1
        public float levelIncrementRate = 1f;   // +1 gem/min per level
        public int maxLevel = 10;
        public float standardCapMinutes = 240f;  // 4 hours
        public float proCapMinutes = 480f;       // 8 hours
    }
}
