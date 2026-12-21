using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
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
        private readonly SubjectStep[] revealSteps;
        private readonly Dictionary<Slider, double> sliderSettings;
        private readonly Dictionary<Slider, System.Windows.Shapes.Path> growthWedges = new();
        private int TotalSteps => revealSteps.Length * 4;
        private int visibleStepCount;
        private bool isStepAnimating;
        private Storyboard? activeStoryboard;
        private string WindowSettingsPath => System.IO.Path.Combine(
            System.IO.Path.GetDirectoryName(settingsPath)!, "window.json");

        private sealed record WindowPlacement(double Left, double Top, double Width, double Height, bool Maximized);
        private sealed record SubjectStep(UIElement Wedge, UIElement Label, Ellipse Circle,
            Slider MarkerSlider, Slider RadiusSlider);

        public MainWindow()
        {
            InitializeComponent();
            revealSteps =
            [
                new(MathematicsWedge, MathematicsTextBlock, MathematicsCircle, MathematicsSlider, MathematicsGrowthSlider),
                new(ComputerScienceWedge, ComputerScienceTextBlock, ComputerScienceCircle, ComputerScienceSlider, ComputerScienceGrowthSlider),
                new(LanguageWedge, LanguageTextBlock, LanguageCircle, LanguageSlider, LanguageGrowthSlider),
                new(LawWedge, LawTextBlock, LawCircle, LawSlider, LawGrowthSlider),
                new(BiologyWedge, BiologyTextBlock, BiologyCircle, BiologySlider, BiologyGrowthSlider),
                new(EconomicsWedge, EconomicsTextBlock, EconomicsCircle, EconomicsSlider, EconomicsGrowthSlider),
                new(HistoryWedge, HistoryTextBlock, HistoryCircle, HistorySlider, HistoryGrowthSlider),
                new(GeographyWedge, GeographyTextBlock, GeographyCircle, GeographySlider, GeographyGrowthSlider),
                new(CraftAndTradeWedge, CraftAndTradeTextBlock, CraftAndTradeCircle, CraftAndTradeSlider, CraftAndTradeGrowthSlider),
                new(MusicAndVisualsWedge, MusicAndVisualsTextBlock, MusicAndVisualsCircle, MusicAndVisualsSlider, MusicAndVisualsGrowthSlider)
            ];
            LoadWindowSettings();
            StateChanged += (_, _) =>
            {
                if (WindowState != WindowState.Minimized)
                    restoreMaximized = WindowState == WindowState.Maximized;
            };
            defaultSliderValues = controllers.Children.OfType<Slider>()
                .ToDictionary(slider => slider, slider => slider.Value);
            LoadSliderSettings();
            sliderSettings = defaultSliderValues.Keys.ToDictionary(slider => slider, slider => slider.Value);
            foreach (var slider in defaultSliderValues.Keys)
                slider.Value = slider.Minimum;
            foreach (var slider in defaultSliderValues.Keys)
                slider.ValueChanged += (_, _) =>
                {
                    if (isStepAnimating)
                        return;
                    sliderSettings[slider] = slider.Value;
                    SaveSettingsButton.IsEnabled = true;
                };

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

        private void Next_Click(object sender, RoutedEventArgs e) => AnimateStep(forward: true);

        private void Back_Click(object sender, RoutedEventArgs e) => AnimateStep(forward: false);

        private void SkipAnimations_Click(object sender, RoutedEventArgs e)
        {
            isStepAnimating = true;
            var storyboard = activeStoryboard;
            // Invalidate pending completion callbacks before removing the animation.
            activeStoryboard = null;
            storyboard?.Remove(this);

            static void Finish(UIElement element, DependencyProperty property, double value)
            {
                element.BeginAnimation(property, null);
                element.SetValue(property, value);
            }

            foreach (var subject in revealSteps)
            {
                Finish(subject.Wedge, OpacityProperty, 1);
                Finish(subject.Label, OpacityProperty, 1);
                Finish(subject.Circle, OpacityProperty, 1);
                Finish(subject.MarkerSlider, Slider.ValueProperty, sliderSettings[subject.MarkerSlider]);
                Finish(subject.RadiusSlider, Slider.ValueProperty, sliderSettings[subject.RadiusSlider]);
                Finish(growthWedges[subject.RadiusSlider], OpacityProperty, 1);
            }

            visibleStepCount = TotalSteps;
            isStepAnimating = false;
            UpdateNavigation();
        }

        private void UpdateNavigation()
        {
            BackButton.IsEnabled = !isStepAnimating && visibleStepCount > 0;
            NextButton.IsEnabled = !isStepAnimating && visibleStepCount < TotalSteps;
            SkipAnimationsButton.IsEnabled = isStepAnimating || visibleStepCount < TotalSteps;
            foreach (var slider in defaultSliderValues.Keys)
                slider.IsEnabled = !isStepAnimating;
        }

        private void AnimateStep(bool forward)
        {
            if (isStepAnimating || (forward ? visibleStepCount == TotalSteps : visibleStepCount == 0))
                return;

            isStepAnimating = true;
            int stepIndex = forward ? visibleStepCount : visibleStepCount - 1;
            var storyboard = new Storyboard();
            var finalValues = new List<(UIElement Element, DependencyProperty Property, double Value)>();
            void Animate(UIElement element, DependencyProperty property, double target)
            {
                var animation = new DoubleAnimation
                {
                    From = (double)element.GetValue(property),
                    To = target,
                    Duration = TimeSpan.FromSeconds(
                        stepIndex < revealSteps.Length || (stepIndex - revealSteps.Length) % 3 == 0 ? 0.5 : 1)
                };
                Storyboard.SetTarget(animation, element);
                Storyboard.SetTargetProperty(animation, new PropertyPath(property));
                storyboard.Children.Add(animation);
                finalValues.Add((element, property, target));
            }

            if (stepIndex < revealSteps.Length)
            {
                var subject = revealSteps[stepIndex];
                Animate(subject.Wedge, OpacityProperty, forward ? 1 : 0);
                Animate(subject.Label, OpacityProperty, forward ? 1 : 0);
            }
            else
            {
                int detailIndex = stepIndex - revealSteps.Length;
                var subject = revealSteps[detailIndex / 3];
                switch (detailIndex % 3)
                {
                    case 0:
                        if (forward)
                            subject.MarkerSlider.Value = subject.MarkerSlider.Minimum;
                        Animate(subject.Circle, OpacityProperty, forward ? 1 : 0);
                        break;
                    case 1:
                        Animate(subject.MarkerSlider, Slider.ValueProperty,
                            forward ? sliderSettings[subject.MarkerSlider] : subject.MarkerSlider.Minimum);
                        break;
                    case 2:
                        if (forward)
                            subject.RadiusSlider.Value = subject.RadiusSlider.Minimum;
                        Animate(growthWedges[subject.RadiusSlider], OpacityProperty, forward ? 1 : 0);
                        Animate(subject.RadiusSlider, Slider.ValueProperty,
                            forward ? sliderSettings[subject.RadiusSlider] : subject.RadiusSlider.Minimum);
                        break;
                }
            }

            activeStoryboard = storyboard;
            UpdateNavigation();
            bool completionHandled = false;
            storyboard.Completed += (_, _) =>
            {
                // Removing the storyboard can trigger another completion notification.
                // Commit each navigation step only once.
                if (completionHandled || activeStoryboard != storyboard)
                    return;
                completionHandled = true;

                foreach (var (element, property, value) in finalValues)
                    element.SetValue(property, value);
                activeStoryboard = null;
                storyboard.Remove(this);
                visibleStepCount += forward ? 1 : -1;
                isStepAnimating = false;
                UpdateNavigation();
            };
            storyboard.Begin(this, isControllable: true);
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
                // Playback positions are temporary; save the intended destinations.
                var values = sliderSettings.ToDictionary(pair => pair.Key.Name, pair => pair.Value);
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
            if (isStepAnimating)
                return;
            savedMessageTimer.Stop();
            foreach (var (slider, value) in defaultSliderValues)
            {
                sliderSettings[slider] = value;
                slider.Value = value;
            }

            SaveSettingsButton.IsEnabled = true;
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
            growthWedges.Add(slider, wedge);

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
