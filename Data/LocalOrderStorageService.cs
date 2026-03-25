using Microsoft.JSInterop;
using System.Text.Json;

namespace ProcurementApp.Data
{
    public interface ILocalOrderStorageService
    {
        Task<List<OrderRecord>> GetOrdersAsync();
        Task SaveOrdersAsync(List<OrderRecord> orders);
        Task AddOrUpdateOrderAsync(OrderRecord order);
        Task DeleteOrderAsync(string orderId);
    }

    public class LocalOrderStorageService : ILocalOrderStorageService
    {
        private const string StorageKey = "ProcurementApp.Orders";
        private readonly IJSRuntime _js;

        public LocalOrderStorageService(IJSRuntime js)
        {
            _js = js;
        }

        public async Task<List<OrderRecord>> GetOrdersAsync()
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

        public async Task SaveOrdersAsync(List<OrderRecord> orders)
        {
            var json = JsonSerializer.Serialize(orders);
            await _js.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
        }

        public async Task AddOrUpdateOrderAsync(OrderRecord order)
        {
            var orders = await GetOrdersAsync();
            var existing = orders.FirstOrDefault(x => x.Id == order.Id);
            if (existing != null)
            {
                orders.Remove(existing);
            }
            orders.Add(order);
            await SaveOrdersAsync(orders);
        }

        public async Task DeleteOrderAsync(string orderId)
        {
            var orders = await GetOrdersAsync();
            var existing = orders.FirstOrDefault(x => x.Id == orderId);
            if (existing != null)
            {
                orders.Remove(existing);
                await SaveOrdersAsync(orders);
            }
        }
    }
}
