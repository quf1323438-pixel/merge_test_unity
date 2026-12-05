using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

public class HandManager : MonoBehaviour
{
    public TurnManager turnManager;
    [SerializeField]
    private CardDatabase cardDatabase;

    [SerializeField]
    private CardEffectResolver effects;

    // 직업 선택창이 연결되기 전에는 이 값으로 테스트한다.
    [SerializeField]
    private CharacterClass selectedJob = CharacterClass.Warrior;

    [SerializeField]
    private GameObject cardPrefab;

    [SerializeField]
    private RectTransform handArea;

    [SerializeField]
    private RectTransform drawPoint;

    [SerializeField]
    private SplineContainer splineContainer;

    [SerializeField]
    private float cardSpacing = 0.1f;

    [SerializeField]
    [Min(1)]
    private int cardsPerTurn = 5;

    [SerializeField]
    [Min(0f)]
    private float drawInterval = 0.15f;

    public CharacterClass SelectedJob { get { return selectedJob; } }

    public BattleTurn CurrentTurn { get; private set; } = BattleTurn.Monster;
    public bool IsDrawing { get; private set; }

    private Coroutine drawRoutine;

    // 현재 화면에 나와 있는 카드들을 저장한다.
    private List<GameObject> handCards = new List<GameObject>();

    private void Start()
    {
        if (cardDatabase.CurrentDeck == null)
        {
            PrepareDeck(selectedJob);
        }
    }

    // 직업 선택 담당자가 선택한 열거형 값을 이 메서드에 전달한다.
    public void PrepareDeck(CharacterClass job)
    {
        cardDatabase.CreateStartingDeck(job);
        selectedJob = job;

        StopDrawing();
        CurrentTurn = BattleTurn.Monster;
        ClearHandObjects();
        if (effects != null) { effects.stageProps.ResetRun(); effects.ResetStage(); }

        Debug.Log(job + " 시작 덱 준비: " + cardDatabase.CurrentDeck.drawPile.Count + "장");
    }

    // 지도 담당자가 다음 전투를 시작할 때 호출. 새 덱을 만들지 않는다.
    public void BeginStage()
    {
        if (cardDatabase.CurrentDeck == null) { PrepareDeck(selectedJob); return; }
        StopDrawing();
        CurrentTurn = BattleTurn.Monster;
        ClearHandObjects();
        cardDatabase.CurrentDeck.ResetForStage();
        if (effects != null) effects.ResetStage();
    }

    // 전투 종료는 턴 종료와 다르다. 종료 효과를 다시 실행하지 않고 정리만 한다.
    public void FinishBattle()
    {
        StopDrawing();
        CurrentTurn = BattleTurn.Monster;
        ClearHandObjects();
        if (cardDatabase.CurrentDeck != null) cardDatabase.CurrentDeck.ResetForStage();
    }

    private void ClearHandObjects()
    {
        for (int i = 0; i < handCards.Count; i++)
        {
            handCards[i].SetActive(false);
            Destroy(handCards[i]);
        }

        handCards.Clear();
    }

    // 팀원의 턴 시스템에서 플레이어 턴 또는 몬스터 턴을 알려준다.
    public bool ChangeTurn(BattleTurn turn)
    {
        if (!isActiveAndEnabled || CurrentTurn == turn)
        {
            return false;
        }

        if (cardDatabase.CurrentDeck == null)
        {
            PrepareDeck(selectedJob);
        }

        StopDrawing();
        CurrentTurn = turn;

        if (turn == BattleTurn.Player)
        {
            if (effects != null) effects.BeginPlayerTurn();
            IsDrawing = true;
            drawRoutine = StartCoroutine(DrawCards());

            // 뽑을 카드가 없어 코루틴이 바로 끝난 경우도 정리한다.
            if (!IsDrawing)
            {
                drawRoutine = null;
            }
        }
        else
        {
            if (effects != null) effects.EndPlayerTurn();
            DiscardTurnHand();
        }

        Debug.Log("턴 변경: " + turn);
        return true;
    }

    public bool CanUseCards()
    {
        if (turnManager != null && !turnManager.IsBattleRunning) return false;
        if (effects != null && (effects.StageEnded || effects.context.Health <= 0)) return false;
        return isActiveAndEnabled && CurrentTurn == BattleTurn.Player && !IsDrawing;
    }

    private IEnumerator DrawCards()
    {
        WaitForSeconds delay = new WaitForSeconds(drawInterval);

        int count = cardsPerTurn;
        if (effects != null) count += effects.ConsumeExtraDraw();

        for (int i = 0; i < count; i++)
        {
            if (DrawOneCard() == null)
            {
                break;
            }

            yield return delay;
        }

        IsDrawing = false;
        drawRoutine = null;
    }

    private void StopDrawing()
    {
        if (drawRoutine != null)
        {
            StopCoroutine(drawRoutine);
            drawRoutine = null;
        }

        IsDrawing = false;
    }

    private void OnDisable()
    {
        StopDrawing();
    }

    public void DrawCard()
    {
        if (!CanUseCards())
        {
            return;
        }

        DrawOneCard();
    }

    private CardDefinition DrawOneCard()
    {
        CardDefinition drawnCard = cardDatabase.CurrentDeck.DrawOne();

        if (drawnCard == null)
        {
            Debug.Log("뽑을 카드가 없습니다.");
            return null;
        }

        ShowCard(drawnCard);
        Debug.Log("드로우: " + drawnCard.cardName + " / ID: " + drawnCard.cardId);
        return drawnCard;
    }

    private void ShowCard(CardDefinition drawnCard)
    {
        GameObject card = Instantiate(cardPrefab, handArea);
        card.GetComponent<CardView>().SetCard(drawnCard);
        card.GetComponent<CardDrag>().Initialize(this);

        // 새 카드는 뽑기 위치에서 출발한다.
        card.transform.position = drawPoint.position;
        card.transform.localRotation = Quaternion.identity;

        handCards.Add(card);

        ArrangeCards();
    }

    public bool UseCard(CardView view, CardTarget target = null)
    {
        if (!CanUseCards())
        {
            return false;
        }

        if (!handCards.Contains(view.gameObject))
        {
            return false;
        }

        CardDefinition card = view.card;

        if (effects != null)
        {
            string reason;
            if (!effects.CanUse(card, target, out reason))
            {
                Debug.Log("카드 사용 불가: " + reason);
                return false;
            }
        }

        // 사용 중인 카드는 손패에서 먼저 빼고, 효과가 끝난 뒤 버린다.
        // 그래야 '손패 전체 불태우기'가 자기 자신을 다시 시전하지 않는다.
        Deck deck = cardDatabase.CurrentDeck;
        if (!deck.handCards.Remove(card)) return false;
        RemoveHandObject(view.gameObject);
        if (effects != null) effects.Use(card, target);
        deck.discardPile.Add(card);
        // 효과와 카드 이동이 모두 끝나야 턴 종료를 요청한다.
        if (effects != null && effects.ConsumeEndTurnRequest())
        {
            if (turnManager != null) turnManager.RequestEndPlayerTurn();
            else ChangeTurn(BattleTurn.Monster); // 이전 단독 카드 테스트용
        }
        Debug.Log("카드 사용 / ID: " + card.cardId + " / 이름: " + card.cardName + " / 효과: " + card.description);
        return true;
    }

    public CardDefinition DrawEffectCard()
    {
        if (CurrentTurn == BattleTurn.Player) return DrawOneCard();
        return null;
    }

    public void GiveCard(CardDefinition definition)
    {
        CardDefinition copy = definition.CreateCopy();
        copy.temporary = true;
        ReturnCard(copy);
    }

    // 상점/보상으로 영구 획득할 때 사용. 테스트/효과 생성 카드와 구분한다.
    public void AcquireCard(CardDefinition definition)
    {
        CardDefinition copy = definition.CreateCopy();
        copy.temporary = false;
        cardDatabase.CurrentDeck.drawPile.Add(copy);
    }

    // 제물처럼 이미 존재하는 한 장을 돌려줄 때는 복제하지 않는다.
    public void ReturnCard(CardDefinition card)
    {
        cardDatabase.CurrentDeck.handCards.Add(card);
        ShowCard(card);
    }

    private void RemoveHandObject(GameObject card)
    {
        handCards.Remove(card);
        card.SetActive(false);
        Destroy(card);
        ArrangeCards();
    }

    private void DiscardTurnHand()
    {
        for (int i = handCards.Count - 1; i >= 0; i--)
        {
            GameObject cardObject = handCards[i];
            CardDefinition card = cardObject.GetComponent<CardView>().card;
            // 데우스 엑스 마키나의 '턴이 끝나도 유지' 효과만 예외다.
            if (card.cardId == "111") continue;
            cardDatabase.CurrentDeck.DiscardCard(card);
            RemoveHandObject(cardObject);
        }
    }

    public int AvailableCardCount()
    {
        Deck deck = cardDatabase.CurrentDeck;
        return deck.drawPile.Count + deck.handCards.Count + deck.discardPile.Count;
    }

    public int ExhaustHand(string id)
    {
        int count = 0;
        for (int i = handCards.Count - 1; i >= 0; i--)
        {
            GameObject cardObject = handCards[i];
            CardDefinition card = cardObject.GetComponent<CardView>().card;
            if (card.cardId != id) continue;
            cardDatabase.CurrentDeck.handCards.Remove(card);
            cardDatabase.CurrentDeck.exhaustPile.Add(card);
            RemoveHandObject(cardObject);
            count++;
        }
        return count;
    }

    public CardDefinition[] ExhaustAllHand()
    {
        Deck deck = cardDatabase.CurrentDeck;
        CardDefinition[] cards = deck.handCards.ToArray();
        deck.exhaustPile.AddRange(deck.handCards);
        deck.handCards.Clear();
        ClearHandObjects();
        return cards;
    }

    public void ExhaustDeckCards(int count)
    {
        Deck deck = cardDatabase.CurrentDeck;
        // 뽑기 더미 → 버린 더미 → 손패 순서로 태운다.
        for (int i = 0; i < count; i++)
        {
            List<CardDefinition> pile = deck.drawPile;
            if (pile.Count == 0) pile = deck.discardPile;
            if (pile.Count > 0)
            {
                int index = Random.Range(0, pile.Count);
                deck.exhaustPile.Add(pile[index]);
                pile.RemoveAt(index);
            }
            else if (handCards.Count > 0)
            {
                GameObject cardObject = handCards[handCards.Count - 1];
                CardDefinition card = cardObject.GetComponent<CardView>().card;
                deck.handCards.Remove(card);
                deck.exhaustPile.Add(card);
                RemoveHandObject(cardObject);
            }
        }
    }

    private void ArrangeCards()
    {
        float spacing = cardSpacing;

        // 스플라인은 시작이 0, 끝이 1이다. 카드가 많으면 간격을 줄인다.
        if (handCards.Count > 1)
        {
            float availableSpacing = 1f / (handCards.Count - 1);
            spacing = Mathf.Min(cardSpacing, availableSpacing);
        }

        // 카드들이 곡선 중앙인 0.5를 기준으로 좌우에 놓이도록 한다.
        float firstPosition = 0.5f - (handCards.Count - 1) * spacing / 2f;

        for (int i = 0; i < handCards.Count; i++)
        {
            float splinePosition = firstPosition + i * spacing;

            // 곡선의 위치와 진행 방향을 읽는다.
            Vector3 position = splineContainer.EvaluatePosition(splinePosition);
            Vector3 direction = splineContainer.EvaluateTangent(splinePosition);

            // 곡선의 월드 좌표를 카드 부모 기준의 좌표로 바꾼다.
            position = handArea.InverseTransformPoint(position);
            direction = handArea.InverseTransformDirection(direction);

            // 곡선이 향하는 방향에 맞춰 카드도 기울인다.
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

            CardMovement movement = handCards[i].GetComponent<CardMovement>();
            movement.MoveTo(position, angle);
        }
    }
}
