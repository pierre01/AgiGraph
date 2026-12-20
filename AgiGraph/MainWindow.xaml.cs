using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace AgiGraph
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly string settingsPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "AgiGraph", "settings.json");
        private readonly Dictionary<Slider, double> defaultSliderValues;
        private readonly DispatcherTimer savedMessageTimer = new() { Interval = TimeSpan.FromSeconds(2) };
        private bool restoreMaximized;
        private string WindowSettingsPath => System.IO.Path.Combine(
            System.IO.Path.GetDirectoryName(settingsPath)!, "window.json");

        private sealed record WindowPlacement(double Left, double Top, double Width, double Height, bool Maximized);

        public MainWindow()
        {
            InitializeComponent();
            LoadWindowSettings();
            StateChanged += (_, _) =>
            {
                if (WindowState != WindowState.Minimized)
                    restoreMaximized = WindowState == WindowState.Maximized;
            };
            defaultSliderValues = controllers.Children.OfType<Slider>()
                .ToDictionary(slider => slider, slider => slider.Value);
            LoadSliderSettings();
            foreach (var slider in defaultSliderValues.Keys)
                slider.ValueChanged += (_, _) => SaveSettingsButton.IsEnabled = true;

            savedMessageTimer.Tick += (_, _) =>
            {
                savedMessageTimer.Stop();
                SettingsStatus.Text = string.Empty;
            };
            Closed += (_, _) => savedMessageTimer.Stop();

            ConnectSlider(MathematicsSlider, MathematicsCircle);
            ConnectSlider(ComputerScienceSlider, ComputerScienceCircle);
            ConnectSlider(LanguageSlider, LanguageCircle);
            ConnectSlider(LawSlider, LawCircle);
            ConnectSlider(BiologySlider, BiologyCircle);
            ConnectSlider(EconomicsSlider, EconomicsCircle);
            ConnectSlider(HistorySlider, HistoryCircle);
            ConnectSlider(GeographySlider, GeographyCircle);
            ConnectSlider(CraftAndTradeSlider, CraftAndTradeCircle);
            ConnectSlider(MusicAndVisualsSlider, MusicAndVisualsCircle);

            ConnectGrowthSlider(MathematicsGrowthSlider, MathematicsWedge);
            ConnectGrowthSlider(ComputerScienceGrowthSlider, ComputerScienceWedge);
            ConnectGrowthSlider(LanguageGrowthSlider, LanguageWedge);
            ConnectGrowthSlider(LawGrowthSlider, LawWedge);
            ConnectGrowthSlider(BiologyGrowthSlider, BiologyWedge);
            ConnectGrowthSlider(EconomicsGrowthSlider, EconomicsWedge);
            ConnectGrowthSlider(HistoryGrowthSlider, HistoryWedge);
            ConnectGrowthSlider(GeographyGrowthSlider, GeographyWedge);
            ConnectGrowthSlider(CraftAndTradeGrowthSlider, CraftAndTradeWedge);
            ConnectGrowthSlider(MusicAndVisualsGrowthSlider, MusicAndVisualsWedge);
        }

        private void LoadWindowSettings()
        {
            try
            {
                if (!File.Exists(WindowSettingsPath))
                    return;

                var placement = JsonSerializer.Deserialize<WindowPlacement>(File.ReadAllText(WindowSettingsPath));
                if (placement is null || !double.IsFinite(placement.Left) || !double.IsFinite(placement.Top)
                    || !double.IsFinite(placement.Width) || !double.IsFinite(placement.Height)
                    || placement.Width <= 0 || placement.Height <= 0)
                    return;

                // Keep the window accessible if the display arrangement has changed.
                double desktopWidth = Math.Max(MinWidth, SystemParameters.VirtualScreenWidth);
                double desktopHeight = Math.Max(MinHeight, SystemParameters.VirtualScreenHeight);
                Width = Math.Clamp(placement.Width, MinWidth, desktopWidth);
                Height = Math.Clamp(placement.Height, MinHeight, desktopHeight);
                Left = Math.Clamp(placement.Left, SystemParameters.VirtualScreenLeft,
                    SystemParameters.VirtualScreenLeft + desktopWidth - Width);
                Top = Math.Clamp(placement.Top, SystemParameters.VirtualScreenTop,
                    SystemParameters.VirtualScreenTop + desktopHeight - Height);
                WindowStartupLocation = WindowStartupLocation.Manual;
                restoreMaximized = placement.Maximized;
                if (restoreMaximized)
                    WindowState = WindowState.Maximized;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                // Missing or damaged window settings should not prevent startup.
            }
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            base.OnClosing(e);
            if (e.Cancel)
                return;

            try
            {
                Rect bounds = WindowState == WindowState.Normal
                    ? new Rect(Left, Top, Width, Height)
                    : RestoreBounds;
                if (bounds.IsEmpty || !double.IsFinite(bounds.Left) || !double.IsFinite(bounds.Top))
                    return;

                var placement = new WindowPlacement(bounds.Left, bounds.Top, bounds.Width, bounds.Height, restoreMaximized);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(WindowSettingsPath)!);
                string temporaryPath = WindowSettingsPath + ".tmp";
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(placement));
                File.Move(temporaryPath, WindowSettingsPath, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Allow closing even if the settings folder is unavailable.
            }
        }

        private void LoadSliderSettings()
        {
            try
            {
                if (!File.Exists(settingsPath))
                    return;

                var values = JsonSerializer.Deserialize<Dictionary<string, double>>(File.ReadAllText(settingsPath));
                if (values is null)
                    return;

                foreach (var slider in defaultSliderValues.Keys)
                {
                    if (values.TryGetValue(slider.Name, out double value) && double.IsFinite(value))
                        slider.Value = Math.Clamp(value, slider.Minimum, slider.Maximum);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                SettingsStatus.Text = "Could not load saved settings. Using default slider positions.";
            }
        }

        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            savedMessageTimer.Stop();
            try
            {
                var values = defaultSliderValues.Keys.ToDictionary(slider => slider.Name, slider => slider.Value);
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(settingsPath)!);
                string temporaryPath = settingsPath + ".tmp";
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(values, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(temporaryPath, settingsPath, overwrite: true);
                SaveSettingsButton.IsEnabled = false;
                SettingsStatus.Text = "Slider positions saved.";
                savedMessageTimer.Start();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                SettingsStatus.Text = "Could not save settings. Please try again.";
            }
        }

        private void ResetSliders_Click(object sender, RoutedEventArgs e)
        {
            savedMessageTimer.Stop();
            foreach (var (slider, value) in defaultSliderValues)
                slider.Value = value;

            SettingsStatus.Text = "Defaults restored. Save settings to use them at startup.";
        }

        private void ConnectGrowthSlider(Slider slider, System.Windows.Shapes.Path originalWedge)
        {
            // Preserve RGB and set only the new layer's alpha to 50% (128/255).
            var color = ((SolidColorBrush)originalWedge.Fill).Color;
            color.A = 128;
            var scale = new ScaleTransform(slider.Value, slider.Value, 200, 200);
            var transforms = new TransformGroup();
            transforms.Children.Add(scale);
            transforms.Children.Add(originalWedge.RenderTransform.Clone());

            var wedge = new System.Windows.Shapes.Path
            {
                Data = originalWedge.Data,
                Fill = new SolidColorBrush(color),
                RenderTransform = transforms
            };
            BackgroundWedges.Children.Add(wedge);

            slider.ValueChanged += (_, _) => UpdateSize();
            UpdateSize();

            void UpdateSize()
            {
                scale.ScaleX = slider.Value;
                scale.ScaleY = slider.Value;
                // Cancel the growth transform's effect on the one-unit outline.
                wedge.StrokeThickness = slider.Value > 0 ? 1 / slider.Value : 0;
            }
        }

        private void ConnectSlider(Slider slider, Ellipse circle)
        {
            // The original marker center defines the outward direction of its wedge.
            var canvas = (Canvas)circle.Parent;
            var direction = new Vector(
                Canvas.GetLeft(circle) + (circle.Width - canvas.Width) / 2,
                Canvas.GetTop(circle) + (circle.Height - canvas.Height) / 2);
            direction.Normalize();
            var offset = new TranslateTransform();
            circle.RenderTransform = offset;

            slider.ValueChanged += (_, _) => UpdatePosition();
            UpdatePosition();

            void UpdatePosition()
            {
                // Use chart coordinates so the Viewbox scales marker distances with the wedges.
                offset.X = direction.X * slider.Value;
                offset.Y = direction.Y * slider.Value;
            }
        }
    }
}
