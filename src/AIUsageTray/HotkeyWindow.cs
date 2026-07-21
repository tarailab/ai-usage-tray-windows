using System.Runtime.InteropServices;

namespace AIUsageTray;

internal sealed class HotkeyWindow : NativeWindow, IDisposable
{
    private const int ClaudeId = 0xC10D, CodexId = 0xC10E, WmHotkey = 0x0312;
    private const uint ModAlt = 0x0001, ModControl = 0x0002;
    [DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    internal event Action? ClaudePressed;
    internal event Action? CodexPressed;
    internal bool ClaudeRegistered { get; }
    internal bool CodexRegistered { get; }

    internal HotkeyWindow()
    {
        CreateHandle(new CreateParams());
        ClaudeRegistered = RegisterHotKey(Handle, ClaudeId, ModControl | ModAlt, (uint)Keys.C);
        CodexRegistered = RegisterHotKey(Handle, CodexId, ModControl | ModAlt, (uint)Keys.O);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && m.WParam.ToInt32() == ClaudeId) ClaudePressed?.Invoke();
        if (m.Msg == WmHotkey && m.WParam.ToInt32() == CodexId) CodexPressed?.Invoke();
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        if (ClaudeRegistered) UnregisterHotKey(Handle, ClaudeId);
        if (CodexRegistered) UnregisterHotKey(Handle, CodexId);
        DestroyHandle();
    }
}
