namespace VPR
{
    internal static class Program
    {
<<<<<<< Updated upstream
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();
            Application.Run(new Form1());

        }
=======
        ApplicationConfiguration.Initialize();
        
        // Здесь мы создаем "мок", но потом Юра заменит его на SQLite
        Vpr.Core.Contracts.ITaskRepository repository = new Vpr.Core.Mocks.MockTaskRepository();
        
        // Передаем репозиторий в главную форму
        Application.Run(new MainForm(repository));
>>>>>>> Stashed changes
    }
}