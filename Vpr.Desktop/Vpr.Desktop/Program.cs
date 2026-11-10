namespace VPR
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            
            // Создаем "мок", потом Юра заменит его на SQLite
            Vpr.Core.Contracts.ITaskRepository repository = new Vpr.Core.Mocks.MockTaskRepository();
            
            // Передаем репозиторий в главную форму
            Application.Run(new MainForm(repository));
        }
    }
}