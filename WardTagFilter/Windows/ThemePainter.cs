using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace WardTagFilter.Windows;

/// <summary>Applies a theme to one window, without touching any other plugin's windows.</summary>
public sealed class ThemePainter
{
    private const float GlitterAreaPerSpeck = 1100;

    private Theme? active;
    private int colors;
    private int styles;

    /// <summary>Call before the window begins. Must be followed by <see cref="Pop"/> in the same frame.</summary>
    public void Push(Theme? theme)
    {
        Pop();
        active = theme;
        if (theme == null)
            return;

        foreach (var (slot, color) in theme.Colors())
        {
            ImGui.PushStyleColor(slot, color);
            colors++;
        }

        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
        styles++;
        ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, 3 * ImGuiHelpers.GlobalScale);
        styles++;
    }

    /// <summary>Safe to call more than once.</summary>
    public void Pop()
    {
        if (colors > 0)
            ImGui.PopStyleColor(colors);
        if (styles > 0)
            ImGui.PopStyleVar(styles);
        colors = 0;
        styles = 0;
    }

    /// <summary>Call first inside the window, so that everything else is drawn on top.</summary>
    public void DrawBackground(bool animate)
    {
        if (active is not { } theme)
            return;

        var list = ImGui.GetWindowDrawList();
        var border = Vector2.One;
        var min = ImGui.GetWindowPos() + new Vector2(0, ImGui.GetFrameHeight()) + border;
        var max = ImGui.GetWindowPos() + ImGui.GetWindowSize() - border;
        if (max.X <= min.X || max.Y <= min.Y)
            return;

        list.PushClipRect(min, max, false);

        if (theme.Top != theme.Bottom)
        {
            // The window is already filled with the bottom colour; fade the top colour in over it.
            // GetColorU32 keeps the window's own transparency setting.
            var top = ImGui.GetColorU32(Theme.Rgb(theme.Top, theme.Opacity));
            var clear = ImGui.GetColorU32(Theme.Rgb(theme.Top, 0));
            var rounding = new Vector2(ImGui.GetStyle().WindowRounding, 0);
            list.AddRectFilledMultiColor(min, max with { Y = max.Y - rounding.X }, top, top, clear, clear);
        }

        if (theme.Glitter)
            DrawGlitter(list, min, max, animate ? ImGui.GetTime() : 0);

        list.PopClipRect();
    }

    private static void DrawGlitter(ImDrawListPtr list, Vector2 min, Vector2 max, double time)
    {
        var scale = ImGuiHelpers.GlobalScale;
        var size = max - min;
        var count = (int)Math.Clamp(size.X * size.Y / (GlitterAreaPerSpeck * scale * scale), 60, 280);

        for (var i = 0; i < count; i++)
        {
            var speck = Glitter.At(i, time);
            var center = min + (speck.Position * size);
            var radius = speck.Size * scale;

            if (!speck.IsStar)
            {
                list.AddCircleFilled(center, radius, Color(speck, 0.75f), 6);
                continue;
            }

            // A four-pointed star: a soft glow with two thin crossing diamonds.
            radius *= 0.5f + (0.5f * speck.Brightness);
            list.AddCircleFilled(center, radius * 0.55f, Color(speck, 0.18f), 12);
            var color = Color(speck, 0.85f);
            var thin = radius * 0.16f;
            Diamond(list, center, radius, thin, color);
            Diamond(list, center, thin, radius, color);
        }
    }

    private static void Diamond(ImDrawListPtr list, Vector2 center, float halfWidth, float halfHeight, uint color) =>
        list.AddQuadFilled(
            center - new Vector2(0, halfHeight),
            center + new Vector2(halfWidth, 0),
            center + new Vector2(0, halfHeight),
            center - new Vector2(halfWidth, 0),
            color);

    private static uint Color(Sparkle speck, float strength) =>
        ImGui.GetColorU32(Theme.Rgb(speck.Color, speck.Brightness * strength));
}
