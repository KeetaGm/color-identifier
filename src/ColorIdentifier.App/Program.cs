namespace ColorIdentifier.App;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, @"Local\ColorIdentifier.SingleInstance", out var isFirst);
        if (!isFirst) return;

        ApplicationConfiguration.Initialize();
        // A background tray app has no window to show errors in; never fail silently.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show(AppText.Current.UnexpectedError(e.Exception.Message), AppText.Current.AppTitle,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        Application.Run(new TrayApp());
    }
}
