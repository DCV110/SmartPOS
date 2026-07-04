using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPOS.Models;

/// <summary>
/// Audit trail — records important actions in the system.
/// </summary>
public class ActivityLog
{
    [Key]
    public int Id { get; set; }

    /// <summary>
    /// Action type: CreateOrder, CancelOrder, UpdatePrice, StockImport, CreateUser, LockUser, etc.
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable description of what happened.
    /// </summary>
    [Required]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Related entity type: Order, Product, Customer, User, StockImport, etc.
    /// </summary>
    [StringLength(50)]
    public string? EntityType { get; set; }

    /// <summary>
    /// Related entity ID (e.g. Order ID, Product ID).
    /// </summary>
    public int? EntityId { get; set; }

    /// <summary>
    /// User who performed the action.
    /// </summary>
    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey("UserId")]
    public ApplicationUser? User { get; set; }

    /// <summary>
    /// Timestamp of the action.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.Now;
}
