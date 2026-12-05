using System.Collections.Generic;
using UnityEngine;

public class Deck
{
    public List<CardDefinition> drawPile = new List<CardDefinition>();
    public List<CardDefinition> handCards = new List<CardDefinition>();
    public List<CardDefinition> discardPile = new List<CardDefinition>();

    public List<CardDefinition> exhaustPile = new List<CardDefinition>();

    public List<CardDefinition> GetOwnedCards()
    {
        List<CardDefinition> cards = new List<CardDefinition>();
        AddOwnedCards(cards, drawPile);
        AddOwnedCards(cards, handCards);
        AddOwnedCards(cards, discardPile);
        AddOwnedCards(cards, exhaustPile);
        return cards;
    }

    // 같은 ID가 아니라 선택한 실제 카드 한 장을 제거한다.
    public bool RemoveOwnedCard(CardDefinition card)
    {
        if (card == null || card.temporary) return false;
        return drawPile.Remove(card) || handCards.Remove(card) || discardPile.Remove(card) || exhaustPile.Remove(card);
    }

    private void AddOwnedCards(List<CardDefinition> cards, List<CardDefinition> pile)
    {
        for (int i = 0; i < pile.Count; i++)
            if (!pile[i].temporary) cards.Add(pile[i]);
    }

    // 새 게임이 아니라 다음 전투로 이동할 때 호출한다. 기존 객체를 보존한다.
    public void ResetForStage()
    {
        drawPile.AddRange(handCards);
        drawPile.AddRange(discardPile);
        drawPile.AddRange(exhaustPile);
        handCards.Clear();
        discardPile.Clear();
        exhaustPile.Clear();
        for (int i = drawPile.Count - 1; i >= 0; i--)
        {
            if (drawPile[i].temporary) drawPile.RemoveAt(i);
            else drawPile[i].freeUntilPlayed = false;
        }
    }

    public void DiscardHand() //손패 모두 버리기
    {
        // 손패 데이터를 전부 버린 카드 더미로 옮긴다.
        discardPile.AddRange(handCards);
        handCards.Clear();
    }

    public bool DiscardCard(CardDefinition card) //손패 한장 버리기
    {
        if (!handCards.Remove(card))
        {
            return false;
        }

        discardPile.Add(card);
        return true;
    }

    public CardDefinition DrawOne()
    {
        if (drawPile.Count == 0)
        {
            // 뽑기 더미가 비면 버린 카드를 가져와 다시 무작위로 뽑는다.
            drawPile.AddRange(discardPile);
            discardPile.Clear();
        }

        if (drawPile.Count == 0)
        {
            return null;
        }

        // 정수 Random.Range는 마지막 값(drawPile.Count)을 포함하지 않는다.
        int randomIndex = Random.Range(0, drawPile.Count);
        CardDefinition card = drawPile[randomIndex];

        drawPile.RemoveAt(randomIndex);
        handCards.Add(card);

        return card;
    }
}
