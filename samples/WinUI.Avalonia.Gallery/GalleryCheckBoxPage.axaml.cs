using Avalonia.Controls;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Gallery;

public partial class GalleryCheckBoxPage : UserControl
{
    private bool _updatingSelectAll;

    public GalleryCheckBoxPage()
    {
        InitializeComponent();
        ShowCheckedStates();
        UpdateSelectAllState();
    }

    private void ShowCheckedStates()
    {
        if (TwoStateOutput != null)
            TwoStateOutput.Text = TwoStateCheckBox.IsChecked == true ? "Checked" : "Unchecked";
        if (ThreeStateOutput != null)
            ThreeStateOutput.Text = ThreeStateCheckBox.IsChecked switch
            {
                true => "Checked",
                false => "Unchecked",
                null => "Indeterminate"
            };
    }

    private void OnStateChanged(object? sender, RoutedEventArgs e) => ShowCheckedStates();

    private void OnSelectAllChanged(object? sender, RoutedEventArgs e)
    {
        if (_updatingSelectAll)
            return;
        if (SelectAllCheckBox.IsChecked is not { } value)
            return;
        SetOptions(value);
    }

    private void OnOptionChanged(object? sender, RoutedEventArgs e)
    {
        if (_updatingSelectAll)
            return;
        UpdateSelectAllState();
    }

    private void UpdateSelectAllState()
    {
        var count = (Option1CheckBox.IsChecked == true ? 1 : 0) +
                    (Option2CheckBox.IsChecked == true ? 1 : 0) +
                    (Option3CheckBox.IsChecked == true ? 1 : 0);
        _updatingSelectAll = true;
        SelectAllCheckBox.IsChecked = count switch
        {
            3 => true,
            0 => false,
            _ => null,
        };
        _updatingSelectAll = false;
    }

    private void SetOptions(bool value)
    {
        _updatingSelectAll = true;
        Option1CheckBox.IsChecked = value;
        Option2CheckBox.IsChecked = value;
        Option3CheckBox.IsChecked = value;
        _updatingSelectAll = false;
    }
}
