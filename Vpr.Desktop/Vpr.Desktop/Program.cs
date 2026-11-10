using Vpr.Core.Contracts;
using Vpr.Core.Mocks;

namespace Vpr.Desktop; // Делаем такое же пространство имен, как у MainForm

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        
        // Пока используем мок
        ITaskRepository repository = new MockTaskRepository();
        
        // Запускаем MainForm
        Application.Run(new MainForm(repository));
    }
}