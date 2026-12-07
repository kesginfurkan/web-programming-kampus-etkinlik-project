using System.ComponentModel.DataAnnotations;

namespace KampusEtkinlik.ViewModels;

public sealed class RegisterForm
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(120, ErrorMessage = "Ad soyad en fazla 120 karakter olabilir.")]
    [Display(Name = "Ad soyad")]
    public string DisplayName { get; set; } = "";

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(254, ErrorMessage = "E-posta en fazla 254 karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Parola zorunludur.")]
    [StringLength(24, MinimumLength = 12, ErrorMessage = "Parola 12–24 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Parolayı tekrar girin.")]
    [Compare(nameof(Password), ErrorMessage = "Parolalar eşleşmiyor.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola tekrarı")]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class LoginForm
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
    [StringLength(254, ErrorMessage = "E-posta en fazla 254 karakter olabilir.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "Parola zorunludur.")]
    [StringLength(128, ErrorMessage = "Parola en fazla 128 karakter olabilir.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}
