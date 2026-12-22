using System.Windows.Controls;

namespace Pharmacy.Desktop.Views;

public partial class PosView : UserControl
{
    public PosView()
    {
        InitializeComponent();
        Loaded += (_, _) => PosSearchBox.Focus();
    }
}
