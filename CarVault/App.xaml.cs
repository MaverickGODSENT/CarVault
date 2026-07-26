using CarVault.Data;
using System.Windows;

namespace CarVault
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

          
            Database.InitializeDatabase();
        }
    }

}
