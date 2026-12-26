"""Compila el motor de Windhawk (GPL-3.0) con nombre propio, para que conviva con Windhawk.

  python app/engine/build_engine.py

Baja el código de la versión fijada, le cambia los nombres y deja en salida/motor
macsuite-engine.dll y su .lib, en 64 y 32 bits. El mod se enlaza al motor por el nombre
del archivo: con el nombre de siempre, y Windhawk también abierto, tomaría el suyo.
"""
import os
import re
import shutil
import subprocess
import sys
from pathlib import Path

VERSION = "2.0.0-beta.1"
REPO = "https://github.com/ramensoftware/windhawk"
NOMBRE = "macsuite-engine"
aqui = Path(__file__).resolve().parent.parent
trabajo = Path(os.environ["LOCALAPPDATA"]) / "Temp" / "macsuite-motor"  # ruta corta: MSBuild falla con las largas
salida = aqui / "out" / "motor"


def cambiar(archivo, viejo, nuevo):
    texto = archivo.read_text(encoding="utf-8-sig")
    assert texto.count(viejo) >= 1, f"{archivo.name}: no encuentro {viejo!r}"
    archivo.write_text(texto.replace(viejo, nuevo), encoding="utf-8-sig" if archivo.suffix != ".def" else "utf-8")


if trabajo.exists():
    shutil.rmtree(trabajo, onexc=lambda f, p, e: (os.chmod(p, 0o700), f(p)))
subprocess.run(["git", "clone", "-q", "--depth", "1", "-b", VERSION, "-c", "advice.detachedHead=false",
                "--filter=blob:none", "--sparse", REPO, str(trabajo)], check=True)
subprocess.run(["git", "-C", str(trabajo), "sparse-checkout", "set", "src/windhawk/engine", "src/windhawk/shared"], check=True)
raiz = trabajo / "src" / "windhawk"
motor = raiz / "engine"
cambiar(motor / "_exports.def", "windhawk.dll", f"{NOMBRE}.dll")
cambiar(motor / "engine.vcxproj", "<TargetName>windhawk</TargetName>", f"<TargetName>{NOMBRE}</TargetName>")
cambiar(motor / "dll_inject.cpp", 'L"windhawk.dll"', f'L"{NOMBRE}.dll"')
cambiar(raiz / "shared" / "session_metadata.h", r"SOFTWARE\\WindhawkSessions", r"SOFTWARE\\MacSuiteSessions")

# Los navegadores abren una docena de procesos auxiliares, sin ventanas, y cada uno espera a que
# el motor entre: con la suite, Edge tardaba en abrir. Los dos inyectores preguntan aquí.
cambiar(motor / "functions.cpp", "bool IsProcessBlockingNonMicrosoftBinaries(HANDLE hProcess) {\n", '''static bool IsHelperProcess(HANDLE hProcess) {
    using NtQueryInformationProcess_t = NTSTATUS(NTAPI*)(HANDLE, ULONG, PVOID, ULONG, PULONG);
    static const auto query = reinterpret_cast<NtQueryInformationProcess_t>(
        GetProcAddress(GetModuleHandle(L"ntdll.dll"), "NtQueryInformationProcess"));
    if (!query) return false;
    ULONG size = 0;
    query(hProcess, 60 /* ProcessCommandLineInformation */, nullptr, 0, &size);
    if (size < sizeof(UNICODE_STRING) || size > 0x20000) return false;
    std::vector<BYTE> data(size);
    if (query(hProcess, 60, data.data(), size, &size) < 0) return false;
    const auto* text = reinterpret_cast<const UNICODE_STRING*>(data.data());
    const std::wstring_view line(text->Buffer, text->Length / sizeof(WCHAR));
    return line.find(L" --type=") != line.npos || line.find(L" -contentproc ") != line.npos;
}

bool IsProcessBlockingNonMicrosoftBinaries(HANDLE hProcess) {
    if (IsHelperProcess(hProcess)) return true;
''')

# Con un navegador ya abierto (o preparado en segundo plano), abrirlo lanza otro proceso suyo que solo le
# avisa y se va. En Windows 10, con el motor dentro de ese, la ventana tardaba 2,6 s en vez de 0,2 (medido
# en un equipo con la 1809; en Windows 11 no pasa). No tiene ventanas: se le deja pasar. Lo pide el valor
# BrowserLaunchers, que pone el instalador en Windows 10.
cambiar(motor / "functions.h", "bool IsProcessBlockingNonMicrosoftBinaries(HANDLE hProcess);\n",
        "bool IsProcessBlockingNonMicrosoftBinaries(HANDLE hProcess);\nbool IsBrowserLauncher(std::wstring_view image, DWORD processId);\n")
cambiar(motor / "functions.cpp", '#include "functions.h"\n', '#include "functions.h"\n\n#include <tlhelp32.h>\n')
cambiar(motor / "functions.cpp", "bool IsProcessBlockingNonMicrosoftBinaries(HANDLE hProcess) {\n", '''bool IsBrowserLauncher(std::wstring_view image, DWORD processId) {
    const size_t at = image.rfind(L'\\\\');
    const std::wstring name(at == image.npos ? image : image.substr(at + 1));
    bool browser = false;
    for (PCWSTR one : {L"msedge.exe", L"chrome.exe", L"brave.exe", L"opera.exe", L"vivaldi.exe"}) browser |= !_wcsicmp(name.c_str(), one);
    if (!browser) return false;
    DWORD wanted = 0, size = sizeof(wanted);
    RegGetValueW(HKEY_LOCAL_MACHINE, L"SOFTWARE\\\\macOS Suite\\\\Engine\\\\Settings", L"BrowserLaunchers", RRF_RT_REG_DWORD | RRF_SUBKEY_WOW6464KEY,
                 nullptr, &wanted, &size);
    if (!wanted) return false;
    // The one that was there: started before, and not by another of its own.
    std::vector<std::pair<DWORD, DWORD>> all;  // each one's, and its parent's
    HANDLE snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
    if (snap == INVALID_HANDLE_VALUE) return false;
    PROCESSENTRY32W entry{sizeof(entry)};
    for (BOOL more = Process32FirstW(snap, &entry); more; more = Process32NextW(snap, &entry)) {
        if (!_wcsicmp(entry.szExeFile, name.c_str())) all.push_back({entry.th32ProcessID, entry.th32ParentProcessID});
    }
    CloseHandle(snap);
    DWORD session = 0;
    ProcessIdToSessionId(processId, &session);
    auto made = [](DWORD id) -> ULONGLONG {
        HANDLE process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, FALSE, id);
        if (!process) return 0;
        FILETIME created{}, none;
        GetProcessTimes(process, &created, &none, &none, &none);
        CloseHandle(process);
        return (ULONGLONG)created.dwHighDateTime << 32 | created.dwLowDateTime;
    };
    const ULONGLONG mine = made(processId);
    for (const auto& [id, parent] : all) {
        DWORD its = 0;
        if (id == processId || !ProcessIdToSessionId(id, &its) || its != session) continue;
        bool child = false;
        for (const auto& other : all) child |= other.first == parent;
        const ULONGLONG then = child ? 0 : made(id);
        if (then && mine && then < mine) return true;
    }
    return false;
}

bool IsProcessBlockingNonMicrosoftBinaries(HANDLE hProcess) {
''')
cambiar(motor / "new_process_injector.cpp", "if (ShouldSkipNewProcess(processImageName)) {",
        "if (ShouldSkipNewProcess(processImageName) || Functions::IsBrowserLauncher(processImageName, lpProcessInformation->dwProcessId)) {")
# (El que se queda preparado al cerrar el navegador nace con el viejo aún cerrándose, y parece uno de
# esos. Los que solo avisan duran menos de un segundo: si a los tres sigue ahí, el motor entra.)
cambiar(motor / "all_processes_injector.cpp", "    int count = 0;\n\n    while (true) {\n", '''    int count = 0;

    struct Later { wil::unique_process_handle process; ULONGLONG since; bool exempt; };
    static std::vector<Later> later;  // only the service's thread comes here
    for (size_t i = 0; i < later.size();) {
        const bool gone = WaitForSingleObject(later[i].process.get(), 0) == WAIT_OBJECT_0;
        if (!gone && GetTickCount64() - later[i].since < 3000) {
            i++;
            continue;
        }
        if (!gone) {
            try {
                InjectIntoNewProcess(later[i].process.get(), GetProcessId(later[i].process.get()), later[i].exempt);
                count++;
            } catch (const std::exception& e) {
                LOG(L"Error handling a browser: %S", e.what());
            }
        }
        later.erase(later.begin() + i);
    }

    while (true) {
''')
cambiar(motor / "all_processes_injector.cpp", "            if (ShouldSkipNewProcess(processImageName)) {\n", '''            if (!ShouldSkipNewProcess(processImageName) && Functions::IsBrowserLauncher(processImageName, dwNewProcessId) &&
                !Functions::IsProcessBlockingNonMicrosoftBinaries(hNewProcess)) {
                HANDLE copy;
                if (DuplicateHandle(GetCurrentProcess(), hNewProcess, GetCurrentProcess(), &copy, 0, FALSE, DUPLICATE_SAME_ACCESS)) {
                    later.push_back({wil::unique_process_handle(copy), GetTickCount64(), ShouldAttachExemptThread(processImageName)});
                }
                continue;
            }

            if (ShouldSkipNewProcess(processImageName)) {
''')

vs = Path(os.environ["ProgramFiles(x86)"]) / "Microsoft Visual Studio/Installer/vswhere.exe"
msbuild = subprocess.run([str(vs), "-latest", "-products", "*", "-requires", "Microsoft.Component.MSBuild", "-find",
                          r"MSBuild\**\Bin\amd64\MSBuild.exe"], capture_output=True, text=True).stdout.splitlines()[0]
tareas = {}
for plataforma, carpeta in (("x64", "64"), ("Win32", "32")):
    destino = salida / carpeta
    destino.mkdir(parents=True, exist_ok=True)
    fuera = trabajo / f"o{carpeta}"
    tareas[carpeta] = (fuera, subprocess.Popen(
        [msbuild, str(motor / "engine.vcxproj"), "/m:4", "/nologo", "/v:minimal", "/p:Configuration=Release",
         f"/p:Platform={plataforma}", f"/p:SolutionDir={raiz}\\", f"/p:OutDir={fuera}\\", f"/p:IntDir={trabajo}\\i{carpeta}\\"],
        stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding="cp850", errors="replace"))
mal = False
for carpeta, (fuera, p) in tareas.items():
    texto = p.communicate()[0]
    if p.returncode:
        mal = True
        print(f"{carpeta} bits: NO compila")
        print("\n".join(dict.fromkeys(l.strip() for l in texto.splitlines() if re.search(r"error", l)))[:3000])
        continue
    for ext in ("dll", "lib"):
        archivo = next(fuera.rglob(f"{NOMBRE}.{ext}"), None) or next(trabajo.rglob(f"*{carpeta}/{NOMBRE}.{ext}"))
        shutil.copy2(archivo, salida / carpeta)
    print(f"{carpeta} bits: motor listo, {(salida / carpeta / (NOMBRE + '.dll')).stat().st_size // 1024} KB")
shutil.copy2(trabajo / "LICENSE", salida / "LICENCIA-Windhawk-GPL3.txt")
sys.exit(mal)
