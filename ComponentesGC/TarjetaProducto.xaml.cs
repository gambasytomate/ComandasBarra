using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ComponentesGC
{
    /// <summary>
    /// Lógica de interacción para TarjetasComida.xaml
    /// </summary>
    public partial class TarjetaProducto : UserControl
    {
        public TarjetaProducto()
        {
            InitializeComponent();
        }
        [Category("Producto")]
        [Description("Nombre que se muestra en la tarjeta")]
        public string Nombre
        {
            get { return (string)GetValue(NombreProperty); }
            set { SetValue(NombreProperty, value); }
        }
        public static readonly DependencyProperty NombreProperty =
            DependencyProperty.Register(nameof(Nombre), typeof(string), typeof(TarjetaProducto),
                new PropertyMetadata("Producto"));

        //PRECIO
        [Category("Producto")]
        [Description("Precio en euros. Nunca negativo")]
        public decimal Precio
        {
            get { return (decimal)GetValue(PrecioProperty); }
            set { SetValue(PrecioProperty, value); }
        }

        public static readonly DependencyProperty PrecioProperty =
            DependencyProperty.Register(nameof(Precio), typeof(decimal), typeof(TarjetaProducto),
                new PropertyMetadata(0m, AlCambiarPrecioOCantidad),
                PrecioEsValido);

        private static bool PrecioEsValido(object valor)
        {
            return (decimal)valor >= 0m;
        }

        //Colot categoria
        [Category("Producto")]
        [Description("Color de la categoría del producto.")]
        public Brush ColorCategoria
        {
            get { return (Brush)GetValue(ColorCategoriaProperty); }
            set { SetValue(ColorCategoriaProperty, value); }
        }

        public static readonly DependencyProperty ColorCategoriaProperty =
            DependencyProperty.Register(nameof(ColorCategoria), typeof(Brush), typeof(TarjetaProducto),
                new PropertyMetadata(Brushes.Gray, AlCambiarPrecioOCantidad));

        //Imagen
        [Category("Producto")]
        [Description("Foto del producto. Sin foto se ve un fondo neutro.")]
        public ImageSource Imagen
        {
            get { return (ImageSource)GetValue(ImagenProperty); }
            set { SetValue(ImagenProperty, value); }
        }

        public static readonly DependencyProperty ImagenProperty =
            DependencyProperty.Register(nameof(Imagen), typeof(ImageSource), typeof(TarjetaProducto),
                new PropertyMetadata(default(ImageSource), AlCambiarImagen));

        private static void AlCambiarImagen(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            TarjetaProducto t = (TarjetaProducto)d;

            if (e.NewValue is ImageSource imagen)
                t.foto.Background = new ImageBrush(imagen) { Stretch = Stretch.UniformToFill };
            else
                t.foto.Background = null;   // sin foto: se ve el fondo neutro de detrás
        }

        //Cantidad
        [Category("Pedido")]
        [Description("Unidades pedidas. Es la cantidad del selector interno.")]
        public int Cantidad
        {
            get { return (int)GetValue(CantidadProperty); }
            set { SetValue(CantidadProperty, value); }
        }

        public static readonly DependencyProperty CantidadProperty =
            DependencyProperty.Register(nameof(Cantidad), typeof(int), typeof(TarjetaProducto),
                new FrameworkPropertyMetadata(0,
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,   // TwoWay por defecto
                    AlCambiarPrecioOCantidad));

        //lectura de subtotal
        //la llave privada es la unica que puede escribir

        private static readonly DependencyPropertyKey SubtotalPropertyKey =
            DependencyProperty.RegisterReadOnly(nameof(Subtotal), typeof(decimal), typeof(TarjetaProducto),
                new PropertyMetadata(0m));

        public static readonly DependencyProperty SubtotalProperty = SubtotalPropertyKey.DependencyProperty;

        [Category("Pedido")]
        [Description("Precio × Valor. Solo lectura.")]
        public decimal Subtotal
        {
            get { return (decimal)GetValue(SubtotalProperty); }   // sin set: es de solo lectura
        }

        //Callbacks
        //Cuando cambia el precio,cantidad o categoría se ejecuta
        private static void AlCambiarPrecioOCantidad(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            TarjetaProducto t = (TarjetaProducto)d;
            t.SetValue(SubtotalPropertyKey, t.Precio * t.Cantidad);   // Subtotal siempre al día
            t.ActualizarAspecto();
        }

        private void ActualizarAspecto()
        {
            bool pedida = Cantidad > 0;

            marco.BorderBrush = pedida ? ColorCategoria : Brushes.Gainsboro;
            insignia.Visibility = pedida ? Visibility.Visible : Visibility.Collapsed;
            textoSubtotal.Visibility = pedida ? Visibility.Visible : Visibility.Collapsed;
        }




    }
}
