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
    /// Lógica de interacción para SelectorCantidad.xaml
    /// </summary>
    public partial class SelectorCantidad : UserControl
    {
        private bool _cambioPorUsuario;

        public SelectorCantidad()
        {
            InitializeComponent();
            ActualizarBotones();
        }
        // PROPIEDAD MINIMO
        public int Minimo
        {
            get { return (int)GetValue(MinimoProperty); }
            set { SetValue(MinimoProperty, value); }
        }

        public static readonly DependencyProperty MinimoProperty =
            DependencyProperty.Register(nameof(Minimo), typeof(int), typeof(SelectorCantidad),
                new FrameworkPropertyMetadata(0, AlCambiarLimite));

        // PROPIEDAD MAXIMO
        public int Maximo
        {
            get { return (int)GetValue(MaximoProperty); }
            set { SetValue(MaximoProperty, value); }
        }
        public static readonly DependencyProperty MaximoProperty =
            DependencyProperty.Register(nameof(Maximo), typeof(int), typeof(SelectorCantidad),
                new FrameworkPropertyMetadata(10, AlCambiarLimite),  // CAMBIO: defecto 10 y sin coerce
                MaximoEsValido);

        // PROPIEDAD CANTIDAD
        public int Valor
        {
            get { return (int)GetValue(ValorProperty); }
            set { SetValue(ValorProperty, value); }
        }

        public static readonly DependencyProperty ValorProperty =
            DependencyProperty.Register(nameof(Valor), typeof(int), typeof(SelectorCantidad),
                new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                    AlCambiarCantidad, CorregirCantidad));

        // VALIDAR MAXIMO
        private static bool MaximoEsValido(object valor)
        {
            return (int)valor>0;
        }

        // VALIDAR MINIMO
        private static object MinimoEsValido(object valor)
        {
            return (int)valor>=0;
        }

        // CUANDO CAMBIAN LOS LIMITES
        private static void AlCambiarLimite(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            SelectorCantidad c = (SelectorCantidad)d;
            c.CoerceValue(ValorProperty);
            c.ActualizarBotones();
        }

        // CUANDO CAMBIA LA CANTIDAD
        private static void AlCambiarCantidad(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            SelectorCantidad c = (SelectorCantidad)d;
            c.ActualizarBotones();

            c.RaiseEvent(new CantidadCambiadaEventArgs((int)e.OldValue, (int)e.NewValue, c._cambioPorUsuario));

        }
        private void ActualizarBotones()
        {
            btnSumar.IsEnabled = Valor < Maximo;
            btnRestar.IsEnabled = Valor > Minimo;
        }

        // VALIDAR CANTIDAD
        private static object CorregirCantidad(DependencyObject d, object baseValue)
        {
            SelectorCantidad c = (SelectorCantidad)d;
            int valor = (int)baseValue;

            if (valor < c.Minimo) return c.Minimo;
            if (valor > c.Maximo) return c.Maximo;
            return valor;
        }

        // BOTON SUMAR
        private void BtnSumar_Click(object sender, RoutedEventArgs e)
        {
            _cambioPorUsuario = true;
            Valor++;
            _cambioPorUsuario = false;

        }

        // BOTON RESTAR
        private void BtnRestar_Click(object sender, RoutedEventArgs e)
        {
            _cambioPorUsuario = true;
            Valor--;
            _cambioPorUsuario = false;

        }

        //REINICIAR
        public void Reiniciar()
        {
            Valor = Minimo;
        }

        //SNIPE DEL PROFE
        public static readonly RoutedEvent CantidadCambiadaEvent =
            EventManager.RegisterRoutedEvent(
                name: nameof(CantidadCambiada),
                routingStrategy: RoutingStrategy.Bubble,
                handlerType: typeof(RoutedPropertyChangedEventHandler<int>), 
                ownerType: typeof(SelectorCantidad));

        
        public event RoutedPropertyChangedEventHandler<int> CantidadCambiada
        {
            add { AddHandler(CantidadCambiadaEvent, value); }
            remove { RemoveHandler(CantidadCambiadaEvent, value); }
        }
    }
    public class CantidadCambiadaEventArgs : RoutedPropertyChangedEventArgs<int>
    {
        public bool PorUsuario { get; }

        public CantidadCambiadaEventArgs(int valorAnterior, int valorNuevo, bool porUsuario)
            : base(valorAnterior, valorNuevo, SelectorCantidad.CantidadCambiadaEvent)
        {
            PorUsuario = porUsuario;
        }
    }
}
