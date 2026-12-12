using System;
using System.Windows;

namespace AmneziaBackupBuilderWpf.Services
{
    public static class WindowSizingHelper
    {
        public static readonly DependencyProperty ClampToWorkAreaProperty =
            DependencyProperty.RegisterAttached(
                "ClampToWorkArea",
                typeof(bool),
                typeof(WindowSizingHelper),
                new PropertyMetadata(false, OnClampToWorkAreaChanged));

        public static void SetClampToWorkArea(DependencyObject element, bool value) =>
            element.SetValue(ClampToWorkAreaProperty, value);

        public static bool GetClampToWorkArea(DependencyObject element) =>
            (bool)element.GetValue(ClampToWorkAreaProperty);

        private static void OnClampToWorkAreaChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not Window w)
                return;

            if (e.NewValue is bool enabled && enabled)
            {
                w.Loaded -= Window_Loaded;
                w.Loaded += Window_Loaded;
            }
            else
            {
                w.Loaded -= Window_Loaded;
            }
        }

        private static void Window_Loaded(object? sender, RoutedEventArgs e)
        {
            if (sender is not Window w)
                return;

            try
            {
                // Рабочая область экрана (без панели задач), уже в DIP-единицах (WPF units)
                var wa = SystemParameters.WorkArea;

                // Никогда не позволяем окну быть больше рабочего пространства
                w.MaxWidth = wa.Width;
                w.MaxHeight = wa.Height;

                // Если окно уже больше экрана (DPI/15"), ужимаем
                if (w.Width > wa.Width) w.Width = Math.Max(w.MinWidth, wa.Width);
                if (w.Height > wa.Height) w.Height = Math.Max(w.MinHeight, wa.Height);

                // Если окно имеет невалидную позицию (часть ушла за экран), возвращаем в видимую область
                var left = w.Left;
                var top = w.Top;

                // Центруем в рабочей области, если окно частично/полностью вне экрана
                bool offscreen =
                    double.IsNaN(left) || double.IsNaN(top) ||
                    left < wa.Left || top < wa.Top ||
                    (left + w.ActualWidth) > (wa.Left + wa.Width) ||
                    (top + w.ActualHeight) > (wa.Top + wa.Height);

                if (offscreen)
                {
                    w.Left = wa.Left + (wa.Width - w.Width) / 2.0;
                    w.Top = wa.Top + (wa.Height - w.Height) / 2.0;
                }
            }
            catch
            {
                // ничего не делаем — окно всё равно откроется
            }
        }
    }
}
