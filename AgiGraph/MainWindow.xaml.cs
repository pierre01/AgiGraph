using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AgiGraph
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();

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

        private void ConnectGrowthSlider(Slider slider, Path originalWedge)
        {
            // Preserve RGB and set only the new layer's alpha to 50% (128/255).
            var color = ((SolidColorBrush)originalWedge.Fill).Color;
            color.A = 128;
            var scale = new ScaleTransform(slider.Value, slider.Value, 200, 200);
            var transforms = new TransformGroup();
            transforms.Children.Add(scale);
            transforms.Children.Add(originalWedge.RenderTransform.Clone());

            var wedge = new Path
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
            Chart.SizeChanged += (_, _) => UpdatePosition();

            void UpdatePosition()
            {
                if (Chart.ActualHeight == 0)
                    return;

                // Undo the uniform Viewbox scale so each step moves one WPF pixel.
                double scale = canvas.TransformToAncestor(Chart)
                    .TransformBounds(new Rect(0, 0, 1, 1)).Width;
                if (scale == 0)
                    return;

                double distance = slider.Value / scale;
                offset.X = direction.X * distance;
                offset.Y = direction.Y * distance;
            }
        }
    }
}
