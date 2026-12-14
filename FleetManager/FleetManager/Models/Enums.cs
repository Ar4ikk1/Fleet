using System.ComponentModel.DataAnnotations;

namespace FleetManager.Models;

public enum VehicleStatus
{
    [Display(Name = "Активне")] Active,
    [Display(Name = "На обслуговуванні")] InMaintenance,
    [Display(Name = "Списане")] Decommissioned
}

public enum LicenseCategory
{
    B,
    C,
    D
}