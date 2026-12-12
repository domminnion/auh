using System.Windows;

namespace AmneziaBackupBuilderWpf.Windows
{
    public enum ResetConfirmResult
    {
        SaveAndReset,
        ResetWithoutSaving,
        Cancel
    }

    public partial class ResetConfirmDialog : Window
    {
        public ResetConfirmResult Result { get; private set; } = ResetConfirmResult.Cancel;

        public ResetConfirmDialog(string[] lines)
        {
            InitializeComponent();
            LinesList.ItemsSource = lines ?? new string[0];
        }

        private void SaveAndReset_Click(object sender, RoutedEventArgs e)
        {
            Result = ResetConfirmResult.SaveAndReset;
            DialogResult = true;
            Close();
        }

        private void ResetWithoutSaving_Click(object sender, RoutedEventArgs e)
        {
            Result = ResetConfirmResult.ResetWithoutSaving;
            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Result = ResetConfirmResult.Cancel;
            DialogResult = false;
            Close();
        }
    }
}