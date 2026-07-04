using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPOS.Models;

public class Product
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(200)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Mã vạch sản phẩm (EAN-13, UPC, Code128...). Hỗ trợ quét bằng camera.
    /// </summary>
    [StringLength(50)]
    [Display(Name = "Mã Vạch")]
    public string? Barcode { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Giá Bán")]
    public decimal Price { get; set; }

    /// <summary>
    /// Giá vốn nhập hàng (giá gốc). Được cập nhật mỗi lần nhập kho.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    [Display(Name = "Giá Gốc (Nhập)")]
    public decimal CostPrice { get; set; } = 0;

    public string? ImageUrl { get; set; }

    [Required]
    public int StockQuantity { get; set; }

    [Required]
    public int CategoryId { get; set; }

    [ForeignKey("CategoryId")]
    public Category? Category { get; set; }
}
