using MotoNexus.Models;

namespace MotoNexus.ViewModels 
{
    public class ShopkeeperDashboardViewModel
    {
        public IEnumerable<Part> Products { get; set; } = new List<Part>();
        public List<Order> PendingOrders { get; set; } = new List<Order>();
        public List<Order> OrderHistory { get; set; } = new List<Order>();
        public IEnumerable<Part> DeletedProducts { get; set; }
    }
}