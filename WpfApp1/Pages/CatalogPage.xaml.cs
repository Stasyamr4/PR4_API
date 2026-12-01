using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WpfApp1.Dto;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages
{
    /// <summary>Каталог: доступен всем, включая гостей. Поиск по названию + фильтры по категории и цене.</summary>
    public partial class CatalogPage : Page
    {
        private readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(400) };
        private Dictionary<int, string> _categories = new();
        private HashSet<int> _favoriteIds = new();
        private bool _suppress;   // не перезагружать список, пока фильтры меняются программно
        private int _requestId;   // защита от «устаревших» ответов при быстром вводе

        public CatalogPage()
        {
            InitializeComponent();
            _debounce.Tick += async (_, _) =>
            {
                _debounce.Stop();
                await Ui.RunAsync(LoadProductsAsync);
            };
            Loaded += async (_, _) => await Ui.RunAsync(InitAsync);
            Unloaded += (_, _) => _debounce.Stop();
        }

        private async Task InitAsync()
        {
            if (CategoryBox.Items.Count == 0)
            {
                var categories = await ApiClient.GetCategoriesAsync();
                _categories = categories.ToDictionary(c => c.Id, c => c.Name);

                var items = new List<NameDto> { new() { Id = 0, Name = "Все категории" } };
                items.AddRange(categories);

                _suppress = true;
                CategoryBox.ItemsSource = items;
                CategoryBox.SelectedIndex = 0;
                _suppress = false;
            }

            _favoriteIds = ApiClient.IsAuthorized
                ? (await ApiClient.GetFavoritesAsync()).Select(p => p.Id).ToHashSet()
                : new HashSet<int>();

            await LoadProductsAsync();
        }

        private async Task LoadProductsAsync()
        {
            if (!TryParsePrice(MinPriceBox.Text, out var min) || !TryParsePrice(MaxPriceBox.Text, out var max))
            {
                ShowPriceError("Цена должна быть неотрицательным числом");
                return;
            }
            if (min.HasValue && max.HasValue && min > max)
            {
                ShowPriceError("Цена «от» не может быть больше цены «до»");
                return;
            }
            PriceError.Visibility = Visibility.Collapsed;

            int requestId = ++_requestId;
            int? categoryId = (CategoryBox.SelectedItem as NameDto)?.Id;

            var products = await ApiClient.GetProductsAsync(
                SearchBox.Text, categoryId, min, max, OnlyAvailableBox.IsChecked == true);

            if (requestId != _requestId) return; // пришёл ответ на уже неактуальный запрос

            foreach (var p in products)
            {
                p.IsFavorite = _favoriteIds.Contains(p.Id);
                p.CategoryName = _categories.GetValueOrDefault(p.CategoryId, "");
            }

            ProductsList.ItemsSource = products;
            EmptyText.Visibility = products.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            CountText.Text = $"Найдено товаров: {products.Count}";
        }

        private void ShowPriceError(string text)
        {
            PriceError.Text = text;
            PriceError.Visibility = Visibility.Visible;
        }

        private static bool TryParsePrice(string text, out decimal? value)
        {
            value = null;
            text = text.Trim().Replace(" ", "").Replace('.', ',');
            if (text.Length == 0) return true;
            if (decimal.TryParse(text, NumberStyles.Number, Format.Ru, out var v) && v >= 0)
            {
                value = v;
                return true;
            }
            return false;
        }

        // Один обработчик для текста, списка и флажка: ждём паузу в 0,4 с и перезагружаем список
        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || _suppress) return;
            _debounce.Stop();
            _debounce.Start();
        }

        private async void Reset_Click(object sender, RoutedEventArgs e)
        {
            _suppress = true;
            SearchBox.Clear();
            MinPriceBox.Clear();
            MaxPriceBox.Clear();
            OnlyAvailableBox.IsChecked = false;
            CategoryBox.SelectedIndex = CategoryBox.Items.Count > 0 ? 0 : -1;
            _suppress = false;
            await Ui.RunAsync(LoadProductsAsync);
        }

        private void Card_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (((FrameworkElement)sender).DataContext is ProductDto p)
                Nav.To(new ProductPage(p.Id));
        }

        private async void AddToBasket_Click(object sender, RoutedEventArgs e)
        {
            if (!Ui.RequireAuth()) return;
            if (((FrameworkElement)sender).DataContext is not ProductDto p) return;

            await Ui.RunAsync(async () =>
            {
                await ApiClient.AddToBasketAsync(p.Id, 1);
                Ui.Toast($"«{p.Name}» добавлен в корзину");
            });
        }

        private async void Favorite_Click(object sender, RoutedEventArgs e)
        {
            if (!Ui.RequireAuth()) return;
            if (((FrameworkElement)sender).DataContext is not ProductDto p) return;

            await Ui.RunAsync(async () =>
            {
                if (p.IsFavorite)
                {
                    await ApiClient.RemoveFavoriteAsync(p.Id);
                    _favoriteIds.Remove(p.Id);
                    p.IsFavorite = false;
                    Ui.Toast("Удалено из избранного");
                }
                else
                {
                    await ApiClient.AddFavoriteAsync(p.Id);
                    _favoriteIds.Add(p.Id);
                    p.IsFavorite = true;
                    Ui.Toast("Добавлено в избранное");
                }
            });
        }
    }
}
