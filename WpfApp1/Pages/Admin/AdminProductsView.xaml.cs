using System.Windows;
using System.Windows.Controls;
using WpfApp1.Dto;
using WpfApp1.Helpers;
using WpfApp1.Services;
using WpfApp1.Windows;

namespace WpfApp1.Pages.Admin
{
    /// <summary>Управление товарами: список, добавление, редактирование, удаление.</summary>
    public partial class AdminProductsView : UserControl
    {
        private List<ProductDto> _all = new();
        private List<NameDto> _categories = new();

        public AdminProductsView()
        {
            InitializeComponent();
            Loaded += async (_, _) => await Ui.RunAsync(ReloadAsync);
        }

        private async Task ReloadAsync()
        {
            _categories = await ApiClient.GetCategoriesAsync();
            var names = _categories.ToDictionary(c => c.Id, c => c.Name);

            var products = await ApiClient.GetProductsAsync(null, null, null, null, false);
            foreach (var p in products)
                p.CategoryName = names.GetValueOrDefault(p.CategoryId, "—");

            _all = products;
            ApplyFilter();
        }

        private void ApplyFilter()
        {
            string q = SearchBox.Text.Trim();
            var list = q.Length == 0
                ? _all
                : _all.Where(p => p.Name.Contains(q, StringComparison.CurrentCultureIgnoreCase)).ToList();
            ProductsGrid.ItemsSource = list;
            CountText.Text = $"Товаров: {list.Count}";
        }

        private void Search_Changed(object sender, TextChangedEventArgs e)
        {
            if (IsLoaded) ApplyFilter();
        }

        private async Task OpenEditorAsync(ProductDto? product)
        {
            if (_categories.Count == 0)
            {
                Ui.Error("Сначала создайте хотя бы одну категорию (вкладка «Категории»).");
                return;
            }

            var window = new ProductEditWindow(_categories, product) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
            {
                Ui.Toast(product == null ? "Товар добавлен" : "Товар обновлён");
                await Ui.RunAsync(ReloadAsync);
            }
        }

        private async void Add_Click(object sender, RoutedEventArgs e) => await OpenEditorAsync(null);

        private async void Edit_Click(object sender, RoutedEventArgs e)
        {
            if (((FrameworkElement)sender).DataContext is ProductDto p) await OpenEditorAsync(p);
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (((FrameworkElement)sender).DataContext is not ProductDto p) return;
            if (!Ui.Confirm($"Удалить товар «{p.Name}»?\nВместе с ним удалятся его отзывы и записи в избранном и корзинах.")) return;

            await Ui.RunAsync(async () =>
            {
                // Если товар уже есть в заказах, сервер откажет и подскажет сделать его недоступным
                await ApiClient.DeleteProductAsync(p.Id);
                Ui.Toast("Товар удалён");
                await ReloadAsync();
            });
        }
    }
}
