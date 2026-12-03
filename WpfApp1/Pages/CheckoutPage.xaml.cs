using System.Windows;
using System.Windows.Controls;
using PR4_API.DTOs;
using WpfApp1.Dto;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages
{
    /// <summary>
    /// Оформление заказа. Два режима:
    ///  — вся корзина (конструктор без параметров);
    ///  — один товар сразу («Купить сейчас»).
    /// </summary>
    public partial class CheckoutPage : Page
    {
        private const decimal DeliveryMinTotal = 600m; // меньше — только самовывоз из ПВЗ

        private readonly ProductDto? _product;
        private readonly int _quantity;
        private decimal _total;
        private (string Text, int Id)? _createdAddress; // чтобы при повторной попытке не плодить одинаковые адреса

        private bool UseBasket => _product == null;

        public CheckoutPage() : this(null, 1) { }

        public CheckoutPage(ProductDto? product, int quantity)
        {
            InitializeComponent();
            _product = product;
            _quantity = Math.Max(1, quantity);
            Loaded += async (_, _) =>
            {
                if (!Ui.RequireAuth()) { Nav.Reset(new CatalogPage()); return; }
                await Ui.RunAsync(LoadAsync);
            };
        }

        private async Task LoadAsync()
        {
            List<BasketItemDto> items;
            if (UseBasket)
            {
                var basket = await ApiClient.GetBasketAsync();
                items = basket.Items;
                _total = basket.Total;
                if (items.Count == 0)
                {
                    Ui.Info("Корзина пуста — оформлять нечего.");
                    Nav.Reset(new CatalogPage());
                    return;
                }
            }
            else
            {
                var p = _product!;
                _total = p.Price * _quantity;
                items = new List<BasketItemDto>
                {
                    new() { Id = p.Id, Name = p.Name, Price = p.Price, Image = p.Image,
                            Count = p.Count, Quantity = _quantity, Sum = _total }
                };
            }

            ItemsList.ItemsSource = items;
            TotalText.Text = Format.Money(_total);

            var pvz = await ApiClient.GetPvzAsync();
            PvzBox.ItemsSource = pvz;
            if (pvz.Count > 0) PvzBox.SelectedIndex = 0;
            NoPvzText.Visibility = pvz.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            // Правило: заказ дешевле 600 ₽ — только самовывоз из ПВЗ
            bool deliveryAllowed = _total >= DeliveryMinTotal;
            AddressRadio.IsEnabled = deliveryAllowed;
            DeliveryHint.Text = deliveryAllowed
                ? "Сумма заказа от 600 ₽: можно выбрать доставку по адресу или самовывоз."
                : $"Сумма заказа меньше {Format.Money(DeliveryMinTotal)} - доступен только самовывоз из ПВЗ.";
            if (!deliveryAllowed) PvzRadio.IsChecked = true;
            UpdatePanels();
        }

        private void Method_Changed(object sender, RoutedEventArgs e)
        {
            if (IsLoaded) UpdatePanels();
        }

        private void UpdatePanels()
        {
            bool byPvz = PvzRadio.IsChecked == true;
            PvzPanel.Visibility = byPvz ? Visibility.Visible : Visibility.Collapsed;
            AddressPanel.Visibility = byPvz ? Visibility.Collapsed : Visibility.Visible;
        }

        private async void Confirm_Click(object sender, RoutedEventArgs e)
        {
            bool byPvz = PvzRadio.IsChecked == true;
            int? pvzId = null;
            string address = "";

            if (byPvz)
            {
                if (PvzBox.SelectedItem is not NameDto pvz)
                {
                    Ui.Error("Выберите пункт выдачи (ПВЗ).");
                    return;
                }
                pvzId = pvz.Id;
            }
            else
            {
                address = AddressBox.Text.Trim();
                if (address.Length < 5)
                {
                    Ui.Error("Укажите адрес доставки: город, улица, дом, квартира.");
                    return;
                }
            }

            ConfirmBtn.IsEnabled = false;
            await Ui.RunAsync(async () =>
            {
                int? addressId = null;
                if (!byPvz)
                {
                    if (_createdAddress is { } cached && cached.Text == address)
                        addressId = cached.Id;
                    else
                    {
                        var created = await ApiClient.CreateAddressAsync(address);
                        _createdAddress = (address, created.Id);
                        addressId = created.Id;
                    }
                }

                var result = await ApiClient.CheckoutAsync(new CheckoutRequest
                {
                    UseBasket = UseBasket,
                    ProductId = UseBasket ? null : _product!.Id,
                    Quantity = UseBasket ? 1 : _quantity,
                    AddressId = addressId,
                    PvzId = pvzId
                });
                ShowSuccess(result);
            });
            ConfirmBtn.IsEnabled = true;
        }

        private void ShowSuccess(CheckoutResponse result)
        {
            SuccessTitle.Text = $"Заказ №{result.OrderId} оформлен";
            SuccessInfo.Text = $"Сумма: {Format.Money(result.TotalPrice)}\nСтатус: {result.Status}";
            FormView.Visibility = Visibility.Collapsed;
            SuccessView.Visibility = Visibility.Visible;
        }

        private void Back_Click(object sender, RoutedEventArgs e) => Nav.Back();
        private void ToOrders_Click(object sender, RoutedEventArgs e) => Nav.Reset(new OrdersPage());
        private void ToCatalog_Click(object sender, RoutedEventArgs e) => Nav.Reset(new CatalogPage());
    }
}
