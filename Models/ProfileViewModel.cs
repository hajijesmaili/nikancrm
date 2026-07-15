using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace NikanCRM.Models;

public class ProfileViewModel
{
    [Required(ErrorMessage = "نام و نام خانوادگی الزامی است")]
    [Display(Name = "نام و نام خانوادگی")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "نام کاربری الزامی است")]
    [Display(Name = "نام کاربری")]
    public string Username { get; set; } = string.Empty;

    [Display(Name = "نقش کاربر")]
    public string Role { get; set; } = string.Empty;

    [Display(Name = "عکس فعلی")]
    public string ProfileImagePath { get; set; } = "/images/default-avatar.svg";

    [Display(Name = "عکس پروفایل جدید")]
    public IFormFile? ProfileImage { get; set; }

    [Display(Name = "رمز عبور جدید")]
    public string? NewPassword { get; set; }

    [Display(Name = "تکرار رمز عبور جدید")]
    public string? ConfirmPassword { get; set; }
}
