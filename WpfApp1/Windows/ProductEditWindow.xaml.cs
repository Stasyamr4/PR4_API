using System.Globalization;
using System.Windows;
using Microsoft.Win32;
using PR4_API.DTOs;
using WpfApp1.Dto;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Windows
{
    /// <summary>Окно добавления и редактирования товара (для администратора).</summary>
    public partial class ProductEditWindow : Window
    {
        private readonly ProductDto? _product;   // null — создаём новый товар
        private string _imageName = "";

        public ProductEditWindow(List<NameDto> categories, ProductDto? product)
        {
            InitializeComponent();
            _product = product;
            CategoryBox.ItemsSource = categories;

            if (product == null)
            {
                Title = "Новый товар";
                HeaderText.Text = "Новый товар";
                CountBox.Text = "0";
                PackBox.Text = "1";
                AvailableBox.IsChecked = true;
                CategoryBox.SelectedIndex = 0;
            }
            else
            {
                Title = "Редактирование товара";
                HeaderText.Text = "Редактирование товара";
                NameBox.Text = product.Name;
                PriceBox.Text = decimal.Truncate(product.Price).ToString(Format.Ru);
                CountBox.Text = product.Count.ToString();
                PackBox.Text = product.CountInProduct.ToString();
                DescriptionBox.Text = product.Description;
                AvailableBox.IsChecked = product.Available;
                CategoryBox.SelectedValue = product.CategoryId;
                _imageName = product.Image ?? "";
            }
            ShowImage();
        }

        private void ShowImage()
        {
            PreviewImage.Source = ImageLoader.Load(_imageName);
            ImageNameBox.Text = string.IsNullOrEmpty(_imageName) ? "(фото не выбрано)" : _imageName;
        }

        private void ChooseImage_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите фотографию товара",
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp;*.gif|Все файлы|*.*"
            };
            if (dialog.ShowDialog(this) != true) return;

            try
            {
                // Файл копируется в папку Images проекта, а в БД попадёт только его имя
                _imageName = ImageLoader.Import(dialog.FileName);
                ShowImage();
            }
            catch (Exception ex)
            {
                Ui.Error("Не удалось добавить фотографию: " + ex.Message);
            }
        }

        private void ClearImage_Click(object sender, RoutedEventArgs e)
        {
            _imageName = "";
            ShowImage();
        }

        private void ShowError(string text)
        {
            ErrorText.Text = text;
            ErrorText.Visibility = Visibility.Visible;
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;

            string name = NameBox.Text.Trim();
            if (name.Length == 0) { ShowError("Введите название товара."); return; }

            string priceText = PriceBox.Text.Trim().Replace(" ", "").Replace('.', ',');
            if (!decimal.TryParse(priceText, NumberStyles.Number, Format.Ru, out var price) || price < 0)
            { ShowError("Цена должна быть неотрицательным числом."); return; }
            if (price != decimal.Truncate(price))
            { ShowError("Цена указывается в целых рублях."); return; }

            if (!int.TryParse(CountBox.Text.Trim(), out var count) || count < 0)
            { ShowError("Количество на складе — целое число, не меньше 0."); return; }

            if (!int.TryParse(PackBox.Text.Trim(), out var pack) || pack < 1)
            { ShowError("Количество штук в упаковке — целое число, не меньше 1."); return; }

            if (CategoryBox.SelectedValue is not int categoryId)
            { ShowError("Выберите категорию."); return; }

            var request = new ProductRequest
            {
                Name = name,
                Price = price,
                Count = count,
                CountInProduct = pack,
                Description = DescriptionBox.Text.Trim(),
                Image = _imageName,
                CategoryID = categoryId,
                Available = AvailableBox.IsChecked == true
            };

            SaveBtn.IsEnabled = false;
            await Ui.RunAsync(async () =>
            {
                if (_product == null) await ApiClient.CreateProductAsync(request);
                else await ApiClient.UpdateProductAsync(_product.Id, request);
                DialogResult = true;
            });
            SaveBtn.IsEnabled = true;
        }
    }
}
