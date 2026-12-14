using System.ComponentModel.DataAnnotations;

namespace FleetManager.Models;

public class Vehicle
{
    public int Id { get; set; }

    [Display(Name = "Автопарк")]
    public int FleetId { get; set; }
    public Fleet? Fleet { get; set; }

    [Required(ErrorMessage = "Вкажіть марку")]
    [StringLength(50, ErrorMessage = "Марка має містити не більше 50 символів")]
    [Display(Name = "Марка")]
    public string Brand { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть модель")]
    [StringLength(50, ErrorMessage = "Модель має містити не більше 50 символів")]
    [Display(Name = "Модель")]
    public string Model { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть номерний знак")]
    [StringLength(10, ErrorMessage = "Номерний знак надто довгий")]
    [Display(Name = "Номерний знак")]
    public string PlateNumber { get; set; } = "";

    [Range(Rules.MinVehicleYear, 2100, ErrorMessage = "Некоректний рік випуску")]
    [Display(Name = "Рік випуску")]
    public int Year { get; set; }

    [Display(Name = "Категорія")]
    public LicenseCategory Category { get; set; }

    [Range(0, Rules.MaxMileage, ErrorMessage = "Пробіг має бути від 0 до 5 000 000 км")]
    [Display(Name = "Пробіг, км")]
    public int Mileage { get; set; }

    [Range(0, Rules.MaxMileage, ErrorMessage = "Пробіг на момент ТО має бути від 0 до 5 000 000 км")]
    [Display(Name = "Пробіг на останнє ТО, км")]
    public int LastServiceMileage { get; set; }

    [Display(Name = "Статус")]
    public VehicleStatus Status { get; set; } = VehicleStatus.Active;

    public List<MaintenanceRecord> MaintenanceRecords { get; set; } = [];

    public bool NeedsService =>
        Status != VehicleStatus.Decommissioned &&
        Mileage - LastServiceMileage >= Rules.ServiceIntervalKm;
}