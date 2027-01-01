using System.Windows;
using DMHelper.Core.Services;

namespace DMHelper.App.Services;

public class MessageBoxConfirmation : IConfirmation
{
    public bool Ask(string title, string question) =>
        MessageBox.Show(question, title, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No)
        == MessageBoxResult.Yes;
}
