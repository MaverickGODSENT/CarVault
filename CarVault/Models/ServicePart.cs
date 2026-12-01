using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CarVault.Models
{
    public class ServicePart : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private string _measure = "бр.";
        private decimal _quantity = 1;
        private decimal _unitPrice = 0;

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public string Measure
        {
            get => _measure;
            set { _measure = value; OnPropertyChanged(); }
        }

        public decimal Quantity
        {
            get => _quantity;
            set { _quantity = value; OnPropertyChanged(); OnPropertyChanged(nameof(Total)); }
        }

        public decimal UnitPrice
        {
            get => _unitPrice;
            set { _unitPrice = value; OnPropertyChanged(); OnPropertyChanged(nameof(Total)); }
        }

        public decimal Total => Math.Round(Quantity * UnitPrice, 2);

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));
    }
}