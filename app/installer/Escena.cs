using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace MacSuite
{
    // El icono de Glasello, vivo: el sol tras un Dock de vidrio. En el instalador enseña lo que va a pasar y,
    // mientras se instala, por dónde va (el sol sale); en el Inicio de los ajustes, qué partes están encendidas.
    // De 0 (la barra de Windows) a 1 (la barra de arriba y el Dock). El Dock se amplía de verdad con el ratón.
    class Escena : Grid
    {
        const double Lado = 36, Hueco = 9, Borde = 10, Suelo = 14, Radio = 78;
        readonly double Alto;
        readonly Canvas _lienzo = new Canvas { ClipToBounds = true }, _vidrio = new Canvas();
        readonly Border _barra, _dock, _sombra, _windows, _isla;
        readonly Ellipse _sol, _halo, _solTras;
        readonly RectangleGeometry _corte = new RectangleGeometry();
        readonly TextBlock _aviso, _carta;
        readonly Path _marca;
        readonly Border[] _fichas = new Border[7];
        readonly double[] _crece = new double[7];
        double _raton = double.NaN, _paseo = -1, _fase;
        TimeSpan _antes; bool _moviendo;

        public UIElement Isla => _isla;  // para las fotos
        static Color C(string s) => (Color)ColorConverter.ConvertFromString(s);
        static Brush B(string s) { var b = new SolidColorBrush(C(s)); b.Freeze(); return b; }
        static Brush Luz(double fuerte, double floja) => new LinearGradientBrush(Color.FromArgb((byte)(fuerte * 255), 255, 255, 255), Color.FromArgb((byte)(floja * 255), 255, 255, 255), 60);
        static Brush Caida(string arriba, string abajo) { var b = new LinearGradientBrush(C(arriba), C(abajo), 90); b.Freeze(); return b; }
        static readonly Color Cielo = C("#1B7A65"), Tierra = C("#062D27");
        static Color A(double t) => Color.FromRgb((byte)(Cielo.R + (Tierra.R - Cielo.R) * t), (byte)(Cielo.G + (Tierra.G - Cielo.G) * t), (byte)(Cielo.B + (Tierra.B - Cielo.B) * t));
        double Sol => Alto - Suelo - Lado - 2 * Borde - Radio * .38;  // su centro: el Dock le tapa el pie

        static TextBlock Letra(string t, double tam, bool fuerte = false, double op = 1, bool signo = false)
        {
            var b = new TextBlock { Text = t, FontSize = tam, Foreground = Brushes.White, Opacity = op, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            if (fuerte) b.FontWeight = FontWeights.SemiBold;
            if (signo) b.FontFamily = Tema.Signos;
            return b;
        }

        public Escena(double ancho, double sitio = 106, double redondo = 0, double alto = 256)
        {
            Alto = alto;
            if (redondo > 0) _lienzo.Clip = new RectangleGeometry(new Rect(0, 0, ancho, Alto), redondo, redondo);
            Width = ancho; Height = Alto; Children.Add(_lienzo);
            _lienzo.Background = new LinearGradientBrush(Cielo, Tierra, 90);

            // El sol, con su resplandor.
            _halo = new Ellipse { Width = Radio * 6.4, Height = Radio * 6.4, IsHitTestVisible = false, Fill = new RadialGradientBrush(C("#4DFFC27A"), C("#00FFC27A")) };
            Poner(_halo, ancho / 2 - Radio * 3.2, Sol - Radio * 3.2);
            _sol = new Ellipse { Width = Radio * 2, Height = Radio * 2, Fill = Caida("#FFD486", "#FF8A54") };
            Poner(_sol, ancho / 2 - Radio, Sol - Radio);

            // La barra de tareas de siempre.
            var iconos = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            iconos.Children.Add(new Path { Data = Geometry.Parse("M0,0H5.2V5.2H0ZM6.2,0H11.4V5.2H6.2ZM0,6.2H5.2V11.4H0ZM6.2,6.2H11.4V11.4H6.2Z"), Fill = B("#5CB6F5"), Margin = new Thickness(9, 0, 9, 0), VerticalAlignment = VerticalAlignment.Center });
            foreach (var s in new[] { "\uE721", "\uE8B7", "\uE774", "\uE715" }) { var t = Letra(s, 12, op: .75, signo: true); t.Margin = new Thickness(9, 0, 9, 0); iconos.Children.Add(t); }
            _windows = new Border { Width = ancho, Height = 30, Background = B("#141A19"), Child = iconos };
            Poner(_windows, 0, Alto - 30);

            // La de arriba.
            var izquierda = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 0, 0, 0) };
            foreach (var t in new[] { Letra("Glasello", 12, true), Letra(Tema.T("Archivo", "File"), 12, op: .82), Letra(Tema.T("Edición", "Edit"), 12, op: .82), Letra(Tema.T("Ver", "View"), 12, op: .82) }) { t.Margin = new Thickness(0, 0, 15, 1); izquierda.Children.Add(t); }
            var derecha = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, sitio, 0) };  // el sitio de los botones de la ventana
            foreach (var t in new[] { Letra("\uE767", 12, op: .9, signo: true), Letra("\uE701", 12, op: .9, signo: true), Letra(DateTime.Now.ToString("t"), 12, true) }) { t.Margin = new Thickness(0, 0, 14, 0); derecha.Children.Add(t); }
            var dentro = new Grid(); dentro.Children.Add(izquierda); dentro.Children.Add(derecha);
            _barra = new Border { Width = ancho, Height = 32, Background = B("#1FFFFFFF"), Child = dentro };
            Poner(_barra, 0, 0);

            // El Dock: su sombra, y el vidrio, con lo de detrás desenfocado como en el icono.
            double arriba = Alto - Suelo - Lado - 2 * Borde, altoDock = Lado + 2 * Borde;
            _sombra = new Border { Height = altoDock, CornerRadius = new CornerRadius(18), Background = B("#FF0A3B33"), Effect = new DropShadowEffect { BlurRadius = 30, ShadowDepth = 10, Direction = 270, Opacity = .42, Color = C("#021A16") } };
            Poner(_sombra, 0, arriba);
            _dock = new Border { Height = altoDock, CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1.2), BorderBrush = Luz(.80, .14), Child = _vidrio };
            _vidrio.Clip = _corte; _vidrio.IsHitTestVisible = false;
            _vidrio.Children.Add(new Rectangle { Width = ancho, Height = altoDock, Fill = new LinearGradientBrush(A(arriba / Alto), A((arriba + altoDock) / Alto), 90) });
            var suave = new RadialGradientBrush { GradientStops = { new GradientStop(C("#FFFF9E62"), 0), new GradientStop(C("#FFFF9E62"), .50), new GradientStop(C("#A6FF9E62"), .68), new GradientStop(C("#33FF9E62"), .86), new GradientStop(C("#00FF9E62"), 1) } };
            _solTras = new Ellipse { Width = Radio * 2.75, Height = Radio * 2.75, Fill = suave, RenderTransform = new TranslateTransform() };
            Canvas.SetTop(_solTras, Sol + 6 - Radio * 1.375 - arriba); _vidrio.Children.Add(_solTras);
            _vidrio.Children.Add(new Rectangle { Width = ancho, Height = altoDock, Fill = Caida("#4DFFFFFF", "#26FFFFFF") });
            Poner(_dock, 0, arriba);
            var apps = new[] { ("\uE8B7", "#FFFFFF", "#D9ECE6", "#136B57"), ("\uE774", "#3FC9A5", "#12806A", null), ("\uE715", "#5AA6F2", "#2A63C9", null), ("\uE787", "#FFFFFF", "#E9EDEC", "#E4573D"), ("\uE8D6", "#FFB765", "#F07A3C", null), ("\uEB9F", "#46545A", "#1D2528", null), ("\uE713", "#9AA8A5", "#5C6B68", null) };
            for (int i = 0; i < _fichas.Length; i++)
            {
                var (signo, alto1, bajo, tinta) = apps[i];
                var g = Letra(signo, 17, signo: true); if (tinta != null) g.Foreground = B(tinta);
                _fichas[i] = new Border { Background = Caida(alto1, bajo), BorderBrush = Luz(.55, .05), BorderThickness = new Thickness(.8), RenderTransform = new TranslateTransform(),
                    Child = new Viewbox { Child = new Grid { Width = 36, Height = 36, Children = { g } } } };
                _lienzo.Children.Add(_fichas[i]);
            }

            // El aviso, que sale de arriba.
            _aviso = Letra("", 12.5, true);
            _marca = new Path { Data = Geometry.Parse("M0,4.6 L3.6,8.2 L10.4,0.8"), Stroke = B("#8FDDC3"), StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
            _carta = Letra("\uE715", 13, signo: true); _carta.Foreground = B("#8FDDC3"); _carta.Margin = new Thickness(0, 1, 10, 0); _carta.Visibility = Visibility.Collapsed;
            var fila = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; fila.Children.Add(_marca); fila.Children.Add(_carta); fila.Children.Add(_aviso);
            _isla = new Border { Width = 172, Height = 36, CornerRadius = new CornerRadius(18), Background = B("#0A0E0D"), Child = fila, Opacity = 0, RenderTransformOrigin = new Point(.5, 0) };
            Poner(_isla, (ancho - 172) / 2, 42);

            MouseMove += (s, e) => { var p = e.GetPosition(_lienzo); _raton = _fase >= 1 && p.Y > Alto - 120 ? p.X : double.NaN; Mover(); };
            MouseLeave += (s, e) => { _raton = double.NaN; Mover(); };
            Colocar(); Fase(0, 0);
        }

        void Poner(FrameworkElement f, double x, double y) { f.RenderTransform = new TranslateTransform(); Canvas.SetLeft(f, x); Canvas.SetTop(f, y); _lienzo.Children.Add(f); }
        static void Deslizar(UIElement f, double y, int ms) => Tema.Animar(f.RenderTransform, TranslateTransform.YProperty, y, ms);

        // El sol y el Dock van cada uno por su lado; el que se ve a través del vidrio, con la diferencia.
        void Mundo(double sol, bool dock, int ms, int cascada)
        {
            double d = dock ? 0 : 96;
            foreach (var f in new UIElement[] { _sol, _halo }) Deslizar(f, sol, ms);
            foreach (var f in new UIElement[] { _dock, _sombra }) Deslizar(f, d, ms);
            Deslizar(_solTras, sol - d, ms);
            for (int i = 0; i < _fichas.Length; i++) Deslizar(_fichas[i], d, ms == 0 ? 0 : ms + i * cascada);
        }

        public void Fase(double n, int ms = 620)
        {
            _fase = n;
            Deslizar(_windows, n >= .2 ? 32 : 0, ms);
            Deslizar(_barra, n >= .35 ? 0 : -36, ms);
            Mundo((1 - Math.Min(1, n)) * (Alto - Sol + Radio * .35), n >= .6, ms, 45);
        }

        // En los ajustes: cada parte, según esté encendida.
        public void Partes(bool barra, bool dock, bool avisos, string aviso, int ms)
        {
            bool nuevo = avisos && _isla.Opacity < .5;
            _fase = dock ? 1 : 0; if (!dock) _raton = double.NaN;
            Deslizar(_windows, dock ? 32 : 0, ms); Deslizar(_barra, barra ? 0 : -36, ms); Mundo(0, dock, ms, 30);
            _aviso.Text = aviso; _carta.Visibility = Visibility.Visible; _marca.Visibility = Visibility.Collapsed;
            if (nuevo && ms > 0) { _isla.RenderTransform = new ScaleTransform(.94, .94); foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) Tema.Animar(_isla.RenderTransform, p, 1, 260); }
            Tema.Animar(_isla, OpacityProperty, avisos ? 1 : 0, ms == 0 ? 0 : 180);
        }

        // Ha terminado: el aviso, y una ola por el Dock.
        public void Avisar(string texto)
        {
            _aviso.Text = texto;
            _isla.RenderTransform = new ScaleTransform(.92, .92);
            foreach (var p in new[] { ScaleTransform.ScaleXProperty, ScaleTransform.ScaleYProperty }) Tema.Animar(_isla.RenderTransform, p, 1, 300);
            Tema.Animar(_isla, OpacityProperty, 1, 200);
            if (_fase >= 1 && SystemParameters.ClientAreaAnimation) { _paseo = 0; Mover(); }
        }
        public void SinAviso() => Tema.Animar(_isla, OpacityProperty, 0, 0);

        void Mover()
        {
            if (_moviendo || !SystemParameters.ClientAreaAnimation) return;
            _moviendo = true; _antes = TimeSpan.Zero; CompositionTarget.Rendering += Cuadro;
        }

        void Cuadro(object s, EventArgs e)
        {
            var ahora = ((RenderingEventArgs)e).RenderingTime;
            if (ahora == _antes) return;
            double dt = _antes == TimeSpan.Zero ? 0 : Math.Min(.05, (ahora - _antes).TotalSeconds); _antes = ahora;
            double foco = _raton, ancho = Ancho(0);
            if (_paseo >= 0 && double.IsNaN(_raton))
            {
                _paseo += dt / .95; foco = (Width - ancho) / 2 - 60 + (ancho + 120) * _paseo;
                if (_paseo >= 1) { _paseo = -1; foco = double.NaN; }
            }
            bool quieto = _paseo < 0;
            for (int i = 0; i < _fichas.Length; i++)
            {
                double centro = (Width - ancho) / 2 + Borde + Lado / 2 + i * (Lado + Hueco), d = Math.Abs(foco - centro) / 92;
                double quiere = double.IsNaN(d) || d >= 1 ? 0 : (Math.Cos(d * Math.PI) + 1) / 2;
                _crece[i] += (quiere - _crece[i]) * (1 - Math.Exp(-dt * 15));
                if (Math.Abs(quiere - _crece[i]) < .002) _crece[i] = quiere; else quieto = false;
            }
            Colocar();
            if (quieto) { CompositionTarget.Rendering -= Cuadro; _moviendo = false; }
        }

        double Ancho(double suma) => 2 * Borde + _fichas.Length * Lado + (_fichas.Length - 1) * Hueco + suma;
        void Colocar()
        {
            double suma = 0; foreach (var c in _crece) suma += c * Lado * .55;
            double w = Ancho(suma), x = (Width - w) / 2, alto = Lado + 2 * Borde;
            _dock.Width = _sombra.Width = w; Canvas.SetLeft(_dock, x); Canvas.SetLeft(_sombra, x);
            _corte.Rect = new Rect(0, 0, Math.Max(0, w - 2.4), alto - 2.4); _corte.RadiusX = _corte.RadiusY = 16.8;
            Canvas.SetLeft(_solTras, Width / 2 - Radio * 1.375 - x - 1.2);
            x += Borde;
            for (int i = 0; i < _fichas.Length; i++)
            {
                double l = Lado * (1 + _crece[i] * .55);
                _fichas[i].Width = _fichas[i].Height = l; _fichas[i].CornerRadius = new CornerRadius(l * .26);
                Canvas.SetLeft(_fichas[i], x); Canvas.SetTop(_fichas[i], Alto - Suelo - Borde - l); x += l + Hueco;
            }
        }
    }
}
