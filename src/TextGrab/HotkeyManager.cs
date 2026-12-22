using System.Runtime.InteropServices;

namespace TextGrab;

/// <summary>Registriert globale Shortcuts über RegisterHotKey (kein Hook, kein Polling = ressourcenschonend).</summary>
public sealed class HotkeyManager : NativeWindow, IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const uint MOD_NOREPEAT = 0x4000;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private readonly Dictionary<int, HotkeyBinding> _registered = new();
    public event Action<HotkeyBinding>? HotkeyPressed;

    public HotkeyManager() => CreateHandle(new CreateParams());

    /// <summary>Registriert alle aktiven Bindings neu. Gibt Namen der fehlgeschlagenen zurück.</summary>
    public List<string> Apply(IEnumerable<HotkeyBinding> bindings)
    {
        UnregisterAll();
        var failed = new List<string>();
        int id = 1;
        foreach (var b in bindings)
        {
            if (!b.Enabled || b.Key == Keys.None) continue;
            if (RegisterHotKey(Handle, id, b.Modifiers | MOD_NOREPEAT, (uint)b.Key))
                _registered[id++] = b;
            else
                failed.Add($"{b.Name} ({b})");
        }
        return failed;
    }

    private void UnregisterAll()
    {
        foreach (var id in _registered.Keys) UnregisterHotKey(Handle, id);
        _registered.Clear();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && _registered.TryGetValue((int)m.WParam, out var b))
            HotkeyPressed?.Invoke(b);
        base.WndProc(ref m);
    }

    public void Dispose()
    {
        UnregisterAll();
        DestroyHandle();
    }
}
