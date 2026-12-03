using System.Windows;
using System.Windows.Controls;
using WpfApp1.Dto;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages.Admin
{
    /// <summary>Просмотр всех заказов и смена статуса.</summary>
    public partial class AdminOrdersView : UserControl
    {
        private OrderDetailsDto? _current;
        private int _detailsRequestId;

        public AdminOrdersView()
        {
            InitializeComponent();
            Loaded += async (_, _) => await Ui.RunAsync(() => ReloadAsync());
        }

        private async Task ReloadAsync(int? selectId = null)
        {
            StatusBox.ItemsSource = await ApiClient.GetStatusesAsync();

            var orders = await ApiClient.GetAllOrdersAsync();
            OrdersGrid.ItemsSource = orders;
            if (selectId.HasValue)
                OrdersGrid.SelectedItem = orders.FirstOrDefault(o => o.Id == selectId.Value);
        }

        private async void Orders_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (OrdersGrid.SelectedItem is not OrderSummaryDto order)
            {
                _current = null;
                DetailPanel.Visibility = Visibility.Collapsed;
                HintText.Visibility = Visibility.Visible;
                return;
            }

            int requestId = ++_detailsRequestId;
            await Ui.RunAsync(async () =>
            {
                var details = await ApiClient.GetAnyOrderAsync(order.Id);
                if (requestId != _detailsRequestId) return;

                _current = details;
                TitleText.Text = details.Title;
                UserText.Text = $"Покупатель: {details.UserName}";
                DateText.Text = $"Оформлен: {details.DateText}";
                DeliveryText.Text = details.DeliveryText;
                ProductsList.ItemsSource = details.Products;
                TotalText.Text = $"Итого: {details.TotalText}";
                StatusBox.SelectedValue = details.StatusId;

                HintText.Visibility = Visibility.Collapsed;
                DetailPanel.Visibility = Visibility.Visible;
            });
        }

        private async void SaveStatus_Click(object sender, RoutedEventArgs e)
        {
            if (_current == null) return;
            if (StatusBox.SelectedValue is not int statusId)
            {
                Ui.Error("Выберите статус.");
                return;
            }

            int orderId = _current.Id;
            await Ui.RunAsync(async () =>
            {
                await ApiClient.UpdateOrderStatusAsync(orderId, statusId);
                Ui.Toast("Статус заказа обновлён");
                await ReloadAsync(orderId);
            });
        }
    }
}
