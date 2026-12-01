using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using WpfApp1.Helpers;
using WpfApp1.Services;

namespace WpfApp1.Pages
{
    /// <summary>
    /// Логика взаимодействия для AdminPage.xaml
    /// </summary>
    public partial class AdminPage : Page
    {
        public AdminPage()
        {
            InitializeComponent();

            ProductsTab.Content = new AdminProductsView();

            CategoriesTab.Content = new AdminNamesView
            {
                FieldLabel = "Название категории",
                Loader = ApiClient.GetCategoriesAsync,
                CreateAsync = async name => await ApiClient.CreateCategoryAsync(name),
                UpdateAsync = async (id, name) => await ApiClient.UpdateCategoryAsync(id, name),
                DeleteAsync = async id => await ApiClient.DeleteCategoryAsync(id)
            };

            PvzTab.Content = new AdminNamesView
            {
                FieldLabel = "Адрес пункта выдачи",
                Loader = ApiClient.GetPvzAsync,
                CreateAsync = async name => await ApiClient.CreatePvzAsync(name),
                UpdateAsync = async (id, name) => await ApiClient.UpdatePvzAsync(id, name),
                DeleteAsync = async id => await ApiClient.DeletePvzAsync(id)
            };

            OrdersTab.Content = new AdminOrdersView();

            // Страница только для администратора (API всё равно проверяет роль на своей стороне)
            Loaded += (_, _) =>
            {
                if (!ApiClient.IsAdmin)
                {
                    Ui.Error("Эта страница доступна только администратору.");
                    Nav.Reset(new CatalogPage());
                }
            };
        }
    }
}
