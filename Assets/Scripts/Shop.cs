using System.Collections.Generic;
using UnityEngine;

// 상점 재고와 실제 소유 덱만 관리한다. 화면 표시는 CardServiceUI가 맡는다.
public class Shop : MonoBehaviour
{
    public RunData run;
    public StageManager stage;
    public HandManager hand;
    public CardDatabase database;
    public TextAsset shopCsv;
    [Min(0)] public int defaultPrice = 45;
    [Range(0, 1)] public float sellRate = 0.5f;
    public ShopCards[] prices = new ShopCards[0];
    public List<CardDefinition> offers = new List<CardDefinition>();
    public List<bool> sold = new List<bool>();
    private RoomNode room;

    public void Enter(RoomNode newRoom)
    {
        if (room == newRoom) return; // 탭 전환/같은 방 표시로 재입고하지 않는다.
        room = newRoom;
        offers.Clear();
        sold.Clear();
        List<CardDefinition> pool = new List<CardDefinition>();
        List<string[]> rows = CsvReader.Read(shopCsv.text);
        for (int i = 1; i < rows.Count; i++)
        {
            if (rows[i].Length == 0) continue;
            CardDefinition card = database.FindCard(rows[i][0]);
            if (card == null || pool.Contains(card)) continue;
            if (card.characterClass == CharacterClass.Common || card.characterClass == hand.SelectedJob) pool.Add(card);
        }
        for (int i = 0; i < 3 && pool.Count > 0; i++)
        {
            int index = Random.Range(0, pool.Count);
            offers.Add(pool[index]);
            sold.Add(false);
            pool.RemoveAt(index);
        }
    }

    public int GetPrice(CardDefinition card)
    {
        for (int i = 0; i < prices.Length; i++)
            if (prices[i].id == card.cardId) return Mathf.Max(0, prices[i].price);
        return Mathf.Max(0, defaultPrice);
    }

    public int GetSellPrice(CardDefinition card)
    {
        return Mathf.FloorToInt(GetPrice(card) * sellRate);
    }

    bool IsOpen()
    {
        return room != null && stage.CurrentRoom == room && room.type == RoomType.Shop;
    }

    public bool TryBuy(int index, out string reason)
    {
        reason = "";
        if (!IsOpen()) reason = "상점에 입장해주세요.";
        else if (index < 0 || index >= offers.Count) reason = "카드를 선택해주세요.";
        else if (sold[index]) reason = "이미 판매된 카드입니다.";
        else if (!run.TrySpendGold(GetPrice(offers[index]))) reason = "골드가 부족합니다.";
        else
        {
            hand.AcquireCard(offers[index]);
            sold[index] = true;
            return true;
        }
        return false;
    }

    public bool TrySell(CardDefinition card, out string reason)
    {
        reason = "";
        if (!IsOpen()) reason = "상점에 입장해주세요.";
        else if (card == null || !database.CurrentDeck.RemoveOwnedCard(card)) reason = "소유 카드를 선택해주세요.";
        else
        {
            run.AddGold(GetSellPrice(card));
            return true;
        }
        return false;
    }
}
