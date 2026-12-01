using System.Windows;
using System.Windows.Controls;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages
{
    /// <summary>Состав одного заказа: товары, количество, цены на момент покупки, итог.</summary>
    public partial class OrderDetailsPage : Page
    {
        private readonly int _orderId;

        public OrderDetailsPage(int orderId)
        {
            InitializeComponent();
            _orderId = orderId;
            Loaded += async (_, _) => await Ui.RunAsync(LoadAsync);
        }

        private async Task LoadAsync()
        {
            var order = await ApiClient.GetOrderAsync(_orderId);
            TitleText.Text = order.Title;
            DateText.Text = order.DateText;
            StatusText.Text = order.Status;
            DeliveryText.Text = order.DeliveryText;
            ProductsGrid.ItemsSource = order.Products;
            TotalText.Text = order.TotalText;
        }

        private void Back_Click(object sender, RoutedEventArgs e) => Nav.Back();
    }
}
