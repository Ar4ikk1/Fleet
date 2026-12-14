using System.ComponentModel.DataAnnotations;

namespace FleetManager.Models;

public class MaintenanceRecord
{
    public int Id { get; set; }

    public int VehicleId { get; set; }
    public Vehicle? Vehicle { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Дата ТО")]
    public DateOnly ScheduledDate { get; set; }

    [Required(ErrorMessage = "Опишіть роботи")]
    [StringLength(300, ErrorMessage = "Опис має містити не більше 300 символів")]
    [Display(Name = "Опис робіт")]
    public string Description { get; set; } = "";

    [Range(0, 1_000_000, ErrorMessage = "Вартість має бути від 0 до 1 000 000")]
    [Display(Name = "Вартість")]
    public decimal Cost { get; set; }

    [Display(Name = "Пробіг на момент ТО")]
    public int? MileageAtService { get; set; }

    [Display(Name = "Завершено")]
    public bool IsCompleted { get; set; }
}