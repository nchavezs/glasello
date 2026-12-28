using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web.Script.Serialization;

namespace MacSuite
{
    // La configuración recomendada de Arke (arke.json): solo gustos. Las carpetas, los favoritos y lo demás
    // que haya en su archivo se queda como está.
    static class AjustesArke
    {
        public static readonly string Archivo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Arke", "settings.json");
        // Cambian solas al usarlo, y la versión del formato es la de su archivo: con otra, Arke no lo pondría al día.
        static readonly string[] Sueltas = { "version", "sidebar_width", "preview_width" };

        static JavaScriptSerializer Json() => new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        static Stream Recurso() => Assembly.GetExecutingAssembly().GetManifestResourceStream("arke.json");
        static Dictionary<string, object> Nuestros() { using (var r = new StreamReader(Recurso())) return Json().Deserialize<Dictionary<string, object>>(r.ReadToEnd()); }
        // Null: no hay, o no se entiende (Arke tampoco lo usaría).
        static Dictionary<string, object> Leer(string archivo)
        {
            try { return Json().Deserialize<Dictionary<string, object>>(File.ReadAllText(archivo)); }
            catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is FileNotFoundException || e is DirectoryNotFoundException) { return null; }
        }
        static bool Igual(object a, object b) => a is IConvertible && b is IConvertible && !(a is string) && !(b is string) && !(a is bool) && !(b is bool)
            ? Convert.ToDouble(a) == Convert.ToDouble(b) : Json().Serialize(a) == Json().Serialize(b);

        public static bool Puestos(string archivo)
        {
            try { var suyos = Leer(archivo); return suyos != null && Nuestros().All(n => Sueltas.Contains(n.Key) || suyos.TryGetValue(n.Key, out var v) && Igual(v, n.Value)); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return true; }  // no se puede mirar: tampoco cambiar
        }

        // Antes de que arranque por primera vez. Si ya tiene los suyos, no se tocan.
        public static void Primeros(string archivo)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(archivo));
            using (var de = Recurso())
                try { using (var f = new FileStream(archivo, FileMode.CreateNew)) de.CopyTo(f); }
                catch (IOException) when (File.Exists(archivo)) { }
        }

        // Pone los recomendados. Devuelve dónde ha quedado la copia de los que había (null: no había).
        public static string Poner(string exe, string archivo)
        {
            string copia = null;
            Cerrado(exe, () =>
            {
                if (!File.Exists(archivo)) { Primeros(archivo); return; }
                var todo = Leer(archivo);
                if (todo == null) todo = Nuestros();
                else foreach (var n in Nuestros()) if (n.Key != "version") todo[n.Key] = n.Value;
                copia = Path.Combine(Path.GetDirectoryName(archivo), "settings-antes-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
                Cambiar(archivo, Json().Serialize(todo), copia);
            });
            return copia;
        }
        public static void Volver(string exe, string archivo, string copia) => Cerrado(exe, () => { Cambiar(archivo, File.ReadAllText(copia), null); File.Delete(copia); });

        // De una vez: nunca queda un archivo a medias.
        static void Cambiar(string archivo, string texto, string copia)
        {
            File.WriteAllText(archivo + ".nuevo", texto);
            File.Replace(archivo + ".nuevo", archivo, copia);
        }

        // Arke guarda sus ajustes mientras está en marcha y pisaría el cambio. Se cierra él solo (--quit): si está copiando
        // archivos, termina antes. Luego vuelve como estaba, con sus pestañas.
        static void Cerrado(string exe, Action hacer)
        {
            var antes = EnMarcha(exe); bool ventana = antes.Any(p => p.MainWindowHandle != IntPtr.Zero);
            antes.ForEach(p => p.Dispose());
            try
            {
                using (var p = Process.Start(new ProcessStartInfo(exe, "--quit") { UseShellExecute = false })) p.WaitForExit();
                for (int i = 0; ; i++)
                {
                    var quedan = EnMarcha(exe); quedan.ForEach(p => p.Dispose());
                    if (quedan.Count == 0) break;
                    if (i == 50) throw new IOException(Tema.T("Arke sigue abierto. Ciérralo y vuelve a intentarlo.", "Arke is still open. Close it and try again."));
                    System.Threading.Thread.Sleep(100);
                }
                hacer();
            }
            finally { Process.Start(new ProcessStartInfo(exe, ventana ? "--after-update 0" : "--background") { UseShellExecute = false })?.Dispose(); }
        }
        static List<Process> EnMarcha(string exe)
        {
            var suyos = new List<Process>();
            foreach (var p in Process.GetProcessesByName("arke"))
            {
                bool es = false;
                try { es = string.Equals(p.MainModule.FileName, exe, StringComparison.OrdinalIgnoreCase); }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException) { }  // de otra sesión, o ya cerrado
                if (es) suyos.Add(p); else p.Dispose();
            }
            return suyos;
        }
    }
}
