using System;
using System.Collections.Generic;
using System.Text;

namespace CarVault.Models
{
    public class Vehicle
    {
        public int Id { get; set; }
        public string Make { get; set; } = "";
        public string Model { get; set; } = "";
        public int Year { get; set; }
        public string Engine { get; set; } = "";
        public string Vin { get; set; } = "";
        public string LicensePlate { get; set; } = "";
        public int CurrentMileage { get; set; }

        public string DisplayName => $"{Make} {Model} ({LicensePlate})";
    }
}
