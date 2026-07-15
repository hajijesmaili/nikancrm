using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NikanCRM.Data;
using NikanCRM.Models;
using NikanCRM.Services;
using NikanCRM.ViewModels;

namespace NikanCRM.Controllers;

[Authorize]
public class MeetingsController : Controller
{
    private readonly AppDbContext _context;
    private readonly ISmsService _sms;
    private readonly ISystemClock _clock;
    public MeetingsController(AppDbContext context, ISmsService sms, ISystemClock clock)
    {
        _context = context;
        _sms = sms;
        _clock = clock;
    }

    private DateTime TehranNow => _clock.TehranNow.DateTime;

    public async Task<IActionResult> Index(string filter="upcoming")
    {
        var uid=CurrentUserId(); var now=TehranNow;
        var q=_context.Meetings.AsNoTracking().Include(x=>x.Participants).ThenInclude(x=>x.User)
            .Where(x=>!x.IsDeleted && (User.IsInRole(AppRole.Admin)||User.IsInRole(AppRole.TreatmentManager)||x.CreatedByUserId==uid||x.Participants.Any(p=>p.UserId==uid)));
        q=filter switch { "today"=>q.Where(x=>x.StartAt.Date==TehranNow.Date), "past"=>q.Where(x=>x.StartAt<now), "cancelled"=>q.Where(x=>x.IsCancelled), _=>q.Where(x=>x.StartAt>=now&&!x.IsCancelled) };
        var vm=new MeetingListViewModel { Filter=filter, Meetings=await q.OrderBy(x=>x.StartAt).Take(100).ToListAsync(), UpcomingCount=await q.CountAsync(), TodayCount=await _context.Meetings.CountAsync(x=>!x.IsDeleted&&!x.IsCancelled&&x.StartAt.Date==TehranNow.Date&&(x.CreatedByUserId==uid||x.Participants.Any(p=>p.UserId==uid))) };
        return View(vm);
    }

    public async Task<IActionResult> Create()
    {
        var start=TehranNow.AddHours(1); start=new DateTime(start.Year,start.Month,start.Day,start.Hour,0,0);
        return View(await FillUsers(new MeetingEditViewModel{StartAt=start,EndAt=null,ParticipantUserIds=new(){CurrentUserId()}}));
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MeetingEditViewModel vm)
    {
        Validate(vm); if(!ModelState.IsValid) return View(await FillUsers(vm));
        var meeting=new Meeting{Title=vm.Title.Trim(),StartAt=vm.StartAt,EndAt=vm.EndAt,MeetingType=vm.MeetingType,Priority=vm.Priority,Location=vm.Location,OnlineLink=vm.OnlineLink,Description=vm.Description,CreatedByUserId=CurrentUserId(),CreatedAt=TehranNow};
        ApplyParticipantsAndReminders(meeting,vm);
        _context.Meetings.Add(meeting); await _context.SaveChangesAsync(); TempData["Success"]="جلسه و یادآوری‌های آن ثبت شد."; return RedirectToAction(nameof(Details),new{id=meeting.Id});
    }

    public async Task<IActionResult> Details(int id)
    {
        var meeting=await _context.Meetings.Include(x=>x.CreatedByUser).Include(x=>x.Participants).ThenInclude(x=>x.User).Include(x=>x.Reminders).ThenInclude(x=>x.Deliveries).ThenInclude(x=>x.User).FirstOrDefaultAsync(x=>x.Id==id&&!x.IsDeleted);
        if(meeting==null||!CanView(meeting)) return NotFound(); return View(meeting);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var m=await _context.Meetings.Include(x=>x.Participants).Include(x=>x.Reminders).FirstOrDefaultAsync(x=>x.Id==id&&!x.IsDeleted); if(m==null||!CanManage(m)) return Forbid();
        var vm=new MeetingEditViewModel{Id=m.Id,Title=m.Title,StartAt=m.StartAt,EndAt=m.EndAt,MeetingType=m.MeetingType,Priority=m.Priority,Location=m.Location,OnlineLink=m.OnlineLink,Description=m.Description,ParticipantUserIds=m.Participants.Select(x=>x.UserId).ToList(),DayBeforeInApp=m.Reminders.Any(x=>x.MinutesBefore==1440&&x.InAppEnabled),DayBeforeSms=m.Reminders.Any(x=>x.MinutesBefore==1440&&x.SmsEnabled),HourBeforeInApp=m.Reminders.Any(x=>x.MinutesBefore==60&&x.InAppEnabled),HourBeforeSms=m.Reminders.Any(x=>x.MinutesBefore==60&&x.SmsEnabled)};
        return View(await FillUsers(vm));
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id,MeetingEditViewModel vm)
    {
        if(id!=vm.Id)return BadRequest(); var m=await _context.Meetings.Include(x=>x.Participants).Include(x=>x.Reminders).ThenInclude(x=>x.Deliveries).FirstOrDefaultAsync(x=>x.Id==id&&!x.IsDeleted); if(m==null||!CanManage(m))return Forbid();
        Validate(vm); if(!ModelState.IsValid)return View(await FillUsers(vm));
        m.Title=vm.Title.Trim();m.StartAt=vm.StartAt;m.EndAt=vm.EndAt;m.MeetingType=vm.MeetingType;m.Priority=vm.Priority;m.Location=vm.Location;m.OnlineLink=vm.OnlineLink;m.Description=vm.Description;m.UpdatedAt=TehranNow;m.UpdatedByUserId=CurrentUserId();
        _context.MeetingParticipants.RemoveRange(m.Participants); _context.MeetingReminders.RemoveRange(m.Reminders.Where(x=>x.Deliveries.All(d=>d.InAppSentAt==null&&d.SmsSentAt==null)));
        m.Participants=new(); m.Reminders=m.Reminders.Where(x=>x.Deliveries.Any(d=>d.InAppSentAt!=null||d.SmsSentAt!=null)).ToList(); ApplyParticipantsAndReminders(m,vm);
        await _context.SaveChangesAsync();TempData["Success"]="جلسه ویرایش شد و یادآوری‌های آینده به‌روزرسانی شدند.";return RedirectToAction(nameof(Details),new{id});
    }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id,string? reason)
    { var m=await _context.Meetings.Include(x=>x.Reminders).FirstOrDefaultAsync(x=>x.Id==id&&!x.IsDeleted);if(m==null||!CanManage(m))return Forbid();m.IsCancelled=true;m.CancelledAt=TehranNow;m.CancelledByUserId=CurrentUserId();m.CancellationReason=reason;foreach(var r in m.Reminders)r.IsCancelled=true;await _context.SaveChangesAsync();TempData["Success"]="جلسه لغو شد.";return RedirectToAction(nameof(Details),new{id}); }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    { var m=await _context.Meetings.Include(x=>x.Reminders).FirstOrDefaultAsync(x=>x.Id==id&&!x.IsDeleted);if(m==null||!CanManage(m))return Forbid();m.IsDeleted=true;m.DeletedAt=TehranNow;m.DeletedByUserId=CurrentUserId();foreach(var r in m.Reminders)r.IsCancelled=true;await _context.SaveChangesAsync();TempData["Success"]="جلسه حذف شد.";return RedirectToAction(nameof(Index)); }

    [HttpPost,ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendSms(int id)
    { var d=await _context.MeetingReminderDeliveries.Include(x=>x.User).Include(x=>x.Reminder)!.ThenInclude(x=>x.Meeting).FirstOrDefaultAsync(x=>x.Id==id);if(d?.Reminder?.Meeting==null||!CanManage(d.Reminder.Meeting))return Forbid();var m=d.Reminder.Meeting;var result=await _sms.SendAsync(new SmsSendRequest{RecipientMobile=d.User?.Mobile??d.MobileSnapshot??"",MessageText=$"یادآوری جلسه\nجلسه «{m.Title}» در تاریخ {m.StartAt:yyyy/MM/dd} ساعت {m.StartAt:HH:mm} برگزار می‌شود.\nنیکان سلامت",MessageType="یادآوری جلسه - ارسال مجدد",EntityName="Meeting",EntityId=m.Id,CreatedByUserId=CurrentUserId()});d.SmsStatus=result.Succeeded?"ارسال شد":"ارسال ناموفق";d.SmsSentAt=result.Succeeded?TehranNow:null;d.SmsError=result.ErrorMessage;d.SmsMessageLogId=result.LogId;await _context.SaveChangesAsync();TempData[result.Succeeded?"Success":"Error"]=result.Succeeded?"پیامک مجدداً ارسال شد.":"ارسال پیامک ناموفق بود.";return RedirectToAction(nameof(Details),new{id=m.Id}); }

    private void ApplyParticipantsAndReminders(Meeting m,MeetingEditViewModel vm)
    { var ids=vm.ParticipantUserIds.Distinct().ToList();if(!ids.Contains(m.CreatedByUserId))ids.Add(m.CreatedByUserId);foreach(var id in ids)m.Participants.Add(new MeetingParticipant{UserId=id,CreatedAt=TehranNow});void Add(int min,bool app,bool sms){if(app||sms)m.Reminders.Add(new MeetingReminder{MinutesBefore=min,DueAt=m.StartAt.AddMinutes(-min),InAppEnabled=app,SmsEnabled=sms,CreatedAt=TehranNow});}Add(1440,vm.DayBeforeInApp,vm.DayBeforeSms);Add(60,vm.HourBeforeInApp,vm.HourBeforeSms); }
    private void Validate(MeetingEditViewModel vm){if(vm.EndAt.HasValue&&vm.EndAt.Value<=vm.StartAt)ModelState.AddModelError(nameof(vm.EndAt),"زمان پایان باید بعد از شروع باشد.");if(vm.StartAt<TehranNow.AddMinutes(-5))ModelState.AddModelError(nameof(vm.StartAt),"زمان جلسه نمی‌تواند در گذشته باشد.");if(vm.ParticipantUserIds.Count==0)ModelState.AddModelError(nameof(vm.ParticipantUserIds),"حداقل یک شرکت‌کننده انتخاب کنید.");}
    private async Task<MeetingEditViewModel> FillUsers(MeetingEditViewModel vm){vm.AvailableUsers=await _context.AppUsers.Where(x=>x.IsActive).OrderBy(x=>x.FullName).ToListAsync();return vm;}
    private bool CanView(Meeting m)=>User.IsInRole(AppRole.Admin)||User.IsInRole(AppRole.TreatmentManager)||m.CreatedByUserId==CurrentUserId()||m.Participants.Any(x=>x.UserId==CurrentUserId());
    private bool CanManage(Meeting m)=>User.IsInRole(AppRole.Admin)||User.IsInRole(AppRole.TreatmentManager)||m.CreatedByUserId==CurrentUserId();
    private int CurrentUserId()=>int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var id)?id:0;
}
