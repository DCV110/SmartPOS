using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPOS.Models;

public class Order
{
    [Key]
    public int Id { get; set; }

    [Required]
    public DateTime OrderDate { get; set; } = DateTime.Now;

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalAmount { get; set; }

    /// <summary>
    /// Discount amount from loyalty points redemption.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal DiscountAmount { get; set; } = 0;

    /// <summary>
    /// Number of loyalty points used for this order.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal PointsUsed { get; set; } = 0;

    /// <summary>
    /// Points earned from this order (1% of TotalAmount / 1,000).
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal PointsEarned { get; set; } = 0;

    /// <summary>
    /// Payment method: Cash, BankTransfer, Card.
    /// </summary>
    [StringLength(30)]
    public string PaymentMethod { get; set; } = "Cash";

    /// <summary>
    /// Amount received from customer (for cash payments to calculate change).
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountReceived { get; set; } = 0;

    [StringLength(50)]
    public string Status { get; set; } = "Completed"; // e.g. Completed, Cancelled

    public int? CustomerId { get; set; }

    [ForeignKey("CustomerId")]
    public Customer? Customer { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [ForeignKey("UserId")]
    public ApplicationUser? User { get; set; }

    public ICollection<OrderDetail> OrderDetails { get; set; } = new List<OrderDetail>();
}
