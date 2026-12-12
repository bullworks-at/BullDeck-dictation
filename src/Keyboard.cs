using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Dictation;

/// <summary>
/// Drückt Win+H über SendInput. Das öffnet bzw. schließt das Diktieren von Windows
/// (Windows 11: „Spracheingabe“, Windows 10: „Diktat“). Der Text landet dort, wo gerade der Cursor steht.
/// </summary>
public sealed class Keyboard : IKeyboard
{
    const ushort VK_LWIN = 0x5B, VK_H = 0x48;
    const uint INPUT_KEYBOARD = 1, KEYEVENTF_EXTENDEDKEY = 0x0001, KEYEVENTF_KEYUP = 0x0002;

    public void ToggleVoiceTyping()
    {
        var inputs = new[]
        {
            Key(VK_LWIN, KEYEVENTF_EXTENDEDKEY),
            Key(VK_H, 0),
            Key(VK_H, KEYEVENTF_KEYUP),
            Key(VK_LWIN, KEYEVENTF_EXTENDEDKEY | KEYEVENTF_KEYUP),
        };
        uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        if (sent != inputs.Length)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Win+H konnte nicht gesendet werden (läuft das Fenster im Vordergrund als Administrator?)");
    }

    static INPUT Key(ushort vk, uint flags) => new()
    {
        type = INPUT_KEYBOARD,
        u = new InputUnion { ki = new KEYBDINPUT { wVk = vk, dwFlags = flags } },
    };

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT { public uint type; public InputUnion u; }

    // Die Union muss so groß sein wie ihr größtes Mitglied (MOUSEINPUT), sonst lehnt SendInput ab
    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT mi;
        [FieldOffset(0)] public KEYBDINPUT ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
}
