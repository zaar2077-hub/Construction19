using Construction.Infrastructure;
namespace Construction.Desktop;

internal static class Program
{
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Construction19");

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            Directory.CreateDirectory(Folder);
            var store = new SqliteStore(Path.Combine(Folder, "construction.db"));
            using var window = new MainWindow();
            var presenter = new Presenter(window, store, new CatalogService(store),
                new PeopleService(store, TimeProvider.System), new Warehouse(store, new FifoAllocator()));
            window.Connect(presenter);
            System.Windows.Forms.Application.Run(window);
        }
        catch (Exception ex) { Error(ex); }
    }

    public static void Error(Exception ex)
    {
        var message = ex.Message;
        if (ex is not ArgumentException and not InvalidOperationException)
        {
            try { File.AppendAllText(Path.Combine(Folder, "errors.log"), $"{DateTime.Now} {ex}\n"); }
            catch (Exception logError) { System.Diagnostics.Debug.WriteLine(logError); }
            message = ex.GetBaseException().Message;
        }
        MessageBox.Show(message, "Строительная организация", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }
}
