using CarVault.Data;
using CarVault.Models;
using QuestPDF.Fluent;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace CarVault
{
    public partial class MainWindow : Window
    {
        private Vehicle? _selectedVehicle;
        private ObservableCollection<ServicePart> _parts = new();

        public MainWindow()
        {
            InitializeComponent();

            dgParts.ItemsSource = _parts;
            _parts.CollectionChanged += (s, e) => RecalculateTotal();

            LoadVehicles();
        }

        private void dgParts_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(RecalculateTotal), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void RecalculateTotal()
        {
            decimal total = _parts.Sum(p => p.Total);
            txtTotalCost.Text = $"{total:0.00} EUR";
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

            dgParts.CommitEdit(DataGridEditingUnit.Cell, true);
            dgParts.CommitEdit(DataGridEditingUnit.Row, true);

            var validParts = _parts
                .Where(p => !string.IsNullOrWhiteSpace(p.Name) || p.UnitPrice > 0)
                .ToList();

            int.TryParse(txtMileage.Text, out int mileage);
            decimal totalCost = validParts.Sum(p => p.Total);

            string formattedParts = validParts.Count > 0
                ? string.Join(", ", validParts.Select(p => $"{p.Name.Trim()} ({p.Quantity:0.##} {p.Measure} x {p.UnitPrice:0.00}€)"))
                : "Няма описани части";

            var log = new ServiceLog
            {
                VehicleId = _selectedVehicle.Id,
                ServiceDate = DateTime.Now,
                MileageAtService = mileage == 0 ? _selectedVehicle.CurrentMileage : mileage,
                Title = txtTitle.Text.Trim(),
                WorkshopName = txtWorkshop.Text.Trim(),
                PartsReplaced = formattedParts,
                TotalCost = totalCost,
                Parts = validParts
            };

            Database.SaveServiceLog(log);

            txtTitle.Clear();
            txtWorkshop.Clear();
            _parts.Clear();
            RecalculateTotal();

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

            try
            {
                QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

                var logs = Database.GetLogsForVehicle(_selectedVehicle.Id);

                string exportFolder = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ServiceBooks");
                System.IO.Directory.CreateDirectory(exportFolder);

                string cleanPlate = string.IsNullOrWhiteSpace(_selectedVehicle.LicensePlate) ? "NoPlate" : _selectedVehicle.LicensePlate.Replace(" ", "");
                string fileName = $"{_selectedVehicle.Make}_{_selectedVehicle.Model}_{cleanPlate}_ServiceBook.pdf";
                string filePath = System.IO.Path.Combine(exportFolder, fileName);

                var document = new CarVault.Helpers.ServiceBookDocument(_selectedVehicle, logs);
                document.GeneratePdf(filePath);

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = filePath,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Възникна грешка при генерирането на PDF документа:\n\n{ex.Message}", "Грешка при експорт", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}