using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace OnionSquire.Windows.Components;

public static class MetricTile
{
    public const float DefaultHeight = 62f;

    public static void Draw(string label, string value, string detail, Vector4 accent, float width, float height = DefaultHeight)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var size = new Vector2(width, height * scale);
        var origin = ImGui.GetCursorScreenPos();
        var end = origin + size;
        var dl = ImGui.GetWindowDrawList();

        // Card backing
        Styling.Card(dl, origin, end, Styling.CardRounding * scale, Styling.CardBorder, Styling.CardBg);

        float padX = 12f * scale;
        float padY = 8f * scale;

        // Accent indicator dot + Label
        var dotCenter = new Vector2(origin.X + padX + 3f, origin.Y + padY + 6f);
        dl.AddCircleFilled(dotCenter, 4f, Styling.Col(accent));
        dl.AddText(new Vector2(dotCenter.X + 8f, origin.Y + padY), Styling.Col(Styling.TextMuted), label);

        // Big Primary Value
        float valY = origin.Y + padY + 18f * scale;
        dl.AddText(new Vector2(origin.X + padX, valY), Styling.Col(Styling.TextStrong), value);

        // Trailing Detail
        if (!string.IsNullOrEmpty(detail))
        {
            var detailSize = ImGui.CalcTextSize(detail);
            dl.AddText(new Vector2(end.X - padX - detailSize.X, valY + 2f), Styling.Col(accent), detail);
        }

        ImGui.Dummy(size);
    }
}
