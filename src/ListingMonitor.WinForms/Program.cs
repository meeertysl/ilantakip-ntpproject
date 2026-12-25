namespace ListingMonitor.WinForms;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        ListingMonitor.WinForms.Ui.UiLog.Install();
        ListingMonitor.WinForms.Ui.Theme.ApplySkin();

        try
        {
            AppBootstrapper.BuildAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Uygulama başlatılamadı:\n{ex.Message}",
                "İlan Takip Sistemi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        System.Windows.Forms.Application.Run(new MainForm());
    }
}
