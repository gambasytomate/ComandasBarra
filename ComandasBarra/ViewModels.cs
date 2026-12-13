using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;


namespace ComandasBarra.ViewModels
{
    

    namespace ComandasBarra.ViewModels
    {

        //INTFRAESTRUCTURA
        // Clase base: avisa a la pantalla cuando una propiedad cambia (INotifyPropertyChanged).
        public abstract class ObservableObject : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;

            // [CallerMemberName] rellena solo el nombre de la propiedad que lo llama.
            protected void OnPropertyChanged([CallerMemberName] string nombre = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
            }
        }

        // Un comando sencillo: guarda un método y lo ejecuta cuando se lo piden.
        public class RelayCommand : ICommand
        {
            private readonly Action _accion;

            public RelayCommand(Action accion)
            {
                _accion = accion;
            }

            // Este comando siempre se puede ejecutar, así que nunca avisa de cambios.
            public event EventHandler CanExecuteChanged
            {
                add { }
                remove { }
            }

            public bool CanExecute(object parametro)
            {
                return true;
            }

            public void Execute(object parametro)
            {
                _accion();
            }
        }

        //DATOS
        namespace ComandasBarra.ViewModels
        {
            // Una categoría de la carta: nombre y color.
            public class Categoria
            {
                public string Nombre { get; }
                public Brush Pincel { get; }

                public Categoria(string nombre, string colorHex)
                {
                    Nombre = nombre;

                    SolidColorBrush pincel = (SolidColorBrush)new BrushConverter().ConvertFromString(colorHex);
                    pincel.Freeze();   // un pincel congelado es más rápido y no se puede modificar
                    Pincel = pincel;
                }
            }

            // Una línea de la comanda: "2 × 1,30 €" y su importe.
            public class LineaComanda
            {
                private static readonly CultureInfo Espana = new CultureInfo("es-ES");

                public ImageSource Imagen { get; }
                public string Nombre { get; }
                public string Detalle { get; }
                public decimal Importe { get; }

                public LineaComanda(ProductoViewModel producto)
                {
                    Imagen = producto.Imagen;
                    Nombre = producto.Nombre;
                    Detalle = producto.Cantidad + " × " + producto.Precio.ToString("C", Espana);
                    Importe = producto.Subtotal;
                }
            }

            // Lo que se guarda en el archivo JSON para recuperar la comanda al volver a abrir.
            public class EstadoComanda
            {
                public int Comensales { get; set; } = 1;
                public Dictionary<string, int> Cantidades { get; set; } = new Dictionary<string, int>();
                public List<string> Registro { get; set; } = new List<string>();
            }

            // Lee y escribe el archivo %AppData%\ComandasBarra\estado.json
            public static class AlmacenEstado
            {
                private static readonly string Ruta = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "ComandasBarra", "estado.json");

                // Devuelve null si no hay archivo o si está dañado: la app arranca con la comanda vacía.
                public static EstadoComanda Cargar()
                {
                    try
                    {
                        if (!File.Exists(Ruta)) return null;

                        string json = File.ReadAllText(Ruta);
                        return JsonSerializer.Deserialize<EstadoComanda>(json);
                    }
                    catch (Exception)
                    {
                        return null;   // archivo dañado: lo ignoramos
                    }
                }

                public static void Guardar(EstadoComanda estado)
                {
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(Ruta));
                        File.WriteAllText(Ruta, JsonSerializer.Serialize(estado));
                    }
                    catch (Exception)
                    {
                        // Si no se puede guardar, no queremos que falle al cerrar la ventana.
                    }
                }
            }
        }

        //PRODUCTOS VIEWMODEL
        
        namespace ComandasBarra.ViewModels
        {
            // Un producto de la carta. Su Cantidad es lo único que cambia durante la comanda.
            public class ProductoViewModel : ObservableObject
            {
                public string Nombre { get; }
                public decimal Precio { get; }
                public Categoria Categoria { get; }
                public ImageSource Imagen { get; }

                public Brush ColorCategoria
                {
                    get { return Categoria.Pincel; }
                }

                private int _cantidad;
                public int Cantidad
                {
                    get { return _cantidad; }
                    set
                    {
                        if (_cantidad == value) return;
                        _cantidad = value;
                        OnPropertyChanged();
                        OnPropertyChanged(nameof(Subtotal));
                    }
                }

                public decimal Subtotal
                {
                    get { return Precio * Cantidad; }
                }

                public ProductoViewModel(string nombre, decimal precio, Categoria categoria, string archivoImagen)
                {
                    Nombre = nombre;
                    Precio = precio;
                    Categoria = categoria;
                    Imagen = new BitmapImage(new Uri("pack://application:,,,/Assets/Productos/" + archivoImagen));
                }

                // ¿Este producto encaja con lo buscado? Ignora mayúsculas y tildes ("cafe" encuentra "Café").
                public bool Coincide(string texto)
                {
                    if (string.IsNullOrWhiteSpace(texto)) return true;

                    texto = texto.Trim();
                    CompareInfo comparador = CultureInfo.InvariantCulture.CompareInfo;
                    CompareOptions opciones = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

                    return comparador.IndexOf(Nombre, texto, opciones) >= 0
                        || comparador.IndexOf(Categoria.Nombre, texto, opciones) >= 0;
                }
            }
        }

        //MAINVIEWMODELS
        namespace ComandasBarra.ViewModels
        {
            public class MainViewModel : ObservableObject
            {
                private const int MaximoPorProducto = 20;   // el mismo máximo que la tarjeta
                private const int MaximoComensales = 12;

                // ---------- Datos que muestra la pantalla ----------
                public List<Categoria> Categorias { get; }
                public ObservableCollection<ProductoViewModel> Productos { get; }
                public ICollectionView Carta { get; }                    // la lista de productos, ya filtrable
                public ObservableCollection<LineaComanda> Lineas { get; } = new ObservableCollection<LineaComanda>();
                public ObservableCollection<string> Registro { get; } = new ObservableCollection<string>();
                public ICommand BuscarCommand { get; }

                private string _busqueda = "";
                public string Busqueda
                {
                    get { return _busqueda; }
                    set { _busqueda = value; OnPropertyChanged(); }
                }

                private string _filtro = "";          // el texto que se aplicó al pulsar Intro

                private string _resultadosTexto = "";
                public string ResultadosTexto
                {
                    get { return _resultadosTexto; }
                    set { _resultadosTexto = value; OnPropertyChanged(); }
                }

                private int _comensales = 1;
                public int Comensales
                {
                    get { return _comensales; }
                    set { _comensales = value; OnPropertyChanged(); }
                }

                private decimal _total;
                public decimal Total
                {
                    get { return _total; }
                    set { _total = value; OnPropertyChanged(); }
                }

                private int _unidades;
                public int Unidades
                {
                    get { return _unidades; }
                    set { _unidades = value; OnPropertyChanged(); }
                }

                // ---------- Constructor ---------- AQUÍ SE PUEDEN MODIFICAR LOS PRODUCTOS
                public MainViewModel()
                {
                    Categoria bebidas = new Categoria("Bebidas", "#0F6CBD");
                    Categoria tostadas = new Categoria("Tostadas", "#E8891D");
                    Categoria bocadillos = new Categoria("Bocadillos", "#1E9E6A");
                    Categoria dulces = new Categoria("Dulces", "#D6246E");
                    Categorias = new List<Categoria> { bebidas, tostadas, bocadillos, dulces };

                    // Los 12 productos en UNA sola lista: por eso la carta no repite XAML.
                    Productos = new ObservableCollection<ProductoViewModel>
            {
                new ProductoViewModel("Café solo",             1.10m, bebidas,    "cafe-solo.jpg"),
                new ProductoViewModel("Café con leche",        1.30m, bebidas,    "cafe-con-leche.jpg"),
                new ProductoViewModel("Chocolate caliente",    1.60m, bebidas,    "chocolate-caliente.jpg"),
                new ProductoViewModel("Zumo de naranja",       2.00m, bebidas,    "zumo-de-naranja.jpg"),
                new ProductoViewModel("Agua mineral",          0.80m, bebidas,    "agua-mineral.jpg"),
                new ProductoViewModel("Tostada con tomate",    1.80m, tostadas,   "tostada-con-tomate.jpg"),
                new ProductoViewModel("Mollete con aceite",    1.50m, tostadas,   "mollete-con-aceite.jpg"),
                new ProductoViewModel("Bocadillo de jamón",    3.20m, bocadillos, "bocadillo-de-jamon.jpg"),
                new ProductoViewModel("Bocadillo de tortilla", 2.80m, bocadillos, "bocadillo-de-tortilla.jpg"),
                new ProductoViewModel("Croissant",             1.50m, dulces,     "croissant.jpg"),
                new ProductoViewModel("Magdalena",             1.20m, dulces,     "magdalena.jpg"),
                new ProductoViewModel("Tarta de chocolate",    2.50m, dulces,     "tarta-de-chocolate.jpg"),
            };

                    // Cuando cambie la Cantidad de cualquier producto, recogemos la comanda.
                    foreach (ProductoViewModel p in Productos)
                        p.PropertyChanged += Producto_PropertyChanged;

                    // La "vista" permite filtrar sin tocar la lista (así no se pierden las cantidades).
                    Carta = CollectionViewSource.GetDefaultView(Productos);
                    Carta.Filter = FiltrarProducto;

                    BuscarCommand = new RelayCommand(Buscar);

                    CargarEstado();
                    ActualizarComanda();
                }

                // Búsqueda ----------
                private bool FiltrarProducto(object objeto)
                {
                    ProductoViewModel producto = (ProductoViewModel)objeto;
                    return producto.Coincide(_filtro);
                }

                // Es el método que ejecuta BuscarCommand (Intro o la X del CampoBusqueda).
                private void Buscar()
                {
                    _filtro = Busqueda ?? "";
                    Carta.Refresh();

                    if (string.IsNullOrWhiteSpace(_filtro))
                    {
                        ResultadosTexto = "";
                    }
                    else
                    {
                        int encontrados = Carta.Cast<object>().Count();
                        ResultadosTexto = encontrados + " resultado(s) para «" + _filtro.Trim() + "»";
                    }
                }

                // ---------- Comanda ----------
                private void Producto_PropertyChanged(object sender, PropertyChangedEventArgs e)
                {
                    if (e.PropertyName == nameof(ProductoViewModel.Cantidad))
                        ActualizarComanda();
                }

                // Reconstruye las líneas y los totales a partir de las cantidades.
                private void ActualizarComanda()
                {
                    Lineas.Clear();
                    decimal total = 0;
                    int unidades = 0;

                    foreach (ProductoViewModel p in Productos)
                    {
                        if (p.Cantidad > 0)
                        {
                            Lineas.Add(new LineaComanda(p));
                            total += p.Subtotal;
                            unidades += p.Cantidad;
                        }
                    }

                    Total = total;
                    Unidades = unidades;
                }

                // Vacía la comanda. El selector de comensales lo reinicia la ventana con Reiniciar().
                public void NuevaComanda()
                {
                    foreach (ProductoViewModel p in Productos)
                        p.Cantidad = 0;

                    Registro.Clear();
                }

                // ---------- Registro ----------
                public void Registrar(string producto, int anterior, int nuevo)
                {
                    string hora = DateTime.Now.ToString("HH:mm");
                    Registro.Insert(0, hora + " · " + producto + ": " + anterior + " → " + nuevo);
                }

                // ---------- Guardar y recuperar ----------
                public void GuardarEstado()
                {
                    EstadoComanda estado = new EstadoComanda();
                    estado.Comensales = Comensales;
                    estado.Registro = Registro.ToList();

                    foreach (ProductoViewModel p in Productos)
                        estado.Cantidades[p.Nombre] = p.Cantidad;

                    AlmacenEstado.Guardar(estado);
                }

                private void CargarEstado()
                {
                    EstadoComanda estado = AlmacenEstado.Cargar();
                    if (estado == null) return;   // no había archivo, o estaba dañado

                    // Math.Clamp evita valores absurdos si alguien editó el archivo a mano.
                    Comensales = Math.Clamp(estado.Comensales, 1, MaximoComensales);

                    if (estado.Cantidades != null)
                    {
                        foreach (ProductoViewModel p in Productos)
                        {
                            int cantidad;
                            if (estado.Cantidades.TryGetValue(p.Nombre, out cantidad))
                                p.Cantidad = Math.Clamp(cantidad, 0, MaximoPorProducto);
                        }
                    }

                    if (estado.Registro != null)
                    {
                        foreach (string linea in estado.Registro)
                            Registro.Add(linea);
                    }
                }
            }
        }






    }
}
