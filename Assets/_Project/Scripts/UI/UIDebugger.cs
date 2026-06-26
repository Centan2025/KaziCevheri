using UnityEngine;

namespace KaziCevheri.UI
{
    public class UIDebugger : MonoBehaviour
    {
        private void Start()
        {
            Debug.Log("<color=orange>=== UI HIERARCHY START ===</color>");
            PrintHierarchy(transform, "");
            Debug.Log("<color=orange>=== UI HIERARCHY END ===</color>");
        }

        private void PrintHierarchy(Transform t, string indent)
        {
            Debug.Log($"{indent}- {t.name} | Active: {t.gameObject.activeSelf} | Pos: {t.localPosition} | Scale: {t.localScale}");
            for (int i = 0; i < t.childCount; i++)
            {
                PrintHierarchy(t.GetChild(i), indent + "  ");
            }
        }
    }
}
