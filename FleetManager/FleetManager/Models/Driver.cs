using System.ComponentModel.DataAnnotations;

namespace FleetManager.Models;

public class Driver
{
    public int Id { get; set; }

    [Display(Name = "Автопарк")]
    public int FleetId { get; set; }
    public Fleet? Fleet { get; set; }

    [Required(ErrorMessage = "Вкажіть ПІБ")]
    [StringLength(100, ErrorMessage = "ПІБ має містити не більше 100 символів")]
    [Display(Name = "ПІБ")]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Вкажіть номер посвідчення")]
    [StringLength(20, ErrorMessage = "Номер посвідчення надто довгий")]
    [Display(Name = "Номер посвідчення")]
    public string LicenseNumber { get; set; } = "";

    [Display(Name = "Категорія")]
    public LicenseCategory LicenseCategory { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Посвідчення дійсне до")]
    public DateOnly LicenseExpiry { get; set; }

    public int? VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }
}