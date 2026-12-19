namespace YMH219Chatbot;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Beklenmeyen bir hata olsa bile uygulama çökmesin; kullanıcıya mesaj gösterilsin.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) =>
            MessageBox.Show($"Beklenmeyen bir hata oluştu:\n\n{e.Exception.Message}",
                "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
