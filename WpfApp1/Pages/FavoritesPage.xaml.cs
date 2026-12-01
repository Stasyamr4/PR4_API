using System.Windows;
using System.Windows.Controls;
using WpfApp1.Dto;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages
{
    /// <summary>Избранное: удалить товар или перенести его в корзину.</summary>
    public partial class FavoritesPage : Page
    {
        public FavoritesPage()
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
            var items = await ApiClient.GetFavoritesAsync();
            ItemsList.ItemsSource = items;
            EmptyPanel.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private static ProductDto? Item(object sender) => ((FrameworkElement)sender).DataContext as ProductDto;

        private async void ToBasket_Click(object sender, RoutedEventArgs e)
        {
            if (Item(sender) is not { } item) return;
            await Ui.RunAsync(async () =>
            {
                await ApiClient.MoveFavoriteToBasketAsync(item.Id);
                Ui.Toast("Товар перенесён в корзину");
                await LoadAsync();
            });
        }

        private async void Remove_Click(object sender, RoutedEventArgs e)
        {
            if (Item(sender) is not { } item) return;
            await Ui.RunAsync(async () =>
            {
                await ApiClient.RemoveFavoriteAsync(item.Id);
                Ui.Toast("Удалено из избранного");
                await LoadAsync();
            });
        }

        private void Item_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (Item(sender) is { } item) Nav.To(new ProductPage(item.Id));
        }

        private void ToCatalog_Click(object sender, RoutedEventArgs e) => Nav.Reset(new CatalogPage());
    }
}
