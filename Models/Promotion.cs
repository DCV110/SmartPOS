using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPOS.Models;

public class Promotion
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    [Display(Name = "Tên Khuyến Mãi")]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Mô tả chi tiết chương trình khuyến mãi.
    /// </summary>
    [StringLength(500)]
    [Display(Name = "Mô Tả")]
    public string? Description { get; set; }

    /// <summary>
    /// Loại khuyến mãi: "Percentage" (giảm %) hoặc "FixedAmount" (giảm số tiền cố định).
    /// </summary>
    [Required]
    [StringLength(20)]
    [Display(Name = "Loại Giảm Giá")]
    public string DiscountType { get; set; } = "Percentage"; // Percentage, FixedAmount

    /// <summary>
    /// Giá trị giảm. Nếu Percentage → tỷ lệ %, nếu FixedAmount → số tiền VND.
    /// </summary>
    [Required]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Giá Trị Giảm")]
    public decimal DiscountValue { get; set; }

    /// <summary>
    /// Giá trị đơn hàng tối thiểu để được áp dụng khuyến mãi.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Đơn Tối Thiểu")]
    public decimal MinOrderAmount { get; set; } = 0;

    /// <summary>
    /// Giảm tối đa (áp dụng khi DiscountType = Percentage). 0 = không giới hạn.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Giảm Tối Đa")]
    public decimal MaxDiscountAmount { get; set; } = 0;

    [Required]
    [Display(Name = "Ngày Bắt Đầu")]
    public DateTime StartDate { get; set; } = DateTime.Today;

    [Required]
    [Display(Name = "Ngày Kết Thúc")]
    public DateTime EndDate { get; set; } = DateTime.Today.AddDays(30);

    [Display(Name = "Trạng Thái")]
    public bool IsActive { get; set; } = true;
}
