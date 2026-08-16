using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace InventarioRepuestos.Converters
{
    // Un Converter es una pieza intermedia entre el ViewModel y el XAML, para
    // cuando el TIPO de dato que tienes (bool) no coincide con el tipo que el
    // control necesita (Visibility). Sin este Converter, no podrías conectar
    // "EsEfectivo" (bool) directamente a "Visibility" (un enum de WPF con
    // valores Visible/Collapsed/Hidden) - hacen falta reglas de conversión.
    public class BoolToVisibilityConverter : IValueConverter
    {
        // Se ejecuta cuando el ViewModel -> View (la dirección normal de lectura)
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool esVisible = value is bool b && b;
            return esVisible ? Visibility.Visible : Visibility.Collapsed;
        }

        // Se ejecuta si algún día quisieras la dirección contraria (View -> ViewModel).
        // No la necesitamos aquí (Visibility nunca se edita desde la pantalla),
        // pero el compilador exige implementarla igual, por el contrato de IValueConverter.
        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}