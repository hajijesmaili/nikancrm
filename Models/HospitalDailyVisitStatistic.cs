using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class HospitalDailyVisitStatistic
{
    public int Id { get; set; }
    [Required] public int HospitalOptionId { get; set; }
    public SettingOption? HospitalOption { get; set; }
    [Required] public DateTime VisitDate { get; set; }
    public int? DoctorId { get; set; }
    public Doctor? Doctor { get; set; }
    [MaxLength(1000)] public string? Notes { get; set; }
    public int TotalVisitedPatients { get; set; }
    public int PrivateNursePatientCount { get; set; }
    public int CreatedByUserId { get; set; }
    public AppUser? CreatedByUser { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public int? UpdatedByUserId { get; set; }
    public AppUser? UpdatedByUser { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public int? DeletedByUserId { get; set; }
    public AppUser? DeletedByUser { get; set; }
    public DateTime? DeletedAt { get; set; }
    [MaxLength(500)] public string? DeleteReason { get; set; }
    public ICollection<HospitalDailyVisitStatisticItem> Items { get; set; } = new List<HospitalDailyVisitStatisticItem>();
}
