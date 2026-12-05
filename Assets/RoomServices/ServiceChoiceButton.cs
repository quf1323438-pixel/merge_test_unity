using UnityEngine;

public enum ServiceChoice { Card, Seal, Upgrade }

// 버튼마다 선택 번호를 보관한다. 람다 없이 Inspector/일반 메서드로 연결한다.
public class ServiceChoiceButton : MonoBehaviour
{
    public CardServiceUI ui;
    public ServiceChoice choice;
    public int index;
    public UnityEngine.UI.Image picture;
    public UnityEngine.UI.Image border;
    public TMPro.TMP_Text label;

    public void Choose()
    {
        if (choice == ServiceChoice.Card) ui.SelectCard(index);
        else if (choice == ServiceChoice.Seal) ui.SelectSeal(index);
        else ui.SelectUpgrade(index);
    }
}
