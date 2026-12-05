using System;
using System.Collections.Generic;
using UnityEngine;

public class CardDatabase : MonoBehaviour
{
    [SerializeField]
    private TextAsset cardDatabaseCsv;

    [SerializeField]
    private TextAsset startingDeckCsv;

    // CSV에서 읽은 전체 카드와 직업별 시작 덱 설정이다.
    public List<CardDefinition> cards = new List<CardDefinition>();
    public List<StartingDeckEntry> startingDeckEntries = new List<StartingDeckEntry>();

    public Deck CurrentDeck { get; private set; }

    private bool isLoaded;

    private void Awake()
    {
        LoadData();
    }

    public void LoadData()
    {
        if (isLoaded)
        {
            return;
        }

        cards.Clear();
        startingDeckEntries.Clear();

        LoadCards();
        LoadStartingDeck();

        isLoaded = true;
    }

    private void LoadCards()
    {
        List<string[]> rows = CsvReader.Read(cardDatabaseCsv.text);

        // 0번째 줄은 열 이름이므로 1번째 줄부터 읽는다.
        for (int i = 1; i < rows.Count; i++)
        {
            string[] cells = rows[i];

            if (cells.Length != 10)
            {
                throw new FormatException("CardDatabase의 " + (i + 1) + "행은 10열이어야 합니다.");
            }

            CharacterClass job;
            if (!Enum.TryParse(cells[1], out job) || job == CharacterClass.None)
            {
                throw new FormatException("카드의 직업을 확인해주세요: " + cells[1]);
            }

            int cost;
            if (!int.TryParse(cells[3], out cost) || cost < 0)
            {
                throw new FormatException("카드의 비용을 확인해주세요: " + cells[0]);
            }

            int chainStep;
            if (!int.TryParse(cells[5], out chainStep) || chainStep < 0 || chainStep > 3)
            {
                throw new FormatException("카드의 연계 단계를 확인해주세요: " + cells[0]);
            }

            if (string.IsNullOrWhiteSpace(cells[0]) || FindCard(cells[0]) != null)
            {
                throw new FormatException("카드 ID가 비어 있거나 중복됩니다: " + cells[0]);
            }

            CardDefinition card = new CardDefinition();
            card.cardId = cells[0];
            card.characterClass = job;
            card.cardName = cells[2];
            card.cost = cost;
            card.cardCategory = cells[4];
            card.chainStep = chainStep;
            card.imageFile = cells[6];
            card.linkedImageFile = cells[7];
            card.description = cells[8];
            card.linkedDescription = cells[9];

            cards.Add(card);
        }
    }

    private void LoadStartingDeck()
    {
        List<string[]> rows = CsvReader.Read(startingDeckCsv.text);

        for (int i = 1; i < rows.Count; i++)
        {
            string[] cells = rows[i];

            if (cells.Length != 4)
            {
                throw new FormatException("StartingDeck의 " + (i + 1) + "행은 4열이어야 합니다.");
            }

            CharacterClass job;
            if (!Enum.TryParse(cells[0], out job) || job == CharacterClass.None || job == CharacterClass.Common)
            {
                throw new FormatException("시작 덱의 직업을 확인해주세요: " + cells[0]);
            }

            int count;
            if (!int.TryParse(cells[3], out count) || count < 1)
            {
                throw new FormatException("시작 카드의 수량을 확인해주세요: " + cells[1]);
            }

            CardDefinition card = FindCard(cells[1]);
            if (card == null)
            {
                throw new FormatException("시작 덱에 등록된 카드가 없습니다: " + cells[1]);
            }

            if (card.characterClass != job && card.characterClass != CharacterClass.Common)
            {
                throw new FormatException("시작 카드의 직업이 일치하지 않습니다: " + cells[1]);
            }

            StartingDeckEntry entry = new StartingDeckEntry();
            entry.characterClass = job;
            entry.cardId = cells[1];
            entry.count = count;

            startingDeckEntries.Add(entry);
        }
    }

    public CardDefinition FindCard(string cardId)
    {
        for (int i = 0; i < cards.Count; i++) //카드 데이터 전체 탐색
        {
            if (cards[i].cardId == cardId)
            {
                return cards[i]; //카드 데이터 리스트 위치 값 반환
            }
        }

        return null;
    }

    public void CreateStartingDeck(CharacterClass job)
    {
        // 다른 스크립트의 Awake에서 먼저 호출해도 데이터를 준비한다.
        LoadData();

        if (job != CharacterClass.Warrior && job != CharacterClass.Mage && job != CharacterClass.Archer)
        {
            throw new ArgumentException("전사, 마법사, 궁수 중 하나를 선택해주세요.");
        }

        Deck deck = new Deck();

        for (int i = 0; i < startingDeckEntries.Count; i++)
        {
            StartingDeckEntry entry = startingDeckEntries[i];

            if (entry.characterClass == job)
            {
                CardDefinition card = FindCard(entry.cardId);

                for (int j = 0; j < entry.count; j++)
                {
                    deck.drawPile.Add(card.CreateCopy());
                }
            }
        }

        if (deck.drawPile.Count == 0)
        {
            throw new InvalidOperationException("선택한 직업의 시작 덱이 비어 있습니다.");
        }

        CurrentDeck = deck;
    }
}
