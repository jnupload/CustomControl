using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace WPFExtention
{
    public class CustomConverter : IValueConverter
    {
        public CustomConverter(Func<object, object> ConvertDelegate, Func<object, object> ConvertBackDelegate = null)
        {
            this.ConvertDelegate = ConvertDelegate;
            this.ConvertBackDelegate = ConvertBackDelegate;
            hasParameter = false;
        }

        public CustomConverter(Func<object, object, object> ConvertDelegate, Func<object, object, object> ConvertBackDelegate = null)
        {
            this.ConvertDelegate2 = ConvertDelegate;
            this.ConvertBackDelegate2 = ConvertBackDelegate;
            hasParameter = true;
        }

        private bool hasParameter;

        private Func<object, object> ConvertDelegate;
        private Func<object, object> ConvertBackDelegate;

        private Func<object, object, object> ConvertDelegate2;
        private Func<object, object, object> ConvertBackDelegate2;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (hasParameter)
            {
                return ConvertDelegate2(value, parameter);
            }
            return ConvertDelegate(value);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (hasParameter)
            {
                return ConvertBackDelegate2 is null ? null : ConvertBackDelegate2(value, parameter);
            }
            return ConvertBackDelegate is null ? null : ConvertBackDelegate(value);
        }
    }
}
