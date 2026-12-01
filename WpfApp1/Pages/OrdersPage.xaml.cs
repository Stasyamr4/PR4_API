using System.Windows;
using System.Windows.Controls;
using WpfApp1.Dto;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages
{
    /// <summary>История заказов пользователя с сортировкой по дате.</summary>
    public partial class OrdersPage : Page
    {
        private List<OrderSummaryDto> _orders = new();

        public OrdersPage()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                if (!Ui.RequireAuth()) { Nav.Reset(new CatalogPage()); return; }
                await Ui.RunAsync(LoadAsync);
            };
        }

        private async Task LoadAsync()
        {
            _orders = await ApiClient.GetMyOrdersAsync();
            ApplySort();
        }

        private void ApplySort()
        {
            bool newestFirst = SortBox.SelectedIndex <= 0;
            OrdersList.ItemsSource = newestFirst
                ? _orders.OrderByDescending(o => o.DateOrder).ThenByDescending(o => o.Id).ToList()
                : _orders.OrderBy(o => o.DateOrder).ThenBy(o => o.Id).ToList();
            EmptyPanel.Visibility = _orders.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Sort_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (IsLoaded) ApplySort();
        }

        private void Order_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (((FrameworkElement)sender).DataContext is OrderSummaryDto o)
                Nav.To(new OrderDetailsPage(o.Id));
        }

        private void ToCatalog_Click(object sender, RoutedEventArgs e) => Nav.Reset(new CatalogPage());
    }
}
