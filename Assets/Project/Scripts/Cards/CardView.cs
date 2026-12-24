using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

using Nava_sprint.Cards;
using System;

public class CardView : MonoBehaviour
{
    private CardInstance _card;
    private CardData _cardData;

    [SerializeField] private Image cardArtImage;
    [SerializeField] private Image cardFactionBackground; 
    [SerializeField] private TextMeshProUGUI cardNameText;
    [SerializeField] private TextMeshProUGUI cardHealthText;
    [SerializeField] private TextMeshProUGUI cardDamageText;
    [SerializeField] private TextMeshProUGUI cardManaCostText;
    [SerializeField] private Image [] typeImages;
    [SerializeField] private Image [] rangeImages; //bool
    [SerializeField] private TextMeshProUGUI cardDescriptionText;
    [SerializeField] private GameObject [] hiddenForSupport; // attack, health, range
    
    public virtual void Initialize(CardInstance cardData)
    {
        if (cardData == null || !cardData.Data)
        {
            return;
        }

        _card = cardData;
        _cardData = cardData.Data;
        UpdateCardView();
    }

    public void UpdateCardView(){
        
        // update card stats
        cardNameText.text = _cardData.cardName;
        cardHealthText.text = _card.CurrentHealth.ToString();
        cardDamageText.text = _card.CurrentDamage.ToString();
        cardManaCostText.text = _card.CurrentManaCost.ToString();
        cardDescriptionText.text = _cardData.shortDescription;
        foreach (var part in hiddenForSupport) part.SetActive(_cardData.cardType != CardData.CardType.Support);

        // faction color shows only while the card has no art
        cardFactionBackground.color = _cardData.cardFaction switch {
            CardData.CardFaction.Undead => Color.darkSalmon,
            CardData.CardFaction.Faint => Color.darkCyan,
            CardData.CardFaction.Neutral => Color.darkGreen,
            _ => Color.whiteSmoke,
        };

        // update card type image
        for (var i = 0; i < typeImages.Length; i++) typeImages[i].gameObject.SetActive(i == (int)_cardData.cardType);
        
        // update card range image
        for (var i = 0; i < rangeImages.Length; i++) rangeImages[i].gameObject.SetActive(i == (int)_cardData.rangeType);

        //update card image
        cardArtImage.sprite = _cardData.cardArt;
        cardArtImage.enabled = _cardData.cardArt != null;
    }
}
