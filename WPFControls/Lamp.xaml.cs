using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace WPFControls
{
    /// <summary>
    /// Lamp.xaml 的交互逻辑
    /// </summary>
    public partial class Lamp : UserControl, IValueConverter
    {
        public Lamp()
        {
            InitializeComponent();
            MainEllipse.DataContext = this;
            BindingOperations.SetBinding(this, Lamp.LampBrushProperty, new Binding(Lamp.IsLampOnProperty.Name) { Source = this, Converter = this, Mode = BindingMode.OneWay });
        }


        private static RadialGradientBrush green = new RadialGradientBrush(new GradientStopCollection() {
            new GradientStop(System.Windows.Media.Color.FromArgb(0xFF,0x41,0xEE,0x1C),1),
            new GradientStop(System.Windows.Media.Color.FromArgb(0xFF,0xDF,0xFF,0xD9),0)
        });

        private static RadialGradientBrush red = new RadialGradientBrush(new GradientStopCollection() {
            new GradientStop(System.Windows.Media.Color.FromArgb(0xFF,0xF9,0x21,0x21),1),
            new GradientStop(System.Windows.Media.Color.FromArgb(0xFF,0xFC,0xCA,0xCA),0)
        });

        private static RadialGradientBrush yellow = new RadialGradientBrush(new GradientStopCollection() {
            new GradientStop(System.Windows.Media.Color.FromArgb(0xFF,0xF2,0xF3,0x18),1),
            new GradientStop(System.Windows.Media.Color.FromArgb(0xFF,0xFD,0xFF,0xD9),0)
        });

        private static RadialGradientBrush gray = new RadialGradientBrush(new GradientStopCollection() {
            new GradientStop(System.Windows.Media.Color.FromArgb(0xFF,0x79,0x79,0x79),1),
            new GradientStop(System.Windows.Media.Color.FromArgb(0xFF,0xD7,0xD7,0xD7),0)
        });

        public LampColor Color
        {
            get { return (LampColor)GetValue(ColorProperty); }
            set { SetValue(ColorProperty, value); }
        }

        // Using a DependencyProperty as the backing store for Color.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty ColorProperty =
            DependencyProperty.Register("Color", typeof(LampColor), typeof(Lamp), new PropertyMetadata(LampColor.Green, ColorChanged));

        private static void ColorChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var v = d as Lamp;
            v.IsLampOn = !v.IsLampOn;
            v.IsLampOn = !v.IsLampOn;
        }

        private Brush LampBrush
        {
            get { return (Brush)GetValue(LampBrushProperty); }
            set { SetValue(LampBrushProperty, value); }
        }

        // Using a DependencyProperty as the backing store for LampBrush.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty LampBrushProperty =
            DependencyProperty.Register("LampBrush", typeof(Brush), typeof(Lamp), new PropertyMetadata(gray));


        public bool IsLampOn
        {
            get { return (bool)GetValue(IsLampOnProperty); }
            set { SetValue(IsLampOnProperty, value); }
        }


        // Using a DependencyProperty as the backing store for IsLampOn.  This enables animation, styling, binding, etc...
        public static readonly DependencyProperty IsLampOnProperty =
            DependencyProperty.Register("IsLampOn", typeof(bool), typeof(Lamp), new PropertyMetadata(false));


        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (IsLampOn)
            {
                if (Color == LampColor.Green)
                {
                    return green;
                }
                else if (Color == LampColor.Red)
                {
                    return red;
                }
                else
                {
                    return yellow;
                }
            }
            else
            {
                return gray;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public enum LampColor
    {
        Green, Red, Yellow
    }

}
