using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    // Sahnedeki eski konusma balonlari kullanici istegiyle kaldirildi.
    // Inspector/sahne referanslarini kirmamak icin bilesen kendini baslangicta kapatir.
    public class WorldSpeechBubble : MonoBehaviour
    {
        [SerializeField] private Text messageText = null;
        [SerializeField] private RectTransform bubbleRoot = null;
        [SerializeField] private bool cycleStatusMessages = false;

        private void Awake()
        {
            gameObject.SetActive(false);
        }

        public void Bind(Text txt, RectTransform root, bool autoCycle)
        {
            messageText = txt;
            bubbleRoot = root;
            cycleStatusMessages = autoCycle;
        }
    }
}
