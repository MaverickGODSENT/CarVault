using CarVault.Data;
using CarVault.Models;
using System.Windows;

namespace CarVault
{
    /// <summary>
    /// Interaction logic for AddVehicleDialog.xaml
    /// </summary>
    public partial class AddVehicleDialog : Window
    {
        public AddVehicleDialog()
        {
            InitializeComponent();
        }

        private void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtMake.Text) || string.IsNullOrWhiteSpace(txtModel.Text))
            {
                MessageBox.Show("Моля, въведете поне марка и модел на автомобила!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int.TryParse(txtYear.Text, out int year);
            int.TryParse(txtMileage.Text, out int mileage);

            var vehicle = new Vehicle
            {
                Make = txtMake.Text.Trim(),
                Model = txtModel.Text.Trim(),
                Year = year == 0 ? 2000 : year,
                Engine = txtEngine.Text.Trim(),
                LicensePlate = txtPlate.Text.Trim(),
                Vin = txtVin.Text.Trim(),
                CurrentMileage = mileage
            };

            Database.SaveVehicle(vehicle);
            DialogResult = true; // Затваря диалога и сигнализира успех
        }
    }
}

