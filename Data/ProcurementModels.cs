namespace ProcurementApp.Data
{
    public enum OrderStatus
    {
        Pending,
        Approved,
        Rejected
    }

    public enum AuditActionType
    {
        Created,
        Approved,
        Rejected,
        QuantityAdjusted
    }

    // API DTOs (from swagger)
    public class ProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Sku { get; set; }
        public string? Category { get; set; }
    }

    public class PriceDto
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public DateTime DateTime { get; set; }
        public double Quantity { get; set; }
        public string UnitOfMeasure { get; set; } = string.Empty;
        public int ProductId { get; set; }
        public ProductDto? Product { get; set; }
    }

    public class PaginatedResponse<T>
    {
        public int PageNumber { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public bool HasPreviousPage { get; set; }
        public bool HasNextPage { get; set; }
        public List<T> Items { get; set; } = new();
    }

    // Session/Memory models
    public class OrderItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public double Quantity { get; set; }

        public decimal LineTotal => UnitPrice * (decimal)Quantity;
    }

    public class OrderRecord
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string SubmittedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public List<OrderItem> Items { get; set; } = new();
        public string? Notes { get; set; }
        public string? LastReviewedBy { get; set; }
        public AuditActionType? LastAuditAction { get; set; }
        public decimal TotalAmount => Items.Sum(i => i.LineTotal);
    }

    // Database-backed entities
    public class Order
    {
        public int Id { get; set; }
        public string OrderId { get; set; } = Guid.NewGuid().ToString();
        public string SubmittedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public OrderStatus Status { get; set; } = OrderStatus.Pending;
        public string? Notes { get; set; }
        public decimal TotalAmount { get; set; }

        // Navigation
        public virtual ICollection<OrderLineItem> OrderItems { get; set; } = new List<OrderLineItem>();
        public virtual ICollection<AuditLog> AuditTrail { get; set; } = new List<AuditLog>();
    }

    public class OrderLineItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string UnitOfMeasure { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public double Quantity { get; set; }
        public decimal LineTotal { get; set; }

        public virtual Order? Order { get; set; }
    }

    public class AuditLog
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public AuditActionType Action { get; set; }
        public string PerformedBy { get; set; } = string.Empty;
        public string? Details { get; set; }

        public virtual Order? Order { get; set; }
    }
}
