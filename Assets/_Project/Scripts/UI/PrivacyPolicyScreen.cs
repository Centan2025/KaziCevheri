using UnityEngine;
using UnityEngine.UI;

namespace KaziCevheri.UI
{
    public class PrivacyPolicyScreen : MonoBehaviour
    {
        [Header("Controls")]
        [SerializeField] private Button closeButton;
        [SerializeField] private Text policyText;

        private void Start()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(ClosePolicy);
            }

            SetKVKKPlaceholder();
        }

        private void SetKVKKPlaceholder()
        {
            if (policyText != null)
            {
                policyText.text = "<b>KİŞİSEL VERİLERİN KORUNMASI KANUNU (KVKK) GİZLİLİK POLİTİKASI</b>\n\n" +
                                  "Kazı Cevheri oyunu olarak, kullanıcılarımızın kişisel verilerinin korunmasına " +
                                  "büyük önem veriyoruz. Bu gizlilik politikası, oyunumuz kapsamında toplanan verilerin " +
                                  "işlenme amaçları, yöntemleri ve KVKK kapsamındaki haklarınız hakkında bilgi " +
                                  "vermek üzere hazırlanmıştır.\n\n" +
                                  "1. Hangi Verileri Topluyoruz?\n" +
                                  "Simüle edilmiş kayıt bilgileri, reklam kimlikleri (AD-ID) ve yerel dil tercihleri.\n\n" +
                                  "2. Verilerin İşlenme Amaçları\n" +
                                  "Oyun ilerlemesinin cihazınızda saklanması, kişiselleştirilmiş reklam deneyimi " +
                                  "ve bildirimlerin yönetilmesi.\n\n" +
                                  "3. Haklarınız\n" +
                                  "KVKK Madde 11 uyarınca, verilerinizin silinmesini talep etme ve işleme amaçlarını " +
                                  "öğrenme hakkına sahipsiniz. İletişim için: support@kazicevheri.com\n\n" +
                                  "<i>Not: Bu metin bir yer tutucudur. Resmi kullanım öncesi hukuk onayından geçmelidir.</i>";
            }
        }

        private void ClosePolicy()
        {
            gameObject.SetActive(false);
        }
    }
}
