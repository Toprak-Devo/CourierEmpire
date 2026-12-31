using CourierEmpire.Audio;
using CourierEmpire.Auth;
using CourierEmpire.Backend;
using UnityEngine;
using UnityEngine.UI;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Modern pastel Kayit / Giris / Hesap Yonetim ekrani.
    /// Misafir olarak baslayan oyuncular ilerlemesini e-posta hesabina baglayabilir.
    /// </summary>
    public class AuthModalUI : MonoBehaviour
    {
        public static AuthModalUI Instance { get; private set; }

        private GameObject _root;
        private GameObject _formArea;
        private GameObject _accountArea;
        private GameObject _nameFieldObj;
        private InputField _inputName;
        private InputField _inputEmail;
        private InputField _inputPassword;
        private InputField _inputUsernameChange;
        private Text _txtStatus;
        private Text _txtSubmitLabel;
        private Text _txtAccountSummary;
        private Text _txtProviderBadge;
        private Button _btnTabLogin;
        private Button _btnTabRegister;
        private Button _btnSubmit;
        private Button _btnForgot;
        private bool _built;
        private bool _isRegisterMode = true;
        private bool _isLinkingGuest;
        private bool _busy;

        public static AuthModalUI EnsureInstance()
        {
            if (Instance != null) return Instance;
            Transform parent = UIManager.Instance != null ? UIManager.Instance.transform : null;
            if (parent == null) return null;

            AuthModalUI ui = parent.GetComponent<AuthModalUI>();
            if (ui == null) ui = parent.gameObject.AddComponent<AuthModalUI>();
            Instance = ui;
            return ui;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void OpenAuthModal()
        {
            AuthManager.EnsureInstance();
            FirebaseBootstrapper.EnsureInstance();
            if (!_built) BuildUI();
            _isLinkingGuest = false;
            SetStatus(string.Empty, false);
            RefreshMode();
            _root.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_root, 0.16f);
        }

        public void CloseAuthModal()
        {
            if (_root != null && _root.activeSelf)
                UISmoothAnimator.Close(_root, 0.12f);
        }

        private void BuildUI()
        {
            _built = true;
            Sprite closeSpr = UIManager.Instance != null ? UIManager.Instance.closeIconSprite : null;

            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Auth_Modal", new Color(0.05f, 0.08f, 0.14f, 0.74f), null,
                Vector2.zero, Vector2.one, true);

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 90;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            // Dis tiklamayla kapatma butonu kartin ARKASINDA ayri sibling olmali (ic tiklamalar karta/input'a ulassin)
            Image bgDismiss = UIStyleHelper.CreatePanel(
                scrim.transform, "BgDismiss", new Color(0f, 0f, 0f, 0f), null,
                Vector2.zero, Vector2.one, true);
            Button bgBtn = bgDismiss.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(() => { AudioManager.Instance?.PlayClick(); CloseAuthModal(); });

            Sprite cardSpr = UIKenneySkin.RoundedRectSprite;
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "AuthCard", ModernModalTheme.UnifiedSurfaceBg, cardSpr,
                new Vector2(0.05f, 0.16f), new Vector2(0.95f, 0.84f), true);
            card.type = Image.Type.Sliced;
            card.pixelsPerUnitMultiplier = 0.8f;
            Outline cardOut = card.gameObject.AddComponent<Outline>();
            cardOut.effectColor = ModernModalTheme.UnifiedCardBorder;
            cardOut.effectDistance = new Vector2(1.5f, -1.5f);
            ModernUIKit.AddSoftShadow(card.gameObject, -6f);

            // Mobil klavye acilinca form alanini yukari kaydir
            KeyboardShiftHelper kbAuth = card.gameObject.AddComponent<KeyboardShiftHelper>();
            kbAuth.Configure(card.rectTransform, 0.12f);

            Transform hdr = ModernUIKit.CreateModernHeader(
                card.transform, "HESAP & KAYIT", "İlerlemeni bulutta güvenle sakla", "users", closeSpr,
                () => { AudioManager.Instance?.PlayClick(); CloseAuthModal(); },
                new Vector2(0f, 0.87f), new Vector2(1f, 1f)).transform;
            Image hdrImg = hdr.GetComponent<Image>();
            if (hdrImg != null) { hdrImg.sprite = UIKenneySkin.RoundedRectSprite; hdrImg.type = Image.Type.Sliced; hdrImg.color = ModernModalTheme.UnifiedHeaderBg; }

            // Basligi ve alt basligi yatayda ortala
            Transform hTitleTr = hdr.Find("Title");
            if (hTitleTr != null)
            {
                Stretch(hTitleTr.GetComponent<RectTransform>(), new Vector2(0.14f, 0.48f), new Vector2(0.86f, 0.92f));
                Text hTitle = hTitleTr.GetComponent<Text>();
                if (hTitle != null) { hTitle.alignment = TextAnchor.MiddleCenter; hTitle.color = Color.white; hTitle.fontStyle = FontStyle.Bold; }
            }
            Transform hSubTr = hdr.Find("Sub");
            if (hSubTr != null)
            {
                Stretch(hSubTr.GetComponent<RectTransform>(), new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.46f));
                Text hSub = hSubTr.GetComponent<Text>();
                if (hSub != null) { hSub.alignment = TextAnchor.MiddleCenter; hSub.color = new Color(0.82f, 0.89f, 0.96f, 1f); }
            }

            _txtProviderBadge = UIStyleHelper.CreateLabel(
                card.transform, "ProviderBadge", "", 12, 15, ModernModalTheme.UnifiedSubInk,
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.815f), new Vector2(0.95f, 0.865f), UIFontWeight.Bold);

            // Form alani (Giris / Kayit)
            _formArea = new GameObject("FormArea", typeof(RectTransform));
            _formArea.transform.SetParent(card.transform, false);
            Stretch(_formArea.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1f, 0.81f));

            _btnTabLogin = ModernUIKit.CreateModernButton(
                _formArea.transform, "BtnTabLogin", "GİRİŞ YAP",
                ModernButtonVariant.Secondary, new Vector2(0.05f, 0.86f), new Vector2(0.49f, 0.97f),
                out Text loginLbl, null, true, 13, 17);
            RoundBtn(_btnTabLogin, new Color(0.243f, 0.365f, 0.510f, 1f), loginLbl, Color.white);
            _btnTabLogin.onClick.AddListener(() => { _isRegisterMode = false; _isLinkingGuest = false; SetStatus("", false); RefreshFormTabs(); });

            _btnTabRegister = ModernUIKit.CreateModernButton(
                _formArea.transform, "BtnTabRegister", "KAYIT OL",
                ModernButtonVariant.Upgrade, new Vector2(0.51f, 0.86f), new Vector2(0.95f, 0.97f),
                out Text regLbl, null, true, 13, 17);
            RoundBtn(_btnTabRegister, ModernModalTheme.UnifiedHeaderBg, regLbl, Color.white);
            _btnTabRegister.onClick.AddListener(() => { _isRegisterMode = true; SetStatus("", false); RefreshFormTabs(); });

            _inputName = CreateInputField(_formArea.transform, "InputName", "Şirket / Oyuncu Adı", InputField.ContentType.Standard,
                new Vector2(0.05f, 0.69f), new Vector2(0.95f, 0.81f));
            _nameFieldObj = _inputName.gameObject;

            _inputEmail = CreateInputField(_formArea.transform, "InputEmail", "E-posta adresi", InputField.ContentType.EmailAddress,
                new Vector2(0.05f, 0.53f), new Vector2(0.95f, 0.65f));

            _inputPassword = CreateInputField(_formArea.transform, "InputPassword", "Şifre (en az 6 karakter)", InputField.ContentType.Password,
                new Vector2(0.05f, 0.37f), new Vector2(0.95f, 0.49f));

            _btnForgot = ModernUIKit.CreateModernButton(
                _formArea.transform, "BtnForgot", "Şifremi Unuttum",
                ModernButtonVariant.Secondary, new Vector2(0.55f, 0.285f), new Vector2(0.95f, 0.35f),
                out Text forgotLbl, null, true, 11, 13);
            RoundBtn(_btnForgot, new Color(0.847f, 0.878f, 0.914f, 1f), forgotLbl, ModernModalTheme.UnifiedTitleInk);
            _btnForgot.onClick.AddListener(HandleForgotPassword);

            _txtStatus = UIStyleHelper.CreateLabel(
                _formArea.transform, "StatusText", "", 12, 15, new Color(0.725f, 0.110f, 0.110f, 1f),
                TextAnchor.MiddleCenter, new Vector2(0.05f, 0.21f), new Vector2(0.95f, 0.285f), UIFontWeight.Bold);

            _btnSubmit = ModernUIKit.CreateModernButton(
                _formArea.transform, "BtnSubmit", "KAYIT OL",
                ModernButtonVariant.Repair, new Vector2(0.05f, 0.105f), new Vector2(0.95f, 0.205f),
                out _txtSubmitLabel, null, true, 15, 20);
            RoundBtn(_btnSubmit, ModernModalTheme.UnifiedBuyGreen, _txtSubmitLabel, Color.white);
            _btnSubmit.onClick.AddListener(HandleSubmit);

            Button btnGuest = ModernUIKit.CreateModernButton(
                _formArea.transform, "BtnGuest", "MİSAFİR OLARAK DEVAM ET",
                ModernButtonVariant.Secondary, new Vector2(0.05f, 0.015f), new Vector2(0.95f, 0.09f),
                out Text guestLbl, null, true, 12, 15);
            RoundBtn(btnGuest, new Color(0.243f, 0.365f, 0.510f, 1f), guestLbl, Color.white);
            btnGuest.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                if (!AuthManager.EnsureInstance().IsSignedIn)
                    AuthManager.Instance.SignInAsGuest(_ => CloseAuthModal());
                else
                    CloseAuthModal();
            });

            // Oturum acik hesap ozeti alani
            _accountArea = new GameObject("AccountArea", typeof(RectTransform));
            _accountArea.transform.SetParent(card.transform, false);
            Stretch(_accountArea.GetComponent<RectTransform>(), Vector2.zero, new Vector2(1f, 0.81f));

            Image summaryBox = UIStyleHelper.CreatePanel(
                _accountArea.transform, "SummaryBox", ModernModalTheme.UnifiedHeaderBg, UIKenneySkin.RoundedRectSprite,
                new Vector2(0.05f, 0.56f), new Vector2(0.95f, 0.94f), false);
            summaryBox.type = Image.Type.Sliced;
            summaryBox.pixelsPerUnitMultiplier = 0.9f;
            _txtAccountSummary = UIStyleHelper.CreateLabel(
                summaryBox.transform, "SummaryText", "", 14, 19, Color.white,
                TextAnchor.MiddleCenter, new Vector2(0.06f, 0.06f), new Vector2(0.94f, 0.94f), UIFontWeight.SemiBold);

            _inputUsernameChange = CreateInputField(
                _accountArea.transform, "InputUsernameChange", "Yeni kullanıcı adı", InputField.ContentType.Standard,
                new Vector2(0.05f, 0.41f), new Vector2(0.64f, 0.52f));
            Button btnChangeUsername = ModernUIKit.CreateModernButton(
                _accountArea.transform, "BtnChangeUsername", "DEĞİŞTİR",
                ModernButtonVariant.Primary, new Vector2(0.66f, 0.41f), new Vector2(0.95f, 0.52f),
                out Text chgLbl, null, true, 12, 16);
            RoundBtn(btnChangeUsername, ModernModalTheme.UnifiedHeaderBg, chgLbl, Color.white);
            btnChangeUsername.onClick.AddListener(HandleChangeUsername);

            Button btnLinkEmail = ModernUIKit.CreateModernButton(
                _accountArea.transform, "BtnLinkEmail", "E-POSTA İLE HESABA BAĞLA",
                ModernButtonVariant.Upgrade, new Vector2(0.05f, 0.24f), new Vector2(0.95f, 0.36f),
                out Text linkLbl, null, true, 13, 17);
            RoundBtn(btnLinkEmail, new Color(0.145f, 0.388f, 0.922f, 1f), linkLbl, Color.white);
            btnLinkEmail.onClick.AddListener(() =>
            {
                _isLinkingGuest = true;
                _isRegisterMode = true;
                _accountArea.SetActive(false);
                _formArea.SetActive(true);
                RefreshFormTabs();
            });

            Button btnSignOut = ModernUIKit.CreateModernButton(
                _accountArea.transform, "BtnSignOut", "ÇIKIŞ YAP",
                ModernButtonVariant.Danger, new Vector2(0.05f, 0.08f), new Vector2(0.95f, 0.20f),
                out Text outLbl, null, true, 13, 17);
            RoundBtn(btnSignOut, ModernModalTheme.UnifiedCloseRed, outLbl, Color.white);
            btnSignOut.onClick.AddListener(() =>
            {
                AudioManager.Instance?.PlayClick();
                AuthManager.EnsureInstance().SignOut(() => RefreshMode());
            });

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        private void RefreshMode()
        {
            var mgr = AuthManager.EnsureInstance();
            _txtProviderBadge.text = mgr.ProviderLabel;

            bool signedIn = mgr.IsSignedIn && mgr.CurrentUser != null;
            _accountArea.SetActive(signedIn);
            _formArea.SetActive(!signedIn);

            if (signedIn)
            {
                var u = mgr.CurrentUser;
                var boot = FirebaseBootstrapper.EnsureInstance();
                string publicId = boot.IdentityService.GetOrCreateLocalPublicId();
                string username = boot.IdentityService.GetOrCreateLocalAutoUsername();
                string badge = u.IsGuest ? "MİSAFİR HESAP" : "KAYITLI HESAP";
                string emailLine = string.IsNullOrEmpty(u.Email) ? "Henüz e-posta bağlanmadı" : u.Email;
                _txtAccountSummary.text =
                    $"{badge}\n" +
                    $"Player ID: {publicId}\n" +
                    $"Kullanıcı Adı: {username}\n" +
                    $"E-posta: {emailLine}";
                if (_inputUsernameChange != null)
                    _inputUsernameChange.text = username;
            }
            else
            {
                RefreshFormTabs();
            }
        }

        private void RefreshFormTabs()
        {
            _nameFieldObj.SetActive(_isRegisterMode);
            _btnForgot.gameObject.SetActive(!_isRegisterMode);
            _txtSubmitLabel.text = _isLinkingGuest
                ? "HESABI BAĞLA"
                : (_isRegisterMode ? "KAYIT OL" : "GİRİŞ YAP");
        }

        private void HandleSubmit()
        {
            if (_busy) return;
            var mgr = AuthManager.EnsureInstance();
            string name = _inputName.text;
            string email = _inputEmail.text;
            string pass = _inputPassword.text;

            _busy = true;
            _btnSubmit.interactable = false;
            SetStatus("İşleniyor...", false);

            System.Action<AuthResult> done = res =>
            {
                _busy = false;
                _btnSubmit.interactable = true;
                if (res.Success)
                {
                    AudioManager.Instance?.PlayUpgrade();
                    _inputPassword.text = string.Empty;
                    _isLinkingGuest = false;
                    SetStatus(string.Empty, false);
                    FirebaseBootstrapper.EnsureInstance().ProfileService.MarkRegistrationCompleted(res.User.Email);
                    UIManager.Instance?.ShowInfoToast($"Hoş geldin, {res.User.DisplayName}!");
                    RefreshMode();
                }
                else
                {
                    SetStatus(res.ErrorMessage, true);
                }
            };

            if (_isLinkingGuest) mgr.LinkEmailToGuest(name, email, pass, done);
            else if (_isRegisterMode) mgr.RegisterWithEmail(name, email, pass, done);
            else mgr.SignInWithEmail(email, pass, done);
        }

        private void HandleChangeUsername()
        {
            var mgr = AuthManager.EnsureInstance();
            if (mgr.IsGuest)
            {
                WarningPopupUI.ShowWarning(
                    "Kayıt Gerekli",
                    PlayerProfileService.MSG_REGISTER_REQUIRED_FOR_USERNAME);
                _isLinkingGuest = true;
                _isRegisterMode = true;
                _accountArea.SetActive(false);
                _formArea.SetActive(true);
                RefreshFormTabs();
                return;
            }

            string targetName = _inputUsernameChange != null ? _inputUsernameChange.text : string.Empty;
            FirebaseBootstrapper.EnsureInstance().RegistrationService.TryUpdateUsername(targetName, res =>
            {
                if (res.Success)
                {
                    AudioManager.Instance?.PlayUpgrade();
                    UIManager.Instance?.ShowInfoToast($"Kullanıcı adı güncellendi: {res.Data}");
                    RefreshMode();
                }
                else
                {
                    WarningPopupUI.ShowWarning("Kullanıcı Adı", res.ErrorMessage);
                }
            });
        }

        private void HandleForgotPassword()
        {
            AuthManager.EnsureInstance().SendPasswordReset(_inputEmail.text, res =>
            {
                if (res.Success) SetStatus("Sıfırlama bağlantısı gönderildi.", false);
                else SetStatus(res.ErrorMessage, true);
            });
        }

        private void SetStatus(string msg, bool isError)
        {
            if (_txtStatus == null) return;
            _txtStatus.text = msg;
            _txtStatus.color = isError ? ModernPalette.DangerRed : ModernPalette.RepairGreen;
        }

        private static InputField CreateInputField(Transform parent, string name, string placeholder,
            InputField.ContentType type, Vector2 min, Vector2 max)
        {
            Image bg = UIStyleHelper.CreatePanel(
                parent, name, Color.white, UIKenneySkin.PillSprite, min, max, true);
            bg.type = Image.Type.Sliced;
            bg.pixelsPerUnitMultiplier = 1.0f;
            Outline outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.561f, 0.651f, 0.749f, 0.85f);
            outline.effectDistance = new Vector2(1.25f, -1.25f);

            InputField field = bg.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;
            field.contentType = type;

            Text ph = UIStyleHelper.CreateLabel(
                bg.transform, "Placeholder", placeholder, 14, 19, new Color(0.200f, 0.255f, 0.333f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), UIFontWeight.SemiBold);
            ph.raycastTarget = false;
            Text txt = UIStyleHelper.CreateLabel(
                bg.transform, "Text", "", 14, 19, new Color(0.078f, 0.153f, 0.243f, 1f),
                TextAnchor.MiddleLeft, new Vector2(0.06f, 0.08f), new Vector2(0.94f, 0.92f), UIFontWeight.Bold);
            txt.raycastTarget = false;

            field.placeholder = ph;
            field.textComponent = txt;
            return field;
        }

        private static void RoundBtn(Button btn, Color bgCol, Text lbl, Color textCol)
        {
            if (btn == null) return;
            Image img = btn.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = UIKenneySkin.PillSprite;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 1.0f;
                img.color = bgCol;
            }
            if (lbl != null)
            {
                lbl.color = textCol;
                lbl.font = UITheme.FontBold;
                lbl.fontStyle = FontStyle.Bold;
            }
        }

        private static void Stretch(RectTransform rt, Vector2 min, Vector2 max)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
