using System.Windows;
using System.Windows.Controls;
using WpfApp1.Dto;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages
{
    /// <summary>Корзина: товары, количество, цена, общая стоимость; изменение количества и удаление.</summary>
    public partial class BasketPage : Page
    {
        public BasketPage()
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
            var basket = await ApiClient.GetBasketAsync();
            ItemsList.ItemsSource = basket.Items;

            bool empty = basket.Items.Count == 0;
            ContentGrid.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            EmptyPanel.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;

            int pieces = basket.Items.Sum(i => i.Quantity);
            CountText.Text = $"Позиций: {basket.Items.Count}, штук: {pieces}";
            TotalText.Text = Format.Money(basket.Total);
            CheckoutBtn.IsEnabled = !empty;
        }

        private static BasketItemDto? Item(object sender) => ((FrameworkElement)sender).DataContext as BasketItemDto;

        private async void Plus_Click(object sender, RoutedEventArgs e)
        {
            if (Item(sender) is not { } item) return;
            if (item.Quantity >= item.Count) { Ui.Toast("На складе больше нет"); return; }
            await Ui.RunAsync(async () =>
            {
                await ApiClient.SetBasketQuantityAsync(item.Id, item.Quantity + 1);
                await LoadAsync();
            });
        }

        private async void Minus_Click(object sender, RoutedEventArgs e)
        {
            if (Item(sender) is not { } item) return;
            if (item.Quantity <= 1) { Ui.Toast("Чтобы убрать товар, нажмите «Удалить»"); return; }
            await Ui.RunAsync(async () =>
            {
                await ApiClient.SetBasketQuantityAsync(item.Id, item.Quantity - 1);
                await LoadAsync();
            });
        }

        private async void Remove_Click(object sender, RoutedEventArgs e)
        {
            if (Item(sender) is not { } item) return;
            await Ui.RunAsync(async () =>
            {
                await ApiClient.RemoveFromBasketAsync(item.Id);
                Ui.Toast("Товар удалён из корзины");
                await LoadAsync();
            });
        }

        private async void Clear_Click(object sender, RoutedEventArgs e)
        {
            if (!Ui.Confirm("Удалить все товары из корзины?")) return;
            await Ui.RunAsync(async () =>
            {
                await ApiClient.ClearBasketAsync();
                await LoadAsync();
            });
        }

        private void Item_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (Item(sender) is { } item) Nav.To(new ProductPage(item.Id));
        }

        private void Checkout_Click(object sender, RoutedEventArgs e) => Nav.To(new CheckoutPage());
        private void ToCatalog_Click(object sender, RoutedEventArgs e) => Nav.Reset(new CatalogPage());
    }
}
