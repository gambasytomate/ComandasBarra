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
    // PIEZAS BASE

    // cuando un dato cambia, avisa a la pantalla para que lo vuelva a leer.
    // Sin esto, cambiarías el total y la pantalla seguiría enseñando el viejo.
    public abstract class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        // [CallerMemberName] hace que C# ponga solo el nombre de la propiedad que llama.
        protected void OnPropertyChanged([CallerMemberName] string nombre = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nombre));
        }
    }

    // Es un adaptador, el buscador pide un "comando" y nosotros tenemos un método normal.
    // Esta clase convierte el método en comando.
    public class RelayCommand : ICommand
    {
        private readonly Action _accion;   // el método que hay que ejecutar

        public RelayCommand(Action accion)
        {
            _accion = accion;
        }

        // Obligatorio por ICommand. Como siempre se puede ejecutar, no hace nada.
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

    // 
    // DATOS
    // ----------------------------------------------------------------------------
    namespace ComandasBarra.ViewModels
    {
        // Una categoría, un nombre y un color ("Bebidas" y azul).
        public class Categoria
        {
            public string Nombre { get; }
            public Brush Pincel { get; }

            public Categoria(string nombre, string colorHex)
            {
                Nombre = nombre;

                // Convierte el texto "#0F6CBD" en un color de WPF.
                SolidColorBrush pincel = (SolidColorBrush)new BrushConverter().ConvertFromString(colorHex);
                pincel.Freeze();   // congelado = más rápido y ya no se puede cambiar
                Pincel = pincel;
            }
        }

        // Una fila de la comanda de la derecha, "Café con leche - 2 × 1,30 € - 2,60 €".
        // Es una foto del producto en ese momento, por eso se vuelve a crear cuando algo cambia.
        public class LineaComanda
        {
            // coma decimal y símbolo €.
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

        // Lo que se guarda en el archivo, comensales, cantidades de cada producto y el registro.
        // Tiene "set" porque el lector de JSON necesita poder rellenarlo.
        public class EstadoComanda
        {
            public int Comensales { get; set; } = 1;
            public Dictionary<string, int> Cantidades { get; set; } = new Dictionary<string, int>();
            public List<string> Registro { get; set; } = new List<string>();
        }

        // Guarda y lee el archivo estado.json (en la carpeta AppData del usuario).
        public static class AlmacenEstado
        {
            private static readonly string Ruta = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ComandasBarra", "estado.json");

            // Si no hay archivo o está estropeado, devuelve null y la app arranca vacía.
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
                    return null;   // archivo dañado: lo ignoramos y ya está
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
                    // Si no se puede guardar, no pasa nada: que no falle al cerrar.
                }
            }
        }
    }

    // --------------------------------------------------------------------------------------------------
    // UN PRODUCTO DE LA CARTA
    //
    namespace ComandasBarra.ViewModels
    {
        public class ProductoViewModel : ObservableObject
        {
            // Datos fijos: se ponen al crearlo y no cambian.
            public string Nombre { get; }
            public decimal Precio { get; }
            public Categoria Categoria { get; }
            public ImageSource Imagen { get; }

            // La tarjeta necesita el color suelto, así que lo sacamos de la categoría.
            public Brush ColorCategoria
            {
                get { return Categoria.Pincel; }
            }

            // Lo único que cambia durante la comanda es la cantidad.
            private int _cantidad;
            public int Cantidad
            {
                get { return _cantidad; }
                set
                {
                    if (_cantidad == value) return;            // si es igual, no hacemos nada
                    _cantidad = value;
                    OnPropertyChanged();                        // avisa: cambió la cantidad
                    OnPropertyChanged(nameof(Subtotal));        // y el subtotal también
                }
            }

            // No se guarda: se calcula cada vez que alguien lo pide.
            public decimal Subtotal
            {
                get { return Precio * Cantidad; }
            }

            public ProductoViewModel(string nombre, decimal precio, Categoria categoria, string archivoImagen)
            {
                Nombre = nombre;
                Precio = precio;
                Categoria = categoria;
                // La foto está metida dentro del programa (por eso debe ser "Resource").
                Imagen = new BitmapImage(new Uri("pack://application:,,,/Assets/Productos/" + archivoImagen));
            }

            // ¿Encaja con lo que se busca? Da igual mayúsculas y tildes ("cafe" encuentra "Café").
            public bool Coincide(string texto)
            {
                if (string.IsNullOrWhiteSpace(texto)) return true;   // sin búsqueda, entran todos

                texto = texto.Trim();
                CompareInfo comparador = CultureInfo.InvariantCulture.CompareInfo;
                CompareOptions opciones = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

                // IndexOf devuelve -1 si no lo encuentra, así que ">= 0" es "lo contiene".
                // Busca en el nombre y también en la categoría.
                return comparador.IndexOf(Nombre, texto, opciones) >= 0
                    || comparador.IndexOf(Categoria.Nombre, texto, opciones) >= 0;
            }
        }
    }

    // 
    //LO  QUE USA LA VENTANA
    // 
    namespace ComandasBarra.ViewModels
    {
        public class MainViewModel : ObservableObject
        {
            private const int MaximoPorProducto = 20;   // el mismo máximo que la tarjeta
            private const int MaximoComensales = 12;

            // Lo que la ventana muestra:
            public List<Categoria> Categorias { get; }                          // la categoria de colores
            public ObservableCollection<ProductoViewModel> Productos { get; }   // los 12 productos
            public ICollectionView Carta { get; }                               // los mismos 12, pero filtrables
            public ObservableCollection<LineaComanda> Lineas { get; } = new ObservableCollection<LineaComanda>();
            public ObservableCollection<string> Registro { get; } = new ObservableCollection<string>();
            public ICommand BuscarCommand { get; }                              // el que usa el buscador

            // Estas dos solo las cambia la pantalla (el buscador y el selector de comensales),
            // nunca este código, así que no hace falta avisar, basta con una propiedad normal.
            public string Busqueda { get; set; } = "";
            public int Comensales { get; set; } = 1;

            // Busqueda cambia con cada letra; _filtro solo cambia al pulsar Intro.
            // Así la carta no se filtra mientras todavía estás escribiendo.
            private string _filtro = "";

            // Este sí avisa, porque lo cambia este código (en Buscar).
            private string _resultadosTexto = "";
            public string ResultadosTexto
            {
                get { return _resultadosTexto; }
                set { _resultadosTexto = value; OnPropertyChanged(); }
            }

            // El total y las unidades se calculan al momento sumando los productos.
            // No hay que guardarlos: solo avisar de que hay que volver a leerlos.
            public decimal Total
            {
                get { return Productos.Sum(p => p.Subtotal); }
            }

            public int Unidades
            {
                get { return Productos.Sum(p => p.Cantidad); }
            }

            // Se ejecuta una vez al arrancar y lo prepara todo. AQUÍ SE PUEDEN MODIFICAR LOS PRODUCTOS
            public MainViewModel()
            {
                // Las 4 categorías con su color.
                Categoria bebidas = new Categoria("Bebidas", "#0F6CBD");
                Categoria tostadas = new Categoria("Tostadas", "#E8891D");
                Categoria bocadillos = new Categoria("Bocadillos", "#1E9E6A");
                Categoria dulces = new Categoria("Dulces", "#D6246E");
                Categorias = new List<Categoria> { bebidas, tostadas, bocadillos, dulces };

                // Los 12 productos en una sola lista por eso la carta no repite el XAML.
                // m = decimal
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

                // Nos apuntamos a cada producto: cuando cambie su cantidad, recalculamos la comanda.
                foreach (ProductoViewModel p in Productos)
                    p.PropertyChanged += Producto_PropertyChanged;

                // La "vista" es la misma lista pero con un filtro encima:
                // al buscar, los productos se ocultan.
                Carta = CollectionViewSource.GetDefaultView(Productos);#if
                Carta.Filter = objeto => ((ProductoViewModel)objeto).Coincide(_filtro);

                BuscarCommand = new RelayCommand(Buscar);

                // Al cargar las cantidades guardadas, la comanda se recalcula sola
                // (por la suscripción de arriba), así que no hace falta hacerlo aquí.
                CargarEstado();
            }

            // Búsqueda 

            // Lo ejecuta el buscador al pulsar Intro o la X.
            private void Buscar()
            {
                _filtro = Busqueda;
                Carta.Refresh();            // vuelve a pasar el filtro con el texto nuevo

                if (string.IsNullOrWhiteSpace(_filtro))
                    ResultadosTexto = "";
                else
                    ResultadosTexto = Carta.Cast<object>().Count() + " resultado(s) para «" + _filtro.Trim() + "»";
            }

            // Comanda

            // Salta cuando un producto avisa de que algo ha cambiado.
            private void Producto_PropertyChanged(object sender, PropertyChangedEventArgs e)
            {
                if (e.PropertyName == nameof(ProductoViewModel.Cantidad))
                    ActualizarComanda();
            }

            // Rehace las líneas con los productos pedidos y avisa de que el total cambió.
            // Usa Productos (no Carta), así la comanda no se pierde aunque estés buscando.
            private void ActualizarComanda()
            {
                Lineas.Clear();

                foreach (ProductoViewModel pedido in Productos.Where(producto => producto.Cantidad > 0))
                    Lineas.Add(new LineaComanda(pedido));

                OnPropertyChanged(nameof(Total));
                OnPropertyChanged(nameof(Unidades));
            }

            // Pone todo a cero. El selector de comensales lo reinicia la ventana con Reiniciar().
            public void NuevaComanda()
            {
                foreach (ProductoViewModel p in Productos)
                    p.Cantidad = 0;

                Registro.Clear();
            }

            // Registro 

            // La ventana lo llama cuando el camarero cambia una cantidad.
            public void Registrar(string producto, int anterior, int nuevo)
            {
                string hora = DateTime.Now.ToString("HH:mm");
                // Insert(0, ...) lo pone el primero: lo más reciente queda arriba.
                Registro.Insert(0, hora + " · " + producto + ": " + anterior + " → " + nuevo);
            }

            // Guardar y recuperar

            // Se llama al cerrar la ventana.
            public void GuardarEstado()
            {
                EstadoComanda estado = new EstadoComanda();
                estado.Comensales = Comensales;
                estado.Registro = Registro.ToList();
                // Un diccionario "nombre del producto -> cantidad" con todos los productos.
                estado.Cantidades = Productos.ToDictionary(p => p.Nombre, p => p.Cantidad);

                AlmacenEstado.Guardar(estado);
            }

            // Se llama al arrancar.
            private void CargarEstado()
            {
                EstadoComanda estado = AlmacenEstado.Cargar();
                if (estado == null) return;

                // Math.Clamp mantiene el número entre un mínimo y un máximo
                // (por si alguien tocó el archivo a mano y pone valores raros).
                Comensales = Math.Clamp(estado.Comensales, 1, MaximoComensales);

                if (estado.Cantidades != null)
                {
                    foreach (ProductoViewModel p in Productos)
                    {
                        // Busca el producto en lo guardado sin fallar si no está.
                        if (estado.Cantidades.TryGetValue(p.Nombre, out int cantidad))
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