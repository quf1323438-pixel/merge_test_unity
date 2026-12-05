using UnityEngine;

// 폰트 파일을 가져오지 않고 실행 중인 OS의 한글 폰트를 사용한다.
public static class CardUpgradeText
{
    private static Font font;

    public static Font GetFont()
    {
        if (font == null)
            font = Font.CreateDynamicFontFromOSFont(new string[]
                { "Apple SD Gothic Neo", "Malgun Gothic", "Noto Sans CJK KR", "Arial" }, 18);
        return font;
    }
}
