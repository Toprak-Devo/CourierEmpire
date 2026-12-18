using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CourierEmpire.Audio;
using CourierEmpire.Progression.Unlocks;

namespace CourierEmpire.UI
{
    /// <summary>
    /// Kilitli bir ozellik icin siluet + "?" ve kosul bazli ilerleme cubuklarini gosteren modal.
    /// </summary>
    public class UnlockLockedPopupUI : MonoBehaviour
    {
        private GameObject _root;
        private Text _txtLogicHint;
        private Transform _rowsParent;
        private readonly List<GameObject> _rowPool = new List<GameObject>(4);
        private Sprite _closeSprite;
        private bool _built;

        public void Initialize(Sprite closeIcon)
        {
            _closeSprite = closeIcon;
            if (_built) return;
            _built = true;
            BuildUI();
        }

        private void BuildUI()
        {
            Image scrim = UIStyleHelper.CreatePanel(
                transform, "Unlock_Locked_Popup", new Color(0.05f, 0.08f, 0.14f, 0.72f), null,
                Vector2.zero, Vector2.one, true);
            Button bgBtn = scrim.gameObject.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.onClick.AddListener(Hide);

            Canvas c = scrim.gameObject.AddComponent<Canvas>();
            c.overrideSorting = true;
            c.sortingOrder = 65;
            scrim.gameObject.AddComponent<GraphicRaycaster>();

            Sprite cardSpr = UIKenneySkin.CardSurface != null ? UIKenneySkin.CardSurface : UIKenneySkin.ButtonFlat;
            Image card = UIStyleHelper.CreatePanel(
                scrim.transform, "Card", ModernPalette.CardWhite, cardSpr,
                new Vector2(0.08f, 0.25f), new Vector2(0.92f, 0.75f), true);
            ModernUIKit.AddSoftShadow(card.gameObject, -4f);

            ModernUIKit.CreateModernHeader(
                card.transform,
                UnlockLocalization.Get("ui.locked_unknown"),
                UnlockLocalization.Get("ui.next_goal"),
                "lock",
                _closeSprite,
                Hide,
                new Vector2(0f, 0.80f),
                new Vector2(1f, 1f));

            // Siluet + "?" rozeti
            Image silBox = UIStyleHelper.CreatePanel(
                card.transform, "SilhouetteBox", new Color(0.08f, 0.11f, 0.17f, 0.94f), UIKenneySkin.ButtonFlat,
                new Vector2(0.36f, 0.60f), new Vector2(0.64f, 0.76f), false);
            UIStyleHelper.CreateLabel(
                silBox.transform, "QMark", UnlockLocalization.Get("ui.locked_unknown"),
                28, 40, new Color(0.88f, 0.93f, 1f, 1f), TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, UIFontWeight.Bold);

            _txtLogicHint = UIStyleHelper.CreateLabel(
                card.transform, "LogicHint", string.Empty,
                13, 17, ModernPalette.TextMuted, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.51f), new Vector2(0.94f, 0.59f), UIFontWeight.SemiBold);

            Image rowsArea = UIStyleHelper.CreatePanel(
                card.transform, "RowsArea", new Color(0.95f, 0.96f, 0.98f, 1f), UIKenneySkin.ButtonFlat,
                new Vector2(0.05f, 0.06f), new Vector2(0.95f, 0.50f), false);
            _rowsParent = rowsArea.transform;

            _root = scrim.gameObject;
            _root.SetActive(false);
        }

        public void Show(CompiledUnlockEntry entry)
        {
            if (entry == null) return;
            if (!_built) BuildUI();

            string logicKey = entry.Definition.logicOperator == UnlockLogicOperator.Any
                ? "ui.logic.any"
                : "ui.logic.all";
            if (_txtLogicHint != null)
                _txtLogicHint.text = UnlockLocalization.Get(logicKey);

            ClearRows();

            int count = entry.Conditions.Length;
            if (count > 0)
            {
                float step = 1f / Mathf.Max(1, count);
                for (int i = 0; i < count; i++)
                {
                    UnlockConditionProgress prog = entry.Conditions[i].GetProgress();
                    float yMax = 1f - (i * step) - 0.03f;
                    float yMin = 1f - ((i + 1) * step) + 0.03f;
                    CreateConditionRow(prog, yMin, yMax);
                }
            }

            _root.transform.SetAsLastSibling();
            UISmoothAnimator.Open(_root, 0.16f);
        }

        public void Hide()
        {
            if (_root == null || !_root.activeSelf) return;
            AudioManager.Instance?.PlayClick();
            UISmoothAnimator.Close(_root, 0.12f);
        }

        private void ClearRows()
        {
            for (int i = 0; i < _rowPool.Count; i++)
            {
                if (_rowPool[i] != null) Destroy(_rowPool[i]);
            }
            _rowPool.Clear();
        }

        private void CreateConditionRow(in UnlockConditionProgress prog, float yMin, float yMax)
        {
            GameObject row = new GameObject("CondRow", typeof(RectTransform));
            row.transform.SetParent(_rowsParent, false);
            RectTransform rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.04f, yMin);
            rt.anchorMax = new Vector2(0.96f, yMax);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            Color textCol = prog.IsMet ? ModernPalette.RepairGreen : ModernPalette.TextInk;
            UIStyleHelper.CreateLabel(
                row.transform, "Lbl", UnlockLocalization.FormatProgress(prog),
                14, 18, textCol, TextAnchor.MiddleLeft,
                new Vector2(0.0f, 0.48f), new Vector2(1.0f, 1.0f), UIFontWeight.SemiBold);

            Color fillCol = prog.IsMet ? ModernPalette.RepairGreen : ModernPalette.PrimaryTeal;
            ModernUIKit.CreateModernProgressBar(
                row.transform, "Bar", prog.Normalized, fillCol,
                new Vector2(0.0f, 0.06f), new Vector2(1.0f, 0.44f), false);

            _rowPool.Add(row);
        }
    }
}
