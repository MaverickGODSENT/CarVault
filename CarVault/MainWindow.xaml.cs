using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using CarVault.Data;
using CarVault.Models;

namespace CarVault
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private Vehicle? _selectedVehicle;

        public MainWindow()
        {
            InitializeComponent();
            LoadVehicles();
        }

        private void LoadVehicles()
        {
            var vehicles = Database.GetAllVehicles();
            lstVehicles.ItemsSource = vehicles;

            if (vehicles.Count > 0 && lstVehicles.SelectedIndex == -1)
            {
                lstVehicles.SelectedIndex = 0;
            }
            else if (vehicles.Count == 0)
            {
                ClearVehicleSelection();
            }
        }

        private void lstVehicles_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstVehicles.SelectedItem is Vehicle vehicle)
            {
                _selectedVehicle = vehicle;

                lblSelectedVehicleTitle.Text = $"🚘 {vehicle.Make} {vehicle.Model} ({vehicle.Year} г.) — Рег. №: {vehicle.LicensePlate}";
                lblSelectedVehicleVin.Text = $"VIN: {(string.IsNullOrWhiteSpace(vehicle.Vin) ? "Няма въведен" : vehicle.Vin)} | Двигател: {vehicle.Engine} | Текущ пробег: {vehicle.CurrentMileage:N0} км";

                LoadServiceLogs(vehicle.Id);

                txtMileage.Text = vehicle.CurrentMileage.ToString();
            }
            else
            {
                ClearVehicleSelection();
            }
        }

        private void ClearVehicleSelection()
        {
            _selectedVehicle = null;
            lblSelectedVehicleTitle.Text = "Изберете автомобил от гаража вляво";
            lblSelectedVehicleVin.Text = "VIN: --- | Двигател: ---";
            gridLogs.ItemsSource = null;
        }

        private void btnAddVehicle_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AddVehicleDialog { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                LoadVehicles();
                lstVehicles.SelectedIndex = lstVehicles.Items.Count - 1;
            }
        }

        private void btnDeleteVehicle_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedVehicle == null)
            {
                MessageBox.Show("Моля, първо изберете автомобил от списъка вляво!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show(
                $"Сигурни ли сте, че искате да изтриете {_selectedVehicle.Make} {_selectedVehicle.Model} ({_selectedVehicle.LicensePlate})?\n\nВНИМАНИЕ: Цялата сервизна история за тази кола също ще бъде изтрита завинаги!",
                "Потвърждение за изтриване",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Database.DeleteVehicle(_selectedVehicle.Id);
                LoadVehicles();
            }
        }

        private void LoadServiceLogs(int vehicleId)
        {
            var logs = Database.GetLogsForVehicle(vehicleId);
            gridLogs.ItemsSource = logs;
        }

        private void btnAddLog_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedVehicle == null)
            {
                MessageBox.Show("Моля, първо изберете автомобил от гаража вляво!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtTitle.Text))
            {
                MessageBox.Show("Моля, въведете заглавие на ремонта (напр. 'Смяна на масло')!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int.TryParse(txtMileage.Text, out int mileage);
            decimal.TryParse(txtCost.Text.Replace(".", ","), out decimal cost);

            var log = new ServiceLog
            {
                VehicleId = _selectedVehicle.Id,
                ServiceDate = DateTime.Now,
                MileageAtService = mileage == 0 ? _selectedVehicle.CurrentMileage : mileage,
                Title = txtTitle.Text.Trim(),
                WorkshopName = txtWorkshop.Text.Trim(),
                PartsReplaced = txtParts.Text.Trim(),
                TotalCost = cost
            };

            Database.SaveServiceLog(log);

            txtTitle.Clear();
            txtWorkshop.Clear();
            txtCost.Clear();
            txtParts.Clear();

            int currentIndex = lstVehicles.SelectedIndex;
            LoadVehicles();
            lstVehicles.SelectedIndex = currentIndex;
        }

        private void btnExportPdf_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedVehicle == null)
            {
                MessageBox.Show("Моля, първо изберете автомобил, чиято сервизна книжка искате да експортирате!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show($"Генерирането на PDF сервизна книжка за {_selectedVehicle.Make} {_selectedVehicle.Model} ще бъде добавено в следващата стъпка!", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}