using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace WPFExtention
{
    public class CustomMultiConvers : IMultiValueConverter
    {
        public CustomMultiConvers(Func<object[], object> ConvertDelegate, Func<object, object[]> ConvertBackDelegate = null)
        {
            this.ConvertDelegate = ConvertDelegate;
            this.ConvertBackDelegate = ConvertBackDelegate;
        }

        private Func<object[], object> ConvertDelegate;
        private Func<object, object[]> ConvertBackDelegate;

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            return ConvertDelegate(values);
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            return ConvertBackDelegate is null ? null : ConvertBackDelegate(value);
        }
    }
}
