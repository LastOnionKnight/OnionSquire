using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace OnionSquire.Windows.Components;

public static class Styling
{
    // Palette
    public static readonly Vector4 AccentBlue      = new(0.28f, 0.58f, 0.96f, 1.0f);
    public static readonly Vector4 AccentGold      = new(0.92f, 0.78f, 0.28f, 1.0f);
    public static readonly Vector4 AccentGreen     = new(0.35f, 0.85f, 0.50f, 1.0f);
    public static readonly Vector4 AccentCrimson   = new(0.92f, 0.38f, 0.42f, 1.0f);
    public static readonly Vector4 AccentPurple    = new(0.72f, 0.48f, 0.92f, 1.0f);
    
    public static readonly Vector4 CardBg          = new(0.08f, 0.13f, 0.20f, 0.60f);
    public static readonly Vector4 CardBorder      = new(0.20f, 0.32f, 0.48f, 0.45f);
    public static readonly Vector4 CardBgHover     = new(0.12f, 0.18f, 0.28f, 0.75f);
    public static readonly Vector4 TrackBg         = new(0.05f, 0.08f, 0.13f, 0.80f);

    public static readonly Vector4 TextStrong      = new(0.95f, 0.97f, 1.00f, 1.0f);
    public static readonly Vector4 TextMuted       = new(0.65f, 0.75f, 0.85f, 1.0f);
    public static readonly Vector4 TextDim         = new(0.45f, 0.55f, 0.65f, 1.0f);

    public const float WindowRounding = 14f;
    public const float CardRounding   = 10f;
    public const float PillRounding   = 14f;

    public static uint Col(Vector4 c) => ImGui.GetColorU32(c);

    /// <summary>
    /// Draws a frosted card container with rounded corners and border.
    /// </summary>
    public static void Card(ImDrawListPtr dl, Vector2 min, Vector2 max, float rounding, Vector4 border, Vector4 bg)
    {
        dl.AddRectFilled(min, max, Col(bg), rounding);
        dl.AddRect(min, max, Col(border), rounding, ImDrawFlags.RoundCornersAll, 1f);
        // Subtle top edge highlight
        dl.AddLine(new Vector2(min.X + rounding, min.Y + 1f), new Vector2(max.X - rounding, min.Y + 1f), Col(new Vector4(1f, 1f, 1f, 0.08f)), 1f);
    }

    /// <summary>
    /// Draws an active status indicator pill with a glowing dot.
    /// </summary>
    public static void StatusPill(string label, bool active, Vector4 activeColor)
    {
        var col = active ? activeColor : TextDim;
        var p = ImGui.GetCursorScreenPos();
        var ts = ImGui.CalcTextSize(label);
        var pad = new Vector2(10f, 4f);
        var totalSize = new Vector2(ts.X + 18f + pad.X * 2, ts.Y + pad.Y * 2);
        var end = p + totalSize;
        var dl = ImGui.GetWindowDrawList();

        var bg = active ? new Vector4(col.X, col.Y, col.Z, 0.15f) : new Vector4(0.1f, 0.1f, 0.12f, 0.4f);
        var border = active ? new Vector4(col.X, col.Y, col.Z, 0.35f) : new Vector4(0.3f, 0.3f, 0.35f, 0.3f);
        dl.AddRectFilled(p, end, Col(bg), 12f);
        dl.AddRect(p, end, Col(border), 12f);

        // Dot
        var dotCenter = new Vector2(p.X + pad.X + 4f, p.Y + totalSize.Y * 0.5f);
        if (active)
        {
            dl.AddCircleFilled(dotCenter, 5f, Col(new Vector4(col.X, col.Y, col.Z, 0.3f)));
        }
        dl.AddCircleFilled(dotCenter, 3f, Col(col));

        // Label
        dl.AddText(new Vector2(dotCenter.X + 8f, p.Y + pad.Y), Col(active ? TextStrong : TextDim), label);
        ImGui.Dummy(totalSize);
    }

    /// <summary>
    /// Draws a sleek horizontal capacity progress bar.
    /// </summary>
    public static void CapacityBar(ImDrawListPtr dl, Vector2 min, Vector2 max, int current, int maxCap, float rounding = 4f)
    {
        dl.AddRectFilled(min, max, Col(TrackBg), rounding);
        dl.AddRect(min, max, Col(CardBorder), rounding);

        float fillRatio = maxCap > 0 ? Math.Clamp((float)current / maxCap, 0f, 1f) : 0f;
        if (fillRatio > 0f)
        {
            float fillWidth = (max.X - min.X) * fillRatio;
            var fillMax = new Vector2(min.X + fillWidth, max.Y);

            Vector4 fillCol = fillRatio switch
            {
                >= 0.98f => AccentCrimson,
                >= 0.90f => AccentGold,
                _ => AccentGreen
            };

            dl.AddRectFilled(min, fillMax, Col(fillCol), rounding);
        }
    }
}
