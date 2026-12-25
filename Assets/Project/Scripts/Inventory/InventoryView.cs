using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using Nava_sprint.Audio;
using Nava_sprint.Cards;
using Nava_sprint.UI;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Zenject;

namespace Nava_sprint.Inventory
{
    public class InventoryView : MonoBehaviour
    {
        private const float RowStep = 53f;
        private const float BarStep = 26f; // height of one card in the mana chart
        private const float BarMax = 108f;
        private static readonly Color Good = new Color(0.95f, 0.76f, 0.36f);
        private static readonly Color Bad = new Color(0.93f, 0.42f, 0.35f);

        [SerializeField] private GameObject windowRoot;
        [SerializeField] private CanvasGroup window;
        [SerializeField] private Transform cardInventory;
        [SerializeField] private RectTransform deckCards;
        [SerializeField] private RectTransform effects;
        [SerializeField] private InventoryCardView cardPrefab;
        [SerializeField] private DeckRow rowPrefab;
        [SerializeField] private InventoryCardView preview;

        [SerializeField] private Button saveButton;
        [SerializeField] private TextMeshProUGUI saveButtonText;
        [SerializeField] private Button closeButton;

        [SerializeField] private TextMeshProUGUI summaryText;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI countText;
        [SerializeField] private Image countRing;
        [SerializeField] private RectTransform[] manaBars; // cost 1, 2, 3...
        [SerializeField] private TextMeshProUGUI[] manaBarTexts;

        private readonly Dictionary<CardInstance, InventoryCardView> _cards = new Dictionary<CardInstance, InventoryCardView>();
        private readonly Dictionary<CardInstance, DeckRow> _rows = new Dictionary<CardInstance, DeckRow>();
        private readonly List<CardInstance> _deck = new List<CardInstance>();

        private InventoryCardView _highlighted;
        private Action _onSaved;
        private IInventoryController _inventoryController;
        private Toast _toast;

        [Inject]
        public void Construct(IInventoryController inventoryController, Toast toast)
        {
            _inventoryController = inventoryController;
            _toast = toast;
        }

        /// onSaved runs after a valid deck is saved, e.g. to start the battle.
        public void Open(Action onSaved = null)
        {
            _onSaved = onSaved;
            saveButtonText.text = onSaved == null ? "Зберегти" : "До бою";
            windowRoot.SetActive(true);
        }

        private void Close() => windowRoot.SetActive(false);

        private void OnEnable()
        {
            closeButton.onClick.AddListener(Close);
            saveButton.onClick.AddListener(HandleSaveButtonClick);
            RefreshUI();

            Sounds.Play(Sfx.Shuffle);
            window.alpha = 0;
            window.DOFade(1, 0.25f).SetLink(gameObject);
        }

        private void OnDisable()
        {
            closeButton.onClick.RemoveListener(Close);
            saveButton.onClick.RemoveListener(HandleSaveButtonClick);
        }

        private void RefreshUI()
        {
            foreach (var view in _cards.Values) Destroy(view.gameObject);
            foreach (var row in _rows.Values) Destroy(row.gameObject);
            _cards.Clear();
            _rows.Clear();
            _deck.Clear();
            _deck.AddRange(_inventoryController.GetDeck());

            foreach (var card in Sorted(_inventoryController.GetAvailableCard().Concat(_deck)))
            {
                var view = Instantiate(cardPrefab, cardInventory);
                view.Initialize(card);
                view.OnCardClicked += HandleCardClick;
                view.OnCardHovered += Highlight;
                view.OnCardHovered += _ => Sounds.Play(Sfx.CardHover);
                view.GetComponent<CardMovement>().enabled = false;
                _cards[card] = view;
            }

            if (_cards.Count > 0) Highlight(_cards.Values.First());
            UpdateDeck();
        }

        private void Highlight(InventoryCardView view)
        {
            if (_highlighted != null) _highlighted.GetComponent<CardMovement>().SetGlow(false);
            _highlighted = view;
            view.GetComponent<CardMovement>().SetGlow(true);
            preview.Initialize(view.CardInstance);
        }

        private static IEnumerable<CardInstance> Sorted(IEnumerable<CardInstance> cards) => cards
            .OrderBy(c => c.Data.cardManaCost).ThenBy(c => c.CardType).ThenBy(c => c.CardName, StringComparer.Ordinal);

        private List<CardData> DeckData() => _deck.Select(card => card.Data).ToList();

        // ---------- choosing cards ----------

        private void HandleCardClick(InventoryCardView view)
        {
            var card = view.CardInstance;
            if (_deck.Contains(card))
            {
                RemoveFromDeck(card);
                return;
            }

            var refusal = DeckRules.CheckAdd(DeckData(), card.Data);
            if (refusal != null)
            {
                Refuse(refusal, view.transform);
                return;
            }

            _deck.Add(card);
            Sounds.Play(Sfx.CardPlace);
            UpdateDeck();
            Fly(view, view.transform.position, 1f, _rows[card].transform.position, 0.2f);
        }

        private void RemoveFromDeck(CardInstance card)
        {
            var view = _cards[card];
            Fly(view, _rows[card].transform.position, 0.2f, view.transform.position, 1f);
            _deck.Remove(card);
            Sounds.Play(Sfx.CardSlide);
            UpdateDeck();
        }

        // A copy of the card travels between the grid and the list, the card itself stays in place
        private void Fly(InventoryCardView view, Vector3 from, float fromScale, Vector3 to, float toScale)
        {
            var ghost = Instantiate(view, from, Quaternion.identity, effects);
            ghost.SetDimmed(false);
            ghost.SetChecked(false);
            ghost.transform.localScale = Vector3.one * fromScale;
            var group = ghost.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            DOTween.Sequence().SetLink(ghost.gameObject)
                .Append(ghost.transform.DOMove(to, 0.35f).SetEase(Ease.InOutCubic))
                .Join(ghost.transform.DOScale(toScale, 0.35f).SetEase(Ease.InOutCubic))
                .Join(group.DOFade(0.2f, 0.35f).SetEase(Ease.InQuad))
                .OnComplete(() => Destroy(ghost.gameObject));
        }

        private void Refuse(string reason, Transform source)
        {
            _toast.Show(reason);
            Sounds.Play(Sfx.Refuse);
            source.DOComplete();
            source.DOPunchRotation(new Vector3(0, 0, 5), 0.35f, 14).SetLink(source.gameObject);
            countText.transform.DOComplete();
            countText.transform.DOPunchScale(Vector3.one * 0.25f, 0.35f, 6).SetLink(gameObject);
        }

        // ---------- drawing ----------

        private void UpdateDeck()
        {
            foreach (var card in _rows.Keys.Except(_deck).ToList())
            {
                Destroy(_rows[card].gameObject);
                _rows.Remove(card);
            }

            var index = 0;
            foreach (var card in Sorted(_deck))
            {
                var place = new Vector2(0, -RowStep * index++);
                if (_rows.TryGetValue(card, out var row))
                {
                    var rect = (RectTransform)row.transform;
                    rect.DOKill();
                    rect.DOAnchorPos(place, 0.25f).SetLink(row.gameObject);
                    continue;
                }
                row = Instantiate(rowPrefab, deckCards);
                row.Initialize(card.Data, () => RemoveFromDeck(card));
                ((RectTransform)row.transform).anchoredPosition = place;
                _rows[card] = row;
            }

            foreach (var pair in _cards)
            {
                var chosen = _deck.Contains(pair.Key);
                pair.Value.SetChecked(chosen);
                pair.Value.SetDimmed(!chosen);
            }

            for (var i = 0; i < manaBars.Length; i++)
            {
                var count = _deck.Count(c => c.Data.cardManaCost == i + 1);
                manaBarTexts[i].text = count > 0 ? count.ToString() : "";
                manaBars[i].DOKill();
                manaBars[i].DOSizeDelta(new Vector2(manaBars[i].sizeDelta.x, Mathf.Min(BarMax, BarStep * count)), 0.3f)
                    .SetEase(Ease.OutCubic).SetLink(gameObject);
            }

            var error = DeckRules.Validate(DeckData());
            summaryText.text = $"{_deck.Count} у колоді, {_cards.Count - _deck.Count} лишаються вдома";
            statusText.text = error ?? "Колода готова";
            statusText.color = error == null ? Good : Bad;
            countText.text = $"{_deck.Count}/{DeckRules.DeckSize}";
            countRing.DOKill();
            countRing.DOFillAmount((float)_deck.Count / DeckRules.DeckSize, 0.3f).SetLink(gameObject);
        }

        private void HandleSaveButtonClick()
        {
            var error = DeckRules.Validate(DeckData());
            if (error != null)
            {
                Refuse(error, saveButton.transform);
                return;
            }

            _inventoryController.SaveState(_deck.ToList(), _cards.Keys.Except(_deck).ToList());
            Sounds.Play(Sfx.Button);
            Close();
            if (_onSaved == null) _toast.Show("Колоду збережено");
            else _onSaved();
        }
    }
}
