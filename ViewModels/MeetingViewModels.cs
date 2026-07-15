using System.ComponentModel.DataAnnotations;
using NikanCRM.Models;

namespace NikanCRM.ViewModels;

public class MeetingEditViewModel
{
    public int Id { get; set; }
    [Required(ErrorMessage="عنوان جلسه الزامی است"), Display(Name="عنوان جلسه")]
    public string Title { get; set; } = string.Empty;
    [Display(Name="زمان شروع")] public DateTime StartAt { get; set; }
    [Display(Name="زمان پایان (اختیاری)")] public DateTime? EndAt { get; set; }
    [Display(Name="نوع جلسه")] public string MeetingType { get; set; } = "حضوری";
    [Display(Name="اهمیت")] public string Priority { get; set; } = "عادی";
    [Display(Name="مکان")] public string? Location { get; set; }
    [Display(Name="لینک جلسه آنلاین")] public string? OnlineLink { get; set; }
    [Display(Name="توضیحات")] public string? Description { get; set; }
    public List<int> ParticipantUserIds { get; set; } = new();
    public List<AppUser> AvailableUsers { get; set; } = new();
    public bool DayBeforeInApp { get; set; } = true;
    public bool DayBeforeSms { get; set; } = true;
    public bool HourBeforeInApp { get; set; } = true;
    public bool HourBeforeSms { get; set; } = true;
}

public class MeetingListViewModel
{
    public List<Meeting> Meetings { get; set; } = new();
    public string Filter { get; set; } = "upcoming";
    public int UpcomingCount { get; set; }
    public int TodayCount { get; set; }
}
