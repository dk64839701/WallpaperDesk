using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace WallpaperDesk;

internal enum MonthPickerPart { Both, Year, Month }

internal sealed class MonthPickerWindow : Window
{
    internal DateOnly Month { get; private set; }

    internal MonthPickerWindow(Window owner, DateOnly current, UiText ui, MonthPickerPart part = MonthPickerPart.Both)
    {
        Owner = owner;
        Title = ui[part switch
        {
            MonthPickerPart.Year => "ChooseYear",
            MonthPickerPart.Month => "SelectCalendarMonth",
            _ => "ChooseMonth"
        }];
        SizeToContent = SizeToContent.Height;
        Width = 330;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        Language = owner.Language;
        Month = current;
        var year = new TextBox { Text = current.Year.ToString(CultureInfo.InvariantCulture), MaxLength = 4 };
        var month = new ComboBox { ItemsSource = ui.Culture.DateTimeFormat.MonthNames.Take(12), SelectedIndex = current.Month - 1 };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        var apply = new Button { Content = ui["GoToMonth"], IsDefault = true, Padding = new Thickness(12, 5, 12, 5) };
        var cancel = new Button { Content = ui["Cancel"], IsCancel = true, Padding = new Thickness(12, 5, 12, 5),
            Margin = new Thickness(8, 0, 0, 0) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 10, 0, 0), Children = { apply, cancel } };
        var layout = new StackPanel { Margin = new Thickness(16) };
        if (part != MonthPickerPart.Month)
        {
            layout.Children.Add(new Label { Content = ui["Year"], Target = year });
            layout.Children.Add(year);
        }
        if (part != MonthPickerPart.Year)
        {
            layout.Children.Add(new Label { Content = ui["Month"], Target = month });
            layout.Children.Add(month);
        }
        layout.Children.Add(status);
        layout.Children.Add(buttons);
        Content = layout;
        apply.Click += (_, _) =>
        {
            if (!int.TryParse(year.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int value) || value is < 1 or > 9999)
            {
                status.Text = ui["InvalidYear"];
                year.Focus();
                return;
            }
            Month = new DateOnly(value, month.SelectedIndex + 1, 1);
            DialogResult = true;
        };
        Loaded += (_, _) =>
        {
            if (part == MonthPickerPart.Month)
                month.Focus();
            else
            {
                year.Focus();
                year.SelectAll();
            }
        };
    }
}
