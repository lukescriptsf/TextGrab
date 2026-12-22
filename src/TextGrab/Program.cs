namespace TextGrab;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, "TextGrab.SingleInstance", out bool isNew);
        if (!isNew)
        {
            MessageBox.Show("TextGrab läuft bereits (siehe Infobereich der Taskleiste).", "TextGrab",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new TrayApp());
    }
}
