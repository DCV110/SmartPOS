using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPOS.Models;

public class StockImport
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int ProductId { get; set; }

    [ForeignKey("ProductId")]
    public Product? Product { get; set; }

    /// <summary>
    /// Quantity imported.
    /// </summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    /// <summary>
    /// Cost per unit when importing.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal CostPrice { get; set; } = 0;

    /// <summary>
    /// Supplier name (free text, kept for backward compatibility).
    /// </summary>
    [StringLength(200)]
    public string? Supplier { get; set; }

    /// <summary>
    /// Foreign key to Supplier table (optional).
    /// </summary>
    public int? SupplierId { get; set; }

    [ForeignKey("SupplierId")]
    public Supplier? SupplierEntity { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }

    [Required]
    public DateTime ImportDate { get; set; } = DateTime.Now;

    /// <summary>
    /// User who recorded this import.
    /// </summary>
    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey("UserId")]
    public ApplicationUser? User { get; set; }
}
