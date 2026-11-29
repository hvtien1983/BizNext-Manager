using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using BizNext.Contracts.Widgets;

namespace BizNext.Widgets;

public partial class WidgetInstanceSettingsWindow : Window
{
    private readonly List<ParamEditor> _editors = [];

    public WidgetInstanceSettingsWindow(WidgetInstance instance, WidgetDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(instance);
        ArgumentNullException.ThrowIfNull(descriptor);

        InitializeComponent();
        TitleText.Text = $"Cấu hình {descriptor.Title}";
        DescriptionText.Text = $"Widget {descriptor.Id}";
        BuildEditors(instance, descriptor.Parameters);
    }

    public IReadOnlyDictionary<string, string> Settings { get; private set; } =
        new Dictionary<string, string>();

    private void BuildEditors(WidgetInstance instance, IReadOnlyList<WidgetParam> parameters)
    {
        if (parameters.Count == 0)
        {
            ParamsPanel.Children.Add(new TextBlock
            {
                Text = "Widget này không có tham số cấu hình.",
                FontSize = 12,
                Foreground = (System.Windows.Media.Brush?)Application.Current?.TryFindResource("TextMutedBrush") ??
                             System.Windows.Media.Brushes.Gray,
                TextWrapping = TextWrapping.Wrap
            });
            return;
        }

        foreach (var parameter in parameters)
        {
            var current = GetCurrentValue(instance, parameter);
            ParamsPanel.Children.Add(new TextBlock
            {
                Text = parameter.Name,
                FontWeight = FontWeights.SemiBold,
                FontSize = 13
            });
            ParamsPanel.Children.Add(new TextBlock
            {
                Text = Describe(parameter),
                Margin = new Thickness(0, 2, 0, 6),
                FontSize = 11,
                Foreground = (System.Windows.Media.Brush?)Application.Current?.TryFindResource("TextMutedBrush") ??
                             System.Windows.Media.Brushes.Gray,
                TextWrapping = TextWrapping.Wrap
            });

            switch (parameter.Type)
            {
                case WidgetParam.Text:
                case WidgetParam.Num:
                {
                    var textBox = new TextBox
                    {
                        Text = current,
                        Padding = new Thickness(8, 5, 8, 5),
                        Margin = new Thickness(0, 0, 0, 12)
                    };
                    ParamsPanel.Children.Add(textBox);
                    _editors.Add(new ParamEditor(parameter, () => textBox.Text));
                    break;
                }

                case WidgetParam.TextArea:
                {
                    var textBox = new TextBox
                    {
                        Text = current,
                        Padding = new Thickness(8, 5, 8, 5),
                        Margin = new Thickness(0, 0, 0, 12),
                        AcceptsReturn = true,
                        TextWrapping = TextWrapping.Wrap,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                        MinHeight = 88
                    };
                    ParamsPanel.Children.Add(textBox);
                    _editors.Add(new ParamEditor(parameter, () => textBox.Text));
                    break;
                }

                case WidgetParam.List:
                {
                    var comboBox = new ComboBox
                    {
                        ItemsSource = parameter.Options,
                        SelectedItem = parameter.Options.Count > 0 &&
                                        parameter.Options.Contains(current, StringComparer.OrdinalIgnoreCase)
                            ? current
                            : parameter.Options.FirstOrDefault(),
                        Padding = new Thickness(8, 5, 8, 5),
                        Margin = new Thickness(0, 0, 0, 12),
                        HorizontalAlignment = HorizontalAlignment.Stretch
                    };
                    ParamsPanel.Children.Add(comboBox);
                    _editors.Add(new ParamEditor(parameter, () => comboBox.SelectedItem?.ToString()));
                    break;
                }

                case WidgetParam.Logical:
                {
                    var panel = new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        Margin = new Thickness(0, 0, 0, 12)
                    };
                    var zero = new RadioButton
                    {
                        Content = "0",
                        GroupName = parameter.Name,
                        IsChecked = current == "0",
                        Margin = new Thickness(0, 0, 16, 0)
                    };
                    var one = new RadioButton
                    {
                        Content = "1",
                        GroupName = parameter.Name,
                        IsChecked = current == "1",
                        Margin = new Thickness(0, 0, 16, 0)
                    };
                    if (zero.IsChecked != true && one.IsChecked != true)
                    {
                        zero.IsChecked = true;
                    }

                    panel.Children.Add(zero);
                    panel.Children.Add(one);
                    ParamsPanel.Children.Add(panel);
                    _editors.Add(new ParamEditor(
                        parameter,
                        () => zero.IsChecked == true ? "0" : one.IsChecked == true ? "1" : null));
                    break;
                }
            }
        }
    }

    private static string GetCurrentValue(WidgetInstance instance, WidgetParam parameter)
    {
        if (instance.Settings.TryGetValue(parameter.Name, out var configured) &&
            !string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        if (!string.IsNullOrWhiteSpace(parameter.Selected))
        {
            return parameter.Selected!;
        }

        return parameter.Options.Count > 0 ? parameter.Options[0] : parameter.Value;
    }

    private static string Describe(WidgetParam parameter) =>
        parameter.Type switch
        {
            WidgetParam.Text => "Nhập văn bản.",
            WidgetParam.TextArea => "Nhập nhiều dòng.",
            WidgetParam.Num => "Nhập số.",
            WidgetParam.List => $"Chọn một giá trị: {string.Join(", ", parameter.Options)}.",
            WidgetParam.Logical => "Chọn 0 hoặc 1.",
            _ => parameter.Type
        };

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var editor in _editors)
        {
            var value = editor.Read();
            if (value is null || !editor.Parameter.Options
                    .Contains(value, StringComparer.OrdinalIgnoreCase) &&
                editor.Parameter.Type is WidgetParam.List or WidgetParam.Logical)
            {
                MessageBox.Show(
                    this,
                    $"Giá trị cho tham số '{editor.Parameter.Name}' không hợp lệ.",
                    "Lỗi cấu hình",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            if (editor.Parameter.Type == WidgetParam.Num &&
                !double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out _))
            {
                MessageBox.Show(
                    this,
                    $"Tham số '{editor.Parameter.Name}' phải là số.",
                    "Lỗi cấu hình",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                return;
            }

            values[editor.Parameter.Name] = value;
        }

        Settings = values;
        DialogResult = true;
    }

    private sealed record ParamEditor(WidgetParam Parameter, Func<string?> Read);
}