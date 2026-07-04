using System.ComponentModel.DataAnnotations;

namespace SmartPOS.Models;

public class Supplier
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    [Display(Name = "Tên Nhà Cung Cấp")]
    public string Name { get; set; } = string.Empty;

    [StringLength(20)]
    [Display(Name = "Số Điện Thoại")]
    public string? Phone { get; set; }

    [StringLength(100)]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [StringLength(500)]
    [Display(Name = "Địa Chỉ")]
    public string? Address { get; set; }

    [StringLength(500)]
    [Display(Name = "Ghi Chú")]
    public string? Note { get; set; }

    [Display(Name = "Đang Hoạt Động")]
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public ICollection<StockImport> StockImports { get; set; } = new List<StockImport>();
}
