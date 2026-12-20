using UnityEngine;

// 미니게임·박수·컷인 화면에서 함께 쓰는 색. 인게임 HUD(NpcHudStyle)와 같은 팔레트다.
public static class MinigameColors
{
    public static readonly Color Paper = new Color32(245, 234, 216, 255);
    public static readonly Color Navy = new Color32(27, 28, 46, 255);
    public static readonly Color Ink = new Color32(27, 38, 72, 255);
    public static readonly Color Plate = new Color32(13, 78, 158, 255);
    public static readonly Color Cream = new Color32(255, 246, 228, 255);
    public static readonly Color Gold = new Color32(242, 184, 22, 255);
    public static readonly Color PaleGold = new Color32(255, 236, 140, 255);
    public static readonly Color Mint = new Color32(70, 205, 150, 255);
    public static readonly Color Coral = new Color32(240, 74, 74, 255);
    public static readonly Color Sky = new Color32(214, 236, 255, 255);
    public static readonly Color Track = new Color32(222, 208, 186, 255);
    public static readonly Color Muted = new Color32(110, 104, 120, 255);
    public static readonly Color Sleeve = new Color32(59, 91, 189, 255);
    public static readonly Color Shade = new Color(.04f, .05f, .12f, .55f);

    public static Color Of(string result) =>
        result == RescueResult.Perfect ? Gold : result == RescueResult.Good ? Mint : Coral;

    public static Color WithAlpha(this Color color, float alpha) => new Color(color.r, color.g, color.b, alpha);
}
