using Avalonia.Controls;

namespace OnlineAppInstaller.Views;

/// <summary>通用确认对话框：是 / 否。ShowDialog<bool> 返回 true=是，false=否。</summary>
public partial class ConfirmDialog : Window
{
    public string Message
    {
        get => lblMessage.Text ?? "";
        set => lblMessage.Text = value;
    }

    public ConfirmDialog()
    {
        InitializeComponent();
        btnYes.Click += (_, _) => Close(true);
        btnNo.Click += (_, _) => Close(false);
    }
}
