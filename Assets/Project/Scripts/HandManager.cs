using UnityEngine;
using Nava_sprint.Cards;
using System.Collections.Generic;
using Nava_sprint.Inventory;


public class HandManager : MonoBehaviour
{
    // setting
    public float fanSpread = 7f;
    public float cardSpacing = 100f;
    public float verticalSpacing = 100f;

    public GameObject cardPrefab; // prefab
    public Transform handTransform; // root of hand position
    public List<GameObject> cardsInHand; // list of card object in hand

    /// from is where the card flies from, the center of the hand by default.
    public InventoryCardView AddCardToHand(CardInstance card, Transform from = null)
    {
        var newCard = Instantiate(cardPrefab, (from ? from : handTransform).position, Quaternion.identity, handTransform);
        var cardView = newCard.GetComponent<InventoryCardView>();
        cardView.Initialize(card);
        cardsInHand.Add(newCard);

        UpdateHandVisuals();
        return cardView;
    }

    public void Remove(GameObject card)
    {
        if (cardsInHand.Remove(card)) UpdateHandVisuals();
    }

    private void UpdateHandVisuals()
    {
        var center = (cardsInHand.Count - 1) / 2f;
        for (var i = 0; i < cardsInHand.Count; i++)
        {
            var offset = i - center;
            var normalized = center > 0 ? offset / center : 0f;
            cardsInHand[i].transform.SetSiblingIndex(i);
            cardsInHand[i].GetComponent<CardMovement>().MoveTo(
                new Vector3(cardSpacing * offset, verticalSpacing * normalized * normalized), fanSpread * offset, 1f);
        }
    }
}
