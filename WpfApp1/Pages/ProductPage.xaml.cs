using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WpfApp1.Dto;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages
{
    /// <summary>Информация о товаре, покупка, избранное и отзывы.</summary>
    public partial class ProductPage : Page
    {
        public sealed record StarOption(int Value, string Text);

        private readonly int _productId;
        private ProductDto? _product;
        private int _quantity = 1;

        public ProductPage(int productId)
        {
            InitializeComponent();
            _productId = productId;

            StarsBox.ItemsSource = new[]
            {
                new StarOption(5, "5 — отлично"),
                new StarOption(4, "4 — хорошо"),
                new StarOption(3, "3 — нормально"),
                new StarOption(2, "2 — плохо"),
                new StarOption(1, "1 — ужасно"),
            };
            StarsBox.SelectedIndex = 0;

            Loaded += async (_, _) => await Ui.RunAsync(LoadAsync);
        }

        private async Task LoadAsync()
        {
            var product = await ApiClient.GetProductAsync(_productId);

            // Название категории и признак «в избранном»
            var categories = await ApiClient.GetCategoriesAsync();
            product.CategoryName = categories.FirstOrDefault(c => c.Id == product.CategoryId)?.Name ?? "";
            if (ApiClient.IsAuthorized)
                product.IsFavorite = (await ApiClient.GetFavoritesAsync()).Any(f => f.Id == product.Id);

            _product = product;
            if (_quantity > Math.Max(1, product.Count)) _quantity = 1;
            ShowProduct();

            bool auth = ApiClient.IsAuthorized;
            ReviewForm.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;
            GuestHint.Visibility = auth ? Visibility.Collapsed : Visibility.Visible;
            FavoriteBtn.Visibility = auth ? Visibility.Visible : Visibility.Collapsed;

            await LoadCommentsAsync();
        }

        private void ShowProduct()
        {
            var p = _product!;
            ProductImage.Source = p.ImageSource;
            NameText.Text = p.Name;
            CategoryText.Text = string.IsNullOrEmpty(p.CategoryName) ? "" : $"Категория: {p.CategoryName}";
            RatingText.Text = p.RatingText;
            PriceText.Text = p.PriceText;
            StockText.Text = p.StockText;
            StockText.Foreground = (Brush)FindResource(p.CanBuy ? "SuccessBrush" : "DangerBrush");
            PackText.Text = p.PackText;
            PackText.Visibility = p.PackVisibility;
            DescriptionText.Text = string.IsNullOrWhiteSpace(p.Description) ? "Описание отсутствует." : p.Description;
            FavoriteBtn.Content = p.IsFavorite ? "Убрать из избранного" : "В избранное";

            // Если товара нет или он недоступен — купить нельзя
            BuyPanel.IsEnabled = p.CanBuy;
            QtyText.Text = _quantity.ToString();
        }

        private async Task LoadCommentsAsync()
        {
            var data = await ApiClient.GetCommentsAsync(_productId);
            CommentsList.ItemsSource = data.Comments;
            ReviewsTitle.Text = $"Отзывы ({data.Comments.Count})";
            AverageText.Text = data.Comments.Count == 0
                ? "Средней оценки пока нет"
                : $"Средняя оценка: {data.AverageRating:0.0} из 5";
            NoReviewsText.Visibility = data.Comments.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Back_Click(object sender, RoutedEventArgs e) => Nav.Back();
        private void Login_Click(object sender, RoutedEventArgs e) => Nav.To(new AuthPage());

        private void Minus_Click(object sender, RoutedEventArgs e)
        {
            if (_quantity > 1) { _quantity--; QtyText.Text = _quantity.ToString(); }
        }

        private void Plus_Click(object sender, RoutedEventArgs e)
        {
            if (_product != null && _quantity < _product.Count) { _quantity++; QtyText.Text = _quantity.ToString(); }
            else Ui.Toast("Больше товара на складе нет");
        }

        private async void AddToBasket_Click(object sender, RoutedEventArgs e)
        {
            if (!Ui.RequireAuth() || _product == null) return;
            await Ui.RunAsync(async () =>
            {
                await ApiClient.AddToBasketAsync(_product.Id, _quantity);
                Ui.Toast($"Добавлено в корзину: {_quantity} шт.");
            });
        }

        private void BuyNow_Click(object sender, RoutedEventArgs e)
        {
            if (!Ui.RequireAuth() || _product == null) return;
            Nav.To(new CheckoutPage(_product, _quantity));
        }

        private async void Favorite_Click(object sender, RoutedEventArgs e)
        {
            if (!Ui.RequireAuth() || _product == null) return;
            await Ui.RunAsync(async () =>
            {
                if (_product.IsFavorite)
                {
                    await ApiClient.RemoveFavoriteAsync(_product.Id);
                    _product.IsFavorite = false;
                    Ui.Toast("Удалено из избранного");
                }
                else
                {
                    await ApiClient.AddFavoriteAsync(_product.Id);
                    _product.IsFavorite = true;
                    Ui.Toast("Добавлено в избранное");
                }
                ShowProduct();
            });
        }

        private async void SendReview_Click(object sender, RoutedEventArgs e)
        {
            if (!Ui.RequireAuth()) return;

            string text = ReviewBox.Text.Trim();
            if (text.Length == 0)
            {
                Ui.Error("Напишите текст отзыва.");
                return;
            }

            int stars = (StarsBox.SelectedItem as StarOption)?.Value ?? 5;
            await Ui.RunAsync(async () =>
            {
                await ApiClient.AddCommentAsync(_productId, stars, text);
                ReviewBox.Clear();
                Ui.Toast("Спасибо! Отзыв добавлен");

                // Рейтинг товара пересчитывается на сервере — обновим карточку и отзывы
                _product = Refresh(await ApiClient.GetProductAsync(_productId));
                ShowProduct();
                await LoadCommentsAsync();
            });
        }

        /// <summary>Переносит клиентские поля (категория, избранное) в свежую копию товара.</summary>
        private ProductDto Refresh(ProductDto fresh)
        {
            fresh.CategoryName = _product?.CategoryName ?? "";
            fresh.IsFavorite = _product?.IsFavorite ?? false;
            return fresh;
        }

        private async void DeleteComment_Click(object sender, RoutedEventArgs e)
        {
            if (((FrameworkElement)sender).DataContext is not CommentDto c) return;
            if (!Ui.Confirm("Удалить этот отзыв?")) return;

            await Ui.RunAsync(async () =>
            {
                await ApiClient.DeleteCommentAsync(c.Id);
                Ui.Toast("Отзыв удалён");
                _product = Refresh(await ApiClient.GetProductAsync(_productId));
                ShowProduct();
                await LoadCommentsAsync();
            });
        }
    }
}
