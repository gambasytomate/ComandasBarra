using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ComponentesGC;


public partial class CampoBusqueda : UserControl
{
    public CampoBusqueda()
    {
        InitializeComponent();
    }

    
    public static readonly DependencyProperty TextoProperty =
        DependencyProperty.Register(nameof(Texto), typeof(string), typeof(CampoBusqueda),
            new FrameworkPropertyMetadata("", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public string Texto
    {
        get { return (string)GetValue(TextoProperty); }
        set { SetValue(TextoProperty, value); }
    }

    // TEXTO MARCADOR
    // El texto gris de ayuda que se ve con el campo vacío.
    public static readonly DependencyProperty TextoMarcadorProperty =
        DependencyProperty.Register(nameof(TextoMarcador), typeof(string), typeof(CampoBusqueda),
            new PropertyMetadata("Buscar…"));

    public string TextoMarcador
    {
        get { return (string)GetValue(TextoMarcadorProperty); }
        set { SetValue(TextoMarcadorProperty, value); }
    }

    // COMANDO
    // Lo pone quien usa el control. Así sirve para cualquier búsqueda sin tocarlo por dentro.
    public static readonly DependencyProperty BuscarCommandProperty =
        DependencyProperty.Register(nameof(BuscarCommand), typeof(ICommand), typeof(CampoBusqueda),
            new PropertyMetadata(default(ICommand)));

    public ICommand BuscarCommand
    {
        get { return (ICommand)GetValue(BuscarCommandProperty); }
        set { SetValue(BuscarCommandProperty, value); }
    }

    //EVENTO BUSCAR
    // Evento enrutado Bubble: sube por el árbol hasta la ventana.
    public static readonly RoutedEvent BuscarEvent =
        EventManager.RegisterRoutedEvent(nameof(Buscar), RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(CampoBusqueda));

    public event RoutedEventHandler Buscar
    {
        add { AddHandler(BuscarEvent, value); }
        remove { RemoveHandler(BuscarEvent, value); }
    }

    // FUNCIONAMIENTO INTERNO
    // Tecla pulsada en la caja: si es Intro, buscar.
    private void Caja_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        LanzarBusqueda();
        e.Handled = true;   // Intro ya está atendido: que no siga subiendo a otros controles
    }

    // Botón X: borra el texto, busca otra vez (así se quita el filtro)
    // y devuelve el cursor a la caja.
    private void Borrar_Click(object sender, RoutedEventArgs e)
    {
        Texto = "";
        LanzarBusqueda();
        Caja.Focus();
    }

    private void LanzarBusqueda()
    {
        // 1) Avisa con el evento
        RaiseEvent(new RoutedEventArgs(BuscarEvent));

        // 2) Ejecuta el comando, solo si hay uno asignado y se puede ejecutar
        if (BuscarCommand != null && BuscarCommand.CanExecute(Texto))
            BuscarCommand.Execute(Texto);
    }
}