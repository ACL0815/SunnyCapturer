using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;

namespace KairosCapture.Capture;

internal readonly record struct ReturnKey(ushort VirtualKey, bool Extended = false);
internal readonly record struct ReturnKeyEvent(ReturnKey Key, bool Up);

internal sealed class ReturnChord
{
    internal static ReturnChord Disabled { get; } = new([], default, "");
    internal static ReturnChord Default { get; } = new([new(0xA4)], new(0x09), "LeftAlt+Tab");
    private readonly ImmutableArray<ReturnKey> _modifiers;
    private readonly ReturnKey _key;
    private readonly string _text;
    internal bool IsDisabled => _text.Length == 0;

    private ReturnChord(ImmutableArray<ReturnKey> modifiers, ReturnKey key, string text)
    { _modifiers = modifiers; _key = key; _text = text; }

    internal ReturnKeyEvent[] CreateBatch()
    {
        if (IsDisabled) return [];
        return _modifiers.Select(key => new ReturnKeyEvent(key, false))
            .Append(new(_key, false)).Append(new(_key, true))
            .Concat(_modifiers.Reverse().Select(key => new ReturnKeyEvent(key, true))).ToArray();
    }

    internal static bool TryParse(string? text, out ReturnChord chord)
    {
        chord = Disabled;
        if (text == null) return false;
        if (string.IsNullOrWhiteSpace(text)) return true;
        string[] parts = text.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = new SortedDictionary<int, (ReturnKey Key, string Name)>();
        foreach (string part in parts[..^1])
        {
            (int family, int vk, bool extended, string name) = part.ToUpperInvariant() switch
            {
                "CTRL" or "CONTROL" or "STRG" or "LEFTCTRL" or "LEFTCONTROL" or "LCTRL" or "LSTRG" => (0, 0xA2, false, "LeftCtrl"),
                "RIGHTCTRL" or "RIGHTCONTROL" or "RCTRL" or "RSTRG" => (0, 0xA3, true, "RightCtrl"),
                "ALT" or "LEFTALT" or "LALT" => (1, 0xA4, false, "LeftAlt"),
                "RIGHTALT" or "RALT" or "ALTGR" => (1, 0xA5, true, "RightAlt"),
                "SHIFT" or "UMSCHALT" or "LEFTSHIFT" or "LSHIFT" => (2, 0xA0, false, "LeftShift"),
                "RIGHTSHIFT" or "RSHIFT" => (2, 0xA1, false, "RightShift"),
                "WIN" or "WINDOWS" or "LEFTWIN" or "LWIN" => (3, 0x5B, true, "LeftWin"),
                "RIGHTWIN" or "RWIN" => (3, 0x5C, true, "RightWin"),
                _ => (-1, 0, false, "")
            };
            if (family < 0 || !modifiers.TryAdd(family, (new((ushort)vk, extended), name))) return false;
        }
        bool hasShortcutModifier = modifiers.Values.Any(value => value.Key.VirtualKey is 0xA2 or 0xA3 or 0xA4 or 0x5B or 0x5C);
        if (!hasShortcutModifier || !TryKey(parts[^1], out ReturnKey key, out string keyName)) return false;
        chord = new(modifiers.Values.Select(value => value.Key).ToImmutableArray(), key,
            string.Join('+', modifiers.Values.Select(value => value.Name).Append(keyName)));
        return true;
    }

    private static bool TryKey(string text, out ReturnKey key, out string name)
    {
        name = text.ToUpperInvariant();
        key = default;
        if (name.Length == 1 && char.IsAsciiLetterOrDigit(name[0])) key = new(name[0]);
        else if (name.StartsWith('F') && int.TryParse(name.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture, out int f) &&
            f is >= 1 and <= 24 && name == "F" + f.ToString(CultureInfo.InvariantCulture)) key = new((ushort)(0x70 + f - 1));
        else
        {
            (int vk, bool extended, string canonical) = name switch
            {
                "TAB" => (0x09, false, "Tab"), "ENTER" or "RETURN" => (0x0D, false, "Enter"),
                "ESC" or "ESCAPE" => (0x1B, false, "Escape"), "SPACE" or "LEERTASTE" => (0x20, false, "Space"),
                "BACK" or "BACKSPACE" => (0x08, false, "Backspace"),
                "DELETE" or "DEL" or "ENTF" => (0x2E, true, "Delete"), "INSERT" or "INS" or "EINFG" => (0x2D, true, "Insert"),
                "HOME" or "POS1" => (0x24, true, "Home"), "END" or "ENDE" => (0x23, true, "End"),
                "PAGEUP" => (0x21, true, "PageUp"), "PAGEDOWN" => (0x22, true, "PageDown"),
                "LEFT" => (0x25, true, "Left"), "UP" => (0x26, true, "Up"),
                "RIGHT" => (0x27, true, "Right"), "DOWN" => (0x28, true, "Down"), _ => (0, false, "")
            };
            if (vk == 0) return false;
            key = new((ushort)vk, extended); name = canonical;
        }
        return true;
    }

    public override string ToString() => _text;
}

internal sealed record ReturnDelivery(uint? Accepted, int Expected, bool SenderFailed, bool CleanupSucceeded);

internal static class ReturnInputSender
{
    internal static ReturnDelivery Send(ReturnChord chord, Func<ReturnKeyEvent[], uint> rawSend)
    {
        ReturnKeyEvent[] batch = chord.CreateBatch();
        if (batch.Length == 0) return new(0, 0, false, true);
        uint? accepted = null;
        bool failed = false, cleanup = true;
        try { accepted = rawSend(batch); }
        catch (Exception) { failed = true; }
        finally
        {
            if (failed || accepted != batch.Length)
            {
                var pressed = new List<ReturnKey>();
                int count = accepted is { } prefix && prefix <= batch.Length ? (int)prefix : batch.Length;
                foreach (ReturnKeyEvent item in batch.Take(count))
                {
                    if (!item.Up) pressed.Add(item.Key);
                    else if (!failed && accepted <= batch.Length) pressed.Remove(item.Key);
                }
                foreach (ReturnKey key in pressed.Distinct().Reverse())
                {
                    bool released = false;
                    for (int attempt = 0; attempt < 2 && !released; attempt++)
                    {
                        try { released = rawSend([new(key, true)]) == 1; }
                        catch (Exception) { }
                    }
                    cleanup &= released;
                }
            }
        }
        return new(accepted, batch.Length, failed, cleanup);
    }
}
