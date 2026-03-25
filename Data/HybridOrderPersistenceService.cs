using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.JSInterop;

namespace ProcurementApp.Data
{
    public enum StorageMode
    {
        LocalStorage,
        Database
    }

    public interface IOrderPersistenceService
    {
        Task<List<OrderRecord>> GetOrdersAsync();
        Task<OrderRecord?> GetOrderByIdAsync(string orderId);
        Task SaveOrderAsync(OrderRecord order, string? reviewedBy = null, AuditActionType? auditAction = null);
        Task UpdateOrderStatusAsync(string orderId, OrderStatus status, string reviewedBy);
        Task DeleteOrderAsync(string orderId);
        Task<List<AuditLog>> GetOrderAuditTrailAsync(string orderId);
        StorageMode CurrentMode { get; }
    }

    /// <summary>
    /// Hybrid persistence service supporting both localStorage and SQLite via EFCore.
    /// </summary>
    public class HybridOrderPersistenceService : IOrderPersistenceService
    {
        private const string StorageKey = "ProcurementApp.Orders";
        private const string ModeKey = "ProcurementApp.StorageMode";

        private readonly IJSRuntime _js;
        private readonly ProcurementDbContext _db;
        private StorageMode _mode;

        public StorageMode CurrentMode => _mode;

        public HybridOrderPersistenceService(IJSRuntime js, ProcurementDbContext db)
        {
            _js = js;
            _db = db;
            _mode = StorageMode.LocalStorage; // Default
        }

        public async Task SetStorageModeAsync(StorageMode mode)
        {
            _mode = mode;
            // Persist mode choice in localStorage
            await _js.InvokeVoidAsync("localStorage.setItem", ModeKey, mode.ToString());

            // Optionally migrate data
            if (mode == StorageMode.Database)
            {
                await MigrateToDatabase();
            }
        }

        public async Task<StorageMode> LoadStorageModeAsync()
        {
            var savedMode = await _js.InvokeAsync<string?>("localStorage.getItem", ModeKey);
            if (Enum.TryParse(savedMode, out StorageMode parsed))
            {
                _mode = parsed;
            }
            return _mode;
        }

        public async Task<List<OrderRecord>> GetOrdersAsync()
        {
            return _mode == StorageMode.LocalStorage
                ? await GetOrdersFromLocalStorage()
                : await GetOrdersFromDatabase();
        }

        private async Task<List<OrderRecord>> GetOrdersFromLocalStorage()
        {
            var json = await _js.InvokeAsync<string?>("localStorage.getItem", StorageKey);
            if (string.IsNullOrWhiteSpace(json)) return new List<OrderRecord>();
            try
            {
                return JsonSerializer.Deserialize<List<OrderRecord>>(json) ?? new List<OrderRecord>();
            }
            catch
            {
                return new List<OrderRecord>();
            }
        }

        private async Task<List<OrderRecord>> GetOrdersFromDatabase()
        {
            var orders = await _db.Orders
                .Include(o => o.OrderItems)
                .Include(o => o.AuditTrail)
                .ToListAsync();

            return orders.Select(o => MapToOrderRecord(o)).ToList();
        }

        public async Task<OrderRecord?> GetOrderByIdAsync(string orderId)
        {
            return _mode == StorageMode.LocalStorage
                ? (await GetOrdersFromLocalStorage()).FirstOrDefault(o => o.Id == orderId)
                : (await GetOrdersFromDatabase()).FirstOrDefault(o => o.Id == orderId);
        }

        public async Task SaveOrderAsync(OrderRecord order, string? reviewedBy = null, AuditActionType? auditAction = null)
        {
            if (_mode == StorageMode.LocalStorage)
            {
                await SaveOrderToLocalStorage(order, reviewedBy, auditAction);
            }
            else
            {
                await SaveOrderToDatabase(order, reviewedBy, auditAction ?? AuditActionType.Created);
            }
        }

        private async Task SaveOrderToLocalStorage(OrderRecord order, string? reviewedBy = null, AuditActionType? auditAction = null)
        {
            if (!string.IsNullOrWhiteSpace(reviewedBy) && auditAction.HasValue)
            {
                order.LastReviewedBy = reviewedBy;
                order.LastAuditAction = auditAction;
            }

            var orders = await GetOrdersFromLocalStorage();
            var existing = orders.FirstOrDefault(x => x.Id == order.Id);
            if (existing != null)
            {
                orders.Remove(existing);
            }
            orders.Add(order);
            var json = JsonSerializer.Serialize(orders);
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
        }

        private async Task SaveOrderToDatabase(OrderRecord record, string? reviewedBy, AuditActionType auditAction)
        {
            var existing = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == record.Id);
            if (existing == null)
            {
                var order = new Order
                {
                    OrderId = record.Id,
                    SubmittedBy = record.SubmittedBy,
                    CreatedAt = record.CreatedAt,
                    Status = record.Status,
                    Notes = record.Notes,
                    TotalAmount = record.TotalAmount
                };

                _db.Orders.Add(order);
                await _db.SaveChangesAsync();

                var orderFromDb = await _db.Orders.FirstAsync(o => o.OrderId == record.Id);

                foreach (var item in record.Items)
                {
                    var lineItem = new OrderLineItem
                    {
                        OrderId = orderFromDb.Id,
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        UnitOfMeasure = item.UnitOfMeasure,
                        UnitPrice = item.UnitPrice,
                        Quantity = item.Quantity,
                        LineTotal = item.LineTotal
                    };
                    _db.OrderLineItems.Add(lineItem);
                }

                var audit = new AuditLog
                {
                    OrderId = orderFromDb.Id,
                    Timestamp = DateTime.UtcNow,
                    Action = AuditActionType.Created,
                    PerformedBy = record.SubmittedBy,
                    Details = "Order created"
                };
                _db.AuditLogs.Add(audit);

                await _db.SaveChangesAsync();
            }
            else
            {
                existing.Status = record.Status;
                existing.Notes = record.Notes;
                existing.TotalAmount = record.TotalAmount;

                _db.OrderLineItems.RemoveRange(_db.OrderLineItems.Where(oi => oi.OrderId == existing.Id));

                foreach (var item in record.Items)
                {
                    var lineItem = new OrderLineItem
                    {
                        OrderId = existing.Id,
                        ProductId = item.ProductId,
                        ProductName = item.ProductName,
                        UnitOfMeasure = item.UnitOfMeasure,
                        UnitPrice = item.UnitPrice,
                        Quantity = item.Quantity,
                        LineTotal = item.LineTotal
                    };
                    _db.OrderLineItems.Add(lineItem);
                }

                if (reviewedBy != null)
                {
                    var audit = new AuditLog
                    {
                        OrderId = existing.Id,
                        Timestamp = DateTime.UtcNow,
                        Action = auditAction,
                        PerformedBy = reviewedBy,
                        Details = $"{auditAction} by {reviewedBy}"
                    };
                    _db.AuditLogs.Add(audit);
                }

                await _db.SaveChangesAsync();
            }
        }

        public async Task UpdateOrderStatusAsync(string orderId, OrderStatus status, string reviewedBy)
        {
            if (_mode == StorageMode.LocalStorage)
            {
                var orders = await GetOrdersFromLocalStorage();
                var order = orders.FirstOrDefault(o => o.Id == orderId);
                if (order != null)
                {
                    var oldStatus = order.Status;
                    order.Status = status;
                    var auditAction = status == OrderStatus.Approved
                        ? AuditActionType.Approved
                        : status == OrderStatus.Rejected
                            ? AuditActionType.Rejected
                            : AuditActionType.Created;

                    await SaveOrderToLocalStorage(order, reviewedBy, auditAction);
                }
            }
            else
            {
                var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
                if (order != null)
                {
                    var oldStatus = order.Status;
                    order.Status = status;

                    var auditAction = status == OrderStatus.Approved
                        ? AuditActionType.Approved
                        : status == OrderStatus.Rejected
                            ? AuditActionType.Rejected
                            : AuditActionType.Created;

                    var audit = new AuditLog
                    {
                        OrderId = order.Id,
                        Timestamp = DateTime.UtcNow,
                        Action = auditAction,
                        PerformedBy = reviewedBy,
                        Details = $"Status changed from {oldStatus} to {status}"
                    };

                    _db.AuditLogs.Add(audit);
                    await _db.SaveChangesAsync();
                }
            }
        }

        public async Task DeleteOrderAsync(string orderId)
        {
            if (_mode == StorageMode.LocalStorage)
            {
                var orders = await GetOrdersFromLocalStorage();
                var order = orders.FirstOrDefault(o => o.Id == orderId);
                if (order != null)
                {
                    orders.Remove(order);
                    var json = JsonSerializer.Serialize(orders);
                    await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
                }
            }
            else
            {
                var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
                if (order != null)
                {
                    _db.Orders.Remove(order);
                    await _db.SaveChangesAsync();
                }
            }
        }

        public async Task<List<AuditLog>> GetOrderAuditTrailAsync(string orderId)
        {
            if (_mode == StorageMode.LocalStorage)
                return new List<AuditLog>(); // LocalStorage doesn't track audit

            var order = await _db.Orders.FirstOrDefaultAsync(o => o.OrderId == orderId);
            if (order == null) return new List<AuditLog>();

            return await _db.AuditLogs
                .Where(al => al.OrderId == order.Id)
                .OrderByDescending(al => al.Timestamp)
                .ToListAsync();
        }

        private OrderRecord MapToOrderRecord(Order dbOrder)
        {
            var latestAudit = dbOrder.AuditTrail
                .OrderByDescending(al => al.Timestamp)
                .FirstOrDefault();

            return new OrderRecord
            {
                Id = dbOrder.OrderId,
                SubmittedBy = dbOrder.SubmittedBy,
                CreatedAt = dbOrder.CreatedAt,
                Status = dbOrder.Status,
                Notes = dbOrder.Notes,
                LastReviewedBy = latestAudit?.PerformedBy,
                LastAuditAction = latestAudit?.Action,
                Items = dbOrder.OrderItems.Select(oi => new OrderItem
                {
                    ProductId = oi.ProductId,
                    ProductName = oi.ProductName,
                    UnitOfMeasure = oi.UnitOfMeasure,
                    UnitPrice = oi.UnitPrice,
                    Quantity = oi.Quantity
                }).ToList()
            };
        }

        private async Task MigrateToDatabase()
        {
            var localOrders = await GetOrdersFromLocalStorage();
            foreach (var order in localOrders)
            {
                await SaveOrderToDatabase(order, null, AuditActionType.Created);
            }
        }
    }
}
