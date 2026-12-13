using ComandasBarra.ViewModels;
using ComandasBarra.ViewModels.ComandasBarra.ViewModels.ComandasBarra.ViewModels;
using ComponentesGC;
using System.ComponentModel;
using System.Windows;

namespace ComandasBarra
{
    public partial class MainWindow : Window
    {
        // El ViewModel: aquí viven los datos y la lógica. La ventana solo los muestra.
        private readonly MainViewModel _vm = new MainViewModel();

        public MainWindow()
        {
            InitializeComponent();

            // UN ÚNICO manejador para toda la carta: el evento CantidadCambiada
            // "sube" (Bubble) desde cada selector hasta la lista que contiene las tarjetas.
            ListaCarta.AddHandler(SelectorCantidad.CantidadCambiadaEvent,
                                  new RoutedPropertyChangedEventHandler<int>(Carta_CantidadCambiada));

            DataContext = _vm;
        }

        private void Carta_CantidadCambiada(object sender, RoutedPropertyChangedEventArgs<int> e)
        {
            // Solo registramos lo que pulsa el camarero. Los cambios que llegan por Binding
            // (filtrar, "Nueva comanda", recuperar la comanda) traen PorUsuario = false.
            CantidadCambiadaEventArgs datos = e as CantidadCambiadaEventArgs;
            if (datos == null || !datos.PorUsuario) return;

            // El DataContext del selector que lanzó el evento es su producto.
            FrameworkElement origen = e.OriginalSource as FrameworkElement;
            ProductoViewModel producto = origen?.DataContext as ProductoViewModel;
            if (producto == null) return;

            _vm.Registrar(producto.Nombre, e.OldValue, e.NewValue);
        }

        private void NuevaComanda_Click(object sender, RoutedEventArgs e)
        {
            _vm.NuevaComanda();                // vacía cantidades y registro
            SelectorComensales.Reiniciar();    // vuelve al mínimo (1), como pide el PDF
        }

        // Al cerrar la ventana se guarda la comanda en curso
        private void Window_Closing(object sender, CancelEventArgs e)
        {
            _vm.GuardarEstado();
        }
    }
}