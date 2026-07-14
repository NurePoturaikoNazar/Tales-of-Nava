using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

using Nava_sprint.Cards;
using System;

public class CardView : MonoBehaviour
{
    private CardData _cardData;

    [SerializeField] private Image cardArtImage;
    [SerializeField] private Image cardFactionBackground; 
    [SerializeField] private TextMeshProUGUI cardNameText;
    [SerializeField] private TextMeshProUGUI cardHealthText;
    [SerializeField] private TextMeshProUGUI cardDamageText;
    [SerializeField] private TextMeshProUGUI cardManaCostText;
    [SerializeField] private Image [] typeImages;
    [SerializeField] private Image [] rangeImages; //bool
    
    public virtual void Initialize(CardInstance cardData)
    {
        if (cardData == null || !cardData.Data)
        {
            return;
        }

        _cardData = cardData.Data;
        UpdateCardView();
    }

    public void UpdateCardView(){
        
        // update card stats
        cardNameText.text = _cardData.cardName;
        cardHealthText.text = _cardData.cardHealth.ToString();
        cardDamageText.text = _cardData.cardDamage.ToString();
        cardManaCostText.text = _cardData.cardManaCost.ToString();

        // update matching card background color based on card faction
        cardFactionBackground.color = _cardData.cardFaction switch {
            CardData.CardFaction.Undead => Color.darkSalmon,
            CardData.CardFaction.Faint => Color.darkCyan,
            CardData.CardFaction.Neutral => Color.darkGreen,
            _ => Color.whiteSmoke,
        };

        // update card type image
        typeImages[(int)_cardData.cardType].gameObject.SetActive(true);
        
        // update card range image
        rangeImages[(int)_cardData.rangeType].gameObject.SetActive(true);

        //update card image
        cardArtImage.sprite = _cardData.cardArt;
    }
}
