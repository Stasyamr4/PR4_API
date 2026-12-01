using System.Globalization;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using WpfApp1.Helpers;

namespace WpfApp1
{
    public partial class App : Application
    {
        public App()
        {
            // Русские форматы чисел и дат во всём приложении (в т.ч. в привязках XAML)
            var ru = new CultureInfo("ru-RU");
            CultureInfo.DefaultThreadCurrentCulture = ru;
            CultureInfo.DefaultThreadCurrentUICulture = ru;
            CultureInfo.CurrentCulture = ru;
            FrameworkElement.LanguageProperty.OverrideMetadata(
                typeof(FrameworkElement),
                new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(ru.IetfLanguageTag)));

            DispatcherUnhandledException += OnUnhandledException;
        }

        private static void OnUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            // Чтобы любая непредвиденная ошибка не закрывала приложение
            Ui.Error("Непредвиденная ошибка: " + e.Exception.Message);
            e.Handled = true;
        }
    }
}
