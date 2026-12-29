using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace WardTagFilter;

/// <summary>
/// A window theme. The background fades from <paramref name="Top"/> to <paramref name="Bottom"/>; every other widget
/// colour is worked out from the ones given here. Colours are 0xRRGGBB.
/// </summary>
public sealed record Theme(
    string Id, string Name,
    uint Top, uint Bottom, uint Title, uint Border,
    uint Text, uint Muted, uint Accent,
    uint Button, uint Field, uint Highlight,
    float Opacity = 1, bool Glitter = false)
{
    public IEnumerable<(ImGuiCol Slot, Vector4 Color)> Colors()
    {
        var text = Rgb(Text);
        var accent = Rgb(Accent);
        var button = Rgb(Button);
        var field = Rgb(Field);
        var highlight = Rgb(Highlight);
        var border = Rgb(Border);
        var title = Rgb(Title);

        yield return (ImGuiCol.Text, text);
        yield return (ImGuiCol.TextDisabled, Rgb(Muted));
        yield return (ImGuiCol.WindowBg, Rgb(Bottom, Opacity));
        yield return (ImGuiCol.PopupBg, Rgb(Bottom, 0.98f));
        yield return (ImGuiCol.Border, border);
        yield return (ImGuiCol.TitleBg, title);
        yield return (ImGuiCol.TitleBgActive, title);
        yield return (ImGuiCol.TitleBgCollapsed, title);
        yield return (ImGuiCol.Button, button);
        yield return (ImGuiCol.ButtonHovered, Vector4.Lerp(button, highlight, 0.6f));
        yield return (ImGuiCol.ButtonActive, highlight);
        yield return (ImGuiCol.FrameBg, field);
        yield return (ImGuiCol.FrameBgHovered, Vector4.Lerp(field, highlight, 0.35f));
        yield return (ImGuiCol.FrameBgActive, Vector4.Lerp(field, highlight, 0.6f));
        yield return (ImGuiCol.CheckMark, accent);
        yield return (ImGuiCol.Header, highlight);
        yield return (ImGuiCol.HeaderHovered, Vector4.Lerp(highlight, button, 0.4f));
        yield return (ImGuiCol.HeaderActive, highlight);
        yield return (ImGuiCol.Separator, border with { W = 0.6f });
        yield return (ImGuiCol.SeparatorHovered, accent);
        yield return (ImGuiCol.SeparatorActive, accent);
        yield return (ImGuiCol.ResizeGrip, border with { W = 0.4f });
        yield return (ImGuiCol.ResizeGripHovered, accent with { W = 0.7f });
        yield return (ImGuiCol.ResizeGripActive, accent);
        yield return (ImGuiCol.ScrollbarBg, field with { W = 0.4f });
        yield return (ImGuiCol.ScrollbarGrab, border with { W = 0.8f });
        yield return (ImGuiCol.ScrollbarGrabHovered, accent with { W = 0.8f });
        yield return (ImGuiCol.ScrollbarGrabActive, accent);
        yield return (ImGuiCol.TableHeaderBg, title);
        yield return (ImGuiCol.TableBorderStrong, border with { W = 0.6f });
        yield return (ImGuiCol.TableBorderLight, border with { W = 0.35f });
        yield return (ImGuiCol.TableRowBg, Vector4.Zero);
        yield return (ImGuiCol.TableRowBgAlt, field with { W = 0.25f });
        yield return (ImGuiCol.PlotHistogram, highlight);
        yield return (ImGuiCol.TextSelectedBg, highlight with { W = 0.8f });
        yield return (ImGuiCol.NavHighlight, accent);
    }

    public static Vector4 Rgb(uint rgb, float alpha = 1) =>
        new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
}

public static class Themes
{
    /// <summary>Saved when the user keeps their own Dalamud style.</summary>
    public const string DalamudId = "dalamud";

    // The first eight follow the game's own themes. Backgrounds were measured from the official UI guide's screenshots;
    // text is slightly stronger than in game, because plugin windows use a thinner font.
    public static readonly IReadOnlyList<Theme> All =
    [
        new("dark", "Dark", 0x343434, 0x2C2C2C, 0x3C3C3C, 0x8C7A4E, 0xE0DCC8, 0xA8A492, 0xC8B47C, 0x4A4A4A, 0x1F1F1F, 0x5A4A30),
        new("light", "Light", 0xF7DDBB, 0xF6D8B2, 0xF1CBA0, 0xA0764E, 0x5C3A22, 0x7C5638, 0x8B3A1E, 0xE9C397, 0xFBE8CF, 0xF9CF80),
        new("classic", "Classic FF", 0x22009C, 0x22009C, 0x2D10B0, 0xD8D8E8, 0xF0ECFF, 0xB0AEE4, 0xA8C0EE, 0x3A1CC0, 0x16006C, 0x5150C7),
        new("clear-blue", "Clear Blue", 0x1A2C58, 0x234785, 0x1A2C58, 0x5A8AD0, 0xECEBDC, 0xACBCDA, 0xC8B98F, 0x2C5190, 0x14244A, 0x5A5460, 0.92f),
        new("clear-white", "Clear White", 0xB9BABE, 0xCCCBD0, 0xD8D8DC, 0x8E8E96, 0x4E3328, 0x584440, 0x7A3D22, 0xDDDDE2, 0xE6E6EA, 0xDCB58C, 0.92f),
        new("clear-green", "Clear Green", 0x1F4A14, 0x3A721E, 0x1C4212, 0x7FB050, 0xF4F6DC, 0xDAE8C0, 0xD2C884, 0x2B5C18, 0x173A0E, 0x66662A, 0.92f),
        new("clear-grey", "Clear Grey", 0x3B4044, 0x4A4B50, 0x2F3438, 0x8A8E94, 0xECE7D8, 0xC6C6C2, 0xC9B584, 0x5A5E64, 0x282C30, 0x6B5A48, 0.92f),
        new("clear-pink", "Clear Pink", 0xE8ABD6, 0xEBACD9, 0xF4C1E6, 0xB8609A, 0x5A2430, 0x74384E, 0x862A3C, 0xF6C8EA, 0xF9DCF2, 0xF2C48C, 0.92f),
        new("glitter", "Glitter", 0x34114F, 0x701C62, 0x4B1A78, 0xFFB3EC, 0xFFF0FB, 0xE3BCE6, 0xFFD98A, 0x8C2C84, 0x2A0D42, 0xA23F90, 0.96f, true),
    ];

    /// <summary>Null means the user's own Dalamud style, which is also used for unknown IDs.</summary>
    public static Theme? Find(string? id) => All.FirstOrDefault(t => t.Id == id);
}

/// <summary>One speck of glitter. Position is 0 to 1 across the window.</summary>
public readonly record struct Sparkle(Vector2 Position, float Size, float Brightness, uint Color, bool IsStar);

public static class Glitter
{
    private static readonly uint[] Palette = [0xFFFFFF, 0xFFE3A0, 0xFFB8EE, 0xD9C2FF, 0xB5F1FF];

    /// <summary>
    /// Each speck fades in and out on its own cycle and reappears elsewhere. Worked out from the time alone, so there
    /// is nothing to keep between frames.
    /// </summary>
    public static Sparkle At(int index, double time)
    {
        var isStar = index % 4 == 0;
        var period = 1.8 + (2.6 * Random(index, 0, 1));
        var progress = (time / period) + Random(index, 0, 2);
        var cycle = (int)Math.Floor(progress);
        var life = (float)(progress - cycle);

        var position = new Vector2(Random(index, cycle, 3), Random(index, cycle, 4));
        if (!isStar)
            position.Y = Math.Min(1, position.Y + (0.05f * life)); // Loose glitter drifts down.

        var fade = MathF.Sin(MathF.PI * life);
        var size = isStar ? 5 + (9 * Random(index, cycle, 5)) : 1f + (1.4f * Random(index, cycle, 5));
        return new Sparkle(position, size, fade * fade, Palette[(int)(Random(index, cycle, 6) * Palette.Length)], isStar);
    }

    /// <summary>A repeatable number from 0 up to, not including, 1.</summary>
    private static float Random(int a, int b, int c)
    {
        unchecked
        {
            var h = ((uint)a * 0x9E3779B1u) ^ ((uint)b * 0x85EBCA77u) ^ ((uint)c * 0xC2B2AE3Du);
            h = (h ^ (h >> 15)) * 0x2C1B3C6Du;
            h = (h ^ (h >> 12)) * 0x297A2D39u;
            h ^= h >> 15;
            return (h >> 8) / 16777216f;
        }
    }
}
