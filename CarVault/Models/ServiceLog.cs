using System;
using System.Collections.Generic;
using System.Text;

namespace CarVault.Models
{
    public class ServiceLog
    {
        public int Id { get; set; }
        public int VehicleId { get; set; }
        public DateTime ServiceDate { get; set; } = DateTime.Now;
        public int MileageAtService { get; set; }
        public string Title { get; set; } = "";
        public string WorkshopName { get; set; } = "";
        public string PartsReplaced { get; set; } = "";
        public decimal TotalCost { get; set; }
        public string Notes { get; set; } = "";
    }
}
