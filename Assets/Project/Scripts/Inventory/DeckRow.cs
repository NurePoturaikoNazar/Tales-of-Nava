using System;
using Nava_sprint.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nava_sprint.Inventory
{
    /// One line of the deck list.
    public class DeckRow : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI manaText;
        [SerializeField] private TextMeshProUGUI nameText;
        [SerializeField] private Image art;
        [SerializeField] private Button button;

        public void Initialize(CardData card, Action onClick)
        {
            manaText.text = card.cardManaCost.ToString();
            nameText.text = card.cardName;
            art.sprite = card.cardArt;
            art.enabled = card.cardArt != null;
            art.rectTransform.anchoredPosition = new Vector2(0, (card.artFocus - 0.5f) * art.rectTransform.rect.height);
            button.onClick.AddListener(() => onClick());
        }
    }
}
