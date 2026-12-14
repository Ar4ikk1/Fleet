using System.ComponentModel.DataAnnotations;

namespace FleetManager.Models;

public class Fleet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Вкажіть назву автопарку")]
    [StringLength(100, ErrorMessage = "Назва має містити не більше 100 символів")]
    [Display(Name = "Назва")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть місто")]
    [StringLength(60, ErrorMessage = "Назва міста має містити не більше 60 символів")]
    [Display(Name = "Місто")]
    public string City { get; set; } = "";

    [Range(Rules.MinFleetCapacity, Rules.MaxFleetCapacity, ErrorMessage = "Місткість має бути від 1 до 500")]
    [Display(Name = "Максимум авто")]
    public int MaxVehicles { get; set; }

    public List<Vehicle> Vehicles { get; set; } = [];
    public List<Driver> Drivers { get; set; } = [];
}

public record FleetStatistics(
    int TotalVehicles,
    int ActiveVehicles,
    int InMaintenanceVehicles,
    int VehiclesNeedingService,
    double AverageMileage,
    int FreeSlots,
    int DriversWithoutVehicle);