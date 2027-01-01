using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Economy;
using CourierEmpire.Progression;
using CourierEmpire.Save;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Ayarlar / Admin paneline hizli test icin +100K Altin ve +50K TP butonlarini ekler.
    /// </summary>
    public static class AdminTestPanelUI
    {
        public static void AttachToSettings(GameObject panelSettingsSub)
        {
            if (panelSettingsSub == null) return;
            Transform root = panelSettingsSub.transform;
            if (root.Find("Admin_Test_Box") != null) return;

            // Settings_ModalCard (0.22-0.78) altinda, "KAYDI SIFIRLA" butonunu hic kapatmayan konum
            Image box = UIStyleHelper.CreatePanel(
                root, "Admin_Test_Box", UITheme.Current.pillBg, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.05f, 0.03f), new Vector2(0.95f, 0.19f), false);
            box.type = Image.Type.Sliced;
            box.pixelsPerUnitMultiplier = 1f;
            Outline boxOut = box.gameObject.AddComponent<Outline>();
            boxOut.effectColor = UITheme.Current.glassBorder;
            boxOut.effectDistance = new Vector2(1.2f, -1.2f);
            ModernUIKit.AddSoftShadow(box.gameObject, -2.5f);

            UIStyleHelper.CreateLabel(
                box.transform, "AdminTitle", "ADMIN / TEST PANELİ",
                13, 17, UITheme.Current.glassSubtitleText, TextAnchor.MiddleCenter,
                new Vector2(0.05f, 0.66f), new Vector2(0.95f, 0.94f), UIFontWeight.Bold);

            Button btnGold = ModernUIKit.CreateModernButton(
                box.transform, "Btn_Admin_Add100KGold", "+100K ALTIN",
                ModernButtonVariant.Repair,
                new Vector2(0.04f, 0.12f), new Vector2(0.485f, 0.62f),
                out _, "coin", true, 14, 19);
            btnGold.onClick.AddListener(() =>
            {
                EconomyManager.Instance?.AddMoney(100000);
                AudioManager.Instance?.PlayCoin();
                SaveManager.Instance?.SaveGame();
                UIManager.Instance?.ShowInfoToast("+₺100.000 Altın eklendi!");
            });

            Button btnXp = ModernUIKit.CreateModernButton(
                box.transform, "Btn_Admin_Add50KXp", "+50K TP",
                ModernButtonVariant.Upgrade,
                new Vector2(0.515f, 0.12f), new Vector2(0.96f, 0.62f),
                out _, "trophy", true, 14, 19);
            btnXp.onClick.AddListener(() =>
            {
                PlayerLevelSystem.Instance?.AddXp(50000, "Admin Test TP");
                AudioManager.Instance?.PlayUpgrade();
                SaveManager.Instance?.SaveGame();
                UIManager.Instance?.ShowInfoToast("+50.000 TP eklendi!");
            });
        }
    }
}
