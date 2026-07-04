using System.ComponentModel.DataAnnotations;

namespace SmartPOS.Models;

/// <summary>
/// Singleton store configuration — only 1 record in the table.
/// </summary>
public class StoreSettings
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    [Display(Name = "Tên Cửa Hàng")]
    public string StoreName { get; set; } = "SmartPOS Store";

    [StringLength(500)]
    [Display(Name = "Địa Chỉ")]
    public string? Address { get; set; } = "TP. Hồ Chí Minh, Việt Nam";

    [StringLength(20)]
    [Display(Name = "Số Điện Thoại")]
    public string? Phone { get; set; }

    [StringLength(100)]
    [Display(Name = "Email")]
    public string? Email { get; set; }

    [StringLength(50)]
    [Display(Name = "Mã Số Thuế")]
    public string? TaxId { get; set; }

    [StringLength(500)]
    [Display(Name = "Ghi Chú Cuối Hóa Đơn")]
    public string? FooterNote { get; set; } = "Cảm ơn quý khách đã mua hàng!";

    // ---- VietQR Bank Settings ----

    [StringLength(20)]
    [Display(Name = "Mã Ngân Hàng (BIN)")]
    public string? BankId { get; set; }

    [StringLength(50)]
    [Display(Name = "Số Tài Khoản")]
    public string? BankAccountNumber { get; set; }

    [StringLength(100)]
    [Display(Name = "Tên Chủ Tài Khoản")]
    public string? BankAccountName { get; set; }
}
