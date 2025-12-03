using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace WPFExtention
{
    public class Validation
    {
        private static Dictionary<DependencyObject, bool> IsInited = new Dictionary<DependencyObject, bool>();

        public static bool GetHasError(DependencyObject obj)
        {
            return (bool)obj.GetValue(HasErrorProperty);
        }

        public static void SetHasError(DependencyObject obj, bool value)
        {
            obj.SetValue(HasErrorProperty, value);
        }

        public static readonly DependencyProperty HasErrorProperty =
            DependencyProperty.RegisterAttached("HasError", typeof(bool), typeof(Validation), new PropertyMetadata(false, null, CoerceHasError));

        private static object CoerceHasError(DependencyObject d, object baseValue)
        {
            if (DesignerProperties.GetIsInDesignMode(d))
                return DependencyProperty.UnsetValue;

            if (!IsInited.ContainsKey(d))
            {
                var tbx = d as TextBox;
                if (tbx == null)
                    return DependencyProperty.UnsetValue;
                tbx.TextChanged += TargetTextChanged;
                IsInited.Add(tbx, true);
            }

            return baseValue;
        }

        private static void TargetTextChanged(object sender, TextChangedEventArgs e)
        {
            var tbx = e.Source as TextBox;
            bool _hasErr = System.Windows.Controls.Validation.GetHasError(tbx);
            SetHasError(tbx,_hasErr);
        }
    }
}
