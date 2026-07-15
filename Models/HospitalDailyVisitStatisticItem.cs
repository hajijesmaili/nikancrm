using System.ComponentModel.DataAnnotations;

namespace NikanCRM.Models;

public class HospitalDailyVisitStatisticItem
{
    public int Id { get; set; }
    [Required] public int HospitalDailyVisitStatisticId { get; set; }
    public HospitalDailyVisitStatistic? Statistic { get; set; }
    [Required] public int HospitalDepartmentId { get; set; }
    public HospitalDepartment? HospitalDepartment { get; set; }
    [Range(0, 10000)] public int VisitedPatientCount { get; set; }
}
