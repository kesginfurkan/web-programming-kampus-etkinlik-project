using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace KampusEtkinlik.ViewModels;

public sealed class ClubForm
{
    [Required(ErrorMessage = "Kulüp adı zorunludur.")]
    [StringLength(120, ErrorMessage = "Kulüp adı en fazla 120 karakter olabilir.")]
    [Display(Name = "Kulüp adı")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(1000, ErrorMessage = "Açıklama en fazla 1000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string Description { get; set; } = "";
}

public sealed class RoleForm
{
    [Required(ErrorMessage = "Bir rol seç.")]
    [Display(Name = "Rol")]
    public string RoleCode { get; set; } = "";

    [Display(Name = "Kulüp")]
    public int? ClubId { get; set; }

    public string DisplayName { get; set; } = "";
    public IReadOnlyList<SelectListItem> Clubs { get; set; } = [];
}

public sealed class EventForm
{
    [Required(ErrorMessage = "Etkinlik adı zorunludur.")]
    [StringLength(150, ErrorMessage = "Etkinlik adı en fazla 150 karakter olabilir.")]
    [Display(Name = "Etkinlik adı")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "Açıklama zorunludur.")]
    [StringLength(2000, ErrorMessage = "Açıklama en fazla 2000 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string Description { get; set; } = "";

    [Required(ErrorMessage = "Konum zorunludur.")]
    [StringLength(150, ErrorMessage = "Konum en fazla 150 karakter olabilir.")]
    [Display(Name = "Konum")]
    public string Location { get; set; } = "";

    [Required(ErrorMessage = "Başlangıç tarihi ve saati zorunludur.")]
    [Display(Name = "Başlangıç (Türkiye saati)")]
    public DateTime? StartsAt { get; set; }

    [Required(ErrorMessage = "Bitiş tarihi ve saati zorunludur.")]
    [Display(Name = "Bitiş (Türkiye saati)")]
    public DateTime? EndsAt { get; set; }

    [Required(ErrorMessage = "Kontenjan zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Kontenjan en az 1 olmalıdır.")]
    [Display(Name = "Kontenjan")]
    public int Capacity { get; set; }

    [Display(Name = "Kulüp")]
    public int? ClubId { get; set; }

    public IReadOnlyList<SelectListItem> Clubs { get; set; } = [];
}
