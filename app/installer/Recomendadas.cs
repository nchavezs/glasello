using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace MacSuite
{
    // Lo que se descarga desde la página Apps de los ajustes. Lo piden ellos, como administrador: «Desinstalar.exe --hypertask si|no» o «--arke si».
    static class Descarga
    {
        public const int SinRed = 3, NoEsEse = 4;
        // En la memoria hasta saber que es el que se espera: así nadie lo cambia entre medias.
        public static int Bajar(string url, int tamano, string huella, out byte[] datos)
        {
            datos = null;
            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                var p = (HttpWebRequest)WebRequest.Create(url);
                p.UserAgent = "Glasello"; p.Timeout = 20000; p.ReadWriteTimeout = 30000;
                using (var r = p.GetResponse()) using (var s = r.GetResponseStream()) using (var m = new MemoryStream())
                {
                    var b = new byte[65536];
                    for (int n; (n = s.Read(b, 0, b.Length)) > 0;) { m.Write(b, 0, n); if (m.Length > tamano) return NoEsEse; }
                    datos = m.ToArray();
                }
            }
            catch (Exception e) when (e is WebException || e is IOException) { return SinRed; }
            using (var h = SHA256.Create()) if (BitConverter.ToString(h.ComputeHash(datos)).Replace("-", "").ToLowerInvariant() == huella) return 0;
            datos = null; return NoEsEse;
        }
    }

    // Arke (https://github.com/Koimsurai/Arke, AGPL-3.0), con su propio instalador y para todos los usuarios. Después se
    // actualiza y se desinstala él solo. Sus preferencias (arke.json) las deja la ventana de ajustes, que va con el usuario.
    static class Arke
    {
        const string Origen = "https://github.com/Koimsurai/Arke/releases/download/v0.15.1/arke-0.15.1-setup.exe";
        const string Huella = "55e8d52583980a3cb86066e6c6882d0847e59550278346a42fcf409b3595c9a6";
        const int Tamano = 21819755;

        public static int Poner()
        {
            if (!Instalacion.Instalado) return 2;
            int mal = Descarga.Bajar(Origen, Tamano, Huella, out var datos);
            if (mal != 0) return mal;
            var carpeta = Path.Combine(Instalacion.Carpeta, "Descarga");  // solo escribe un administrador
            Directory.CreateDirectory(carpeta);
            try
            {
                var exe = Path.Combine(carpeta, "arke-setup.exe");
                Instalacion.Escribir(exe, f => f.Write(datos, 0, datos.Length));
                using (var p = Process.Start(new ProcessStartInfo(exe, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /ALLUSERS") { UseShellExecute = false }))
                { p.WaitForExit(); return p.ExitCode == 0 ? 0 : 1; }
            }
            finally { Instalacion.Borrar(carpeta); }
        }
    }

    // El administrador de tareas recomendado (https://github.com/duanjiangDJ/HyperTask, MIT), en lugar del de Windows.
    // Va en la carpeta de Glasello, donde solo escribe un administrador y nadie lo borra sin querer: Windows lo abre
    // en lugar del suyo, a veces con todos los permisos, y si faltara no se abriría ninguno.
    static class HyperTask
    {
        // Esa versión y no otra: al cambiarla, aquí van las tres cosas.
        const string Origen = "https://github.com/duanjiangDJ/HyperTask/releases/download/v1.5.1/HyperTask-v1.5.1-win-x64.exe";
        const string Huella = "8b4dbaf3fa7e99b6404379580fcf19f47c5f783c464bfe1cfe8922fe7fb7c2cb";
        const int Tamano = 625664;

        const string Clave = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options\taskmgr.exe", Nuestra = @"SOFTWARE\macOS Suite";
        static readonly string Carpeta = Path.Combine(Instalacion.Carpeta, "HyperTask"), Exe = Path.Combine(Carpeta, "HyperTask.exe");
        static string Orden => $"\"{Exe}\" --replaced";
        static RegistryKey LM => RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);

        public static int Poner()
        {
            if (!Instalacion.Instalado) return 2;
            int mal = Descarga.Bajar(Origen, Tamano, Huella, out var datos);
            if (mal != 0) return mal;
            Directory.CreateDirectory(Carpeta);  // hereda los permisos de la de Glasello
            Instalacion.Escribir(Exe, f => f.Write(datos, 0, datos.Length));
            using (var lm = LM) using (var k = lm.CreateSubKey(Clave))
            {
                var antes = k.GetValue("Debugger") as string;
                // Si ya había otro (Process Explorer, por ejemplo), al quitar este vuelve.
                if (!string.IsNullOrEmpty(antes) && antes != Orden && antes.IndexOf("HyperTask", StringComparison.OrdinalIgnoreCase) < 0)
                    using (var n = lm.CreateSubKey(Nuestra)) n.SetValue("TaskmgrDeAntes", antes);
                k.SetValue("Debugger", Orden);
            }
            return 0;
        }

        // Vuelve el de Windows, o el que hubiera. También al desinstalar Glasello.
        public static void Quitar()
        {
            using (var lm = LM)
            {
                string antes = null;
                using (var n = lm.OpenSubKey(Nuestra, true)) { antes = n?.GetValue("TaskmgrDeAntes") as string; n?.DeleteValue("TaskmgrDeAntes", false); }
                bool vacia = false;
                using (var k = lm.OpenSubKey(Clave, true))
                    if (k != null && string.Equals(k.GetValue("Debugger") as string, Orden, StringComparison.OrdinalIgnoreCase))
                    {
                        if (antes != null && File.Exists(Programa(antes))) k.SetValue("Debugger", antes); else k.DeleteValue("Debugger", false);
                        vacia = k.ValueCount == 0 && k.SubKeyCount == 0;
                    }
                if (vacia) lm.DeleteSubKey(Clave, false);
            }
            foreach (var p in Process.GetProcessesByName("HyperTask")) using (p)
                try { if (string.Equals(p.MainModule.FileName, Exe, StringComparison.OrdinalIgnoreCase)) { p.CloseMainWindow(); if (!p.WaitForExit(1500)) { p.Kill(); p.WaitForExit(3000); } } }
                catch (Exception e) when (e is Win32Exception || e is InvalidOperationException) { }  // ya se había cerrado
            Instalacion.Borrar(Carpeta);
        }

        static string Programa(string orden) => orden.StartsWith("\"") ? orden.Split('"')[1] : File.Exists(orden) ? orden : orden.Split(' ')[0];
    }
}
