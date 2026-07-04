using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartPOS.Models;

public class Customer
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    [StringLength(20)]
    public string? Phone { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    /// <summary>
    /// Loyalty points: earn 1% of order value / 1,000. 1 point = 1,000 VND discount.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal LoyaltyPoints { get; set; } = 0;

    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
