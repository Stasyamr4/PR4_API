using System.Windows;
using System.Windows.Controls;
using WpfApp1.Dto;
using WpfApp1.Helpers;

namespace WpfApp1.Pages.Admin
{
    /// <summary>
    /// Универсальный редактор списка «ID — название». Используется и для категорий, и для ПВЗ:
    /// нужные операции передаются снаружи (см. AdminPage).
    /// </summary>
    public partial class AdminNamesView : UserControl
    {
        public string FieldLabel { get; set; } = "Название";
        public Func<Task<List<NameDto>>> Loader { get; set; } = null!;
        public Func<string, Task> CreateAsync { get; set; } = null!;
        public Func<int, string, Task> UpdateAsync { get; set; } = null!;
        public Func<int, Task> DeleteAsync { get; set; } = null!;

        public AdminNamesView()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                FieldLabelText.Text = FieldLabel;
                await Ui.RunAsync(() => ReloadAsync());
            };
        }

        private NameDto? Selected => ItemsGrid.SelectedItem as NameDto;

        private async Task ReloadAsync(int? selectId = null)
        {
            var items = await Loader();
            ItemsGrid.ItemsSource = items;
            ItemsGrid.SelectedItem = selectId.HasValue ? items.FirstOrDefault(i => i.Id == selectId.Value) : null;
            UpdateForm();
        }

        private void UpdateForm()
        {
            var selected = Selected;
            FormTitle.Text = selected == null ? "Новая запись" : $"Запись №{selected.Id}";
            NameBox.Text = selected?.Name ?? "";
            AddBtn.IsEnabled = selected == null;
            SaveBtn.IsEnabled = selected != null;
            DeleteBtn.IsEnabled = selected != null;
        }

        private void Grid_SelectionChanged(object sender, SelectionChangedEventArgs e) => UpdateForm();

        private void Deselect_Click(object sender, RoutedEventArgs e)
        {
            ItemsGrid.SelectedItem = null;
            UpdateForm();
        }

        private async void Add_Click(object sender, RoutedEventArgs e)
        {
            string name = NameBox.Text.Trim();
            if (name.Length == 0) { Ui.Error("Введите название."); return; }

            await Ui.RunAsync(async () =>
            {
                await CreateAsync(name);
                Ui.Toast("Добавлено");
                await ReloadAsync();
            });
        }

        private async void Save_Click(object sender, RoutedEventArgs e)
        {
            if (Selected is not { } item) return;
            string name = NameBox.Text.Trim();
            if (name.Length == 0) { Ui.Error("Введите название."); return; }

            await Ui.RunAsync(async () =>
            {
                await UpdateAsync(item.Id, name);
                Ui.Toast("Сохранено");
                await ReloadAsync(item.Id);
            });
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            if (Selected is not { } item) return;
            if (!Ui.Confirm($"Удалить «{item.Name}»?")) return;

            await Ui.RunAsync(async () =>
            {
                await DeleteAsync(item.Id);   // если запись используется, сервер вернёт понятную причину отказа
                Ui.Toast("Удалено");
                await ReloadAsync();
            });
        }
    }
}
