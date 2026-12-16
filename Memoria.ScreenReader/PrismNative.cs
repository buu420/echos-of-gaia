using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
namespace Memoria.ScreenReader
{
    // Prism v0.17.3: cdecl, C bool=1 byte, strings=UTF-8. prism_init accepts NULL config.
    public sealed class PrismNative : IDisposable
    {
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr InitCall(IntPtr config);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void FreeCall(IntPtr handle);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr PointerCall(IntPtr handle);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr CreateCall(IntPtr context, ulong backendId);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int OutputCall(IntPtr backend, IntPtr utf8, [MarshalAs(UnmanagedType.I1)] bool interrupt);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int BrailleCall(IntPtr backend, IntPtr utf8);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int StatusCall(IntPtr backend, [MarshalAs(UnmanagedType.I1)] out bool speaking);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int BackendCall(IntPtr backend);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate ulong FeaturesCall(IntPtr backend);
        private const ulong Speaks = 1UL << 2, Braille = 1UL << 4, SpeakingStatus = 1UL << 6, Stops = 1UL << 7;
        private IntPtr _library, _context, _backend;
        private InitCall _init; private FreeCall _shutdown, _freeBackend; private PointerCall _createBest, _name;
        private OutputCall _output, _speak; private BrailleCall _braille;
        private StatusCall _status; private BackendCall _stop; private FeaturesCall _features;
        private ulong _capabilities;
        public string Name { get; private set; }
        public int LastError { get; private set; }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr LoadLibraryEx(string path, IntPtr reserved, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, ExactSpelling = true)] private static extern IntPtr GetProcAddress(IntPtr library, string name);
        [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)] private static extern bool FreeLibrary(IntPtr library);
        public PrismNative(string absolutePath)
        {
            if (!Path.IsPathRooted(absolutePath)) throw new ArgumentException("Prism requires an absolute library path");
            _library = LoadLibraryEx(absolutePath, IntPtr.Zero, 0x100 | 0x1000);
            if (_library == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "Prism library could not load: " + absolutePath);
            try {
                _init = Bind<InitCall>("prism_init"); _shutdown = Bind<FreeCall>("prism_shutdown");
                _createBest = Bind<PointerCall>("prism_registry_create_best"); _freeBackend = Bind<FreeCall>("prism_backend_free");
                _name = Bind<PointerCall>("prism_backend_name"); _output = Bind<OutputCall>("prism_backend_output");
                _speak = Bind<OutputCall>("prism_backend_speak"); _braille = Bind<BrailleCall>("prism_backend_braille");
                _status = Bind<StatusCall>("prism_backend_is_speaking"); _stop = Bind<BackendCall>("prism_backend_stop"); _features = Bind<FeaturesCall>("prism_backend_get_features");
                _context = _init(IntPtr.Zero); if (_context == IntPtr.Zero) throw new InvalidOperationException("Prism context initialization failed");
            } catch { Dispose(); throw; }
        }
        private T Bind<T>(string name) where T : class
        {
            IntPtr address = GetProcAddress(_library, name); if (address == IntPtr.Zero) throw new EntryPointNotFoundException(name);
            return Marshal.GetDelegateForFunctionPointer(address, typeof(T)) as T;
        }
        public bool SelectBackend()
        {
            if (_backend != IntPtr.Zero) return true;
            _backend = _createBest(_context);
            return ReadBackend();
        }
        internal bool SelectNvda()
        {
            // PRISM_BACKEND_NVDA in 0.17.3. create returns an uninitialized, owned handle.
            // Probing this one backend avoids starting a second Windows synthesizer.
            const ulong nvda = 0x89CC19C5C4AC1A56UL;
            _backend = Bind<CreateCall>("prism_registry_create")(_context, nvda);
            if (_backend == IntPtr.Zero || Bind<BackendCall>("prism_backend_initialize")(_backend) != 0)
                return false;
            return ReadBackend() && Name == "NVDA" && (_capabilities & Speaks) != 0;
        }
        private bool ReadBackend()
        {
            if (_backend == IntPtr.Zero) return false;
            Name = ReadUtf8(_name(_backend));
            _capabilities = _features(_backend);
            return true;
        }
        public bool Output(string text, bool interrupt)
        {
            if (_backend == IntPtr.Zero) return false;
            if (string.IsNullOrEmpty(text)) { LastError = 13; return false; }
            byte[] bytes = Encoding.UTF8.GetBytes(text + "\0"); IntPtr pointer = Marshal.AllocHGlobal(bytes.Length);
            try {
                Marshal.Copy(bytes, 0, pointer, bytes.Length);
                if ((_capabilities & Speaks) != 0) {
                    LastError = _speak(_backend, pointer, interrupt);
                    // Once speech is accepted, a braille error must not cause it to be spoken again.
                    if (LastError == 0 && (_capabilities & Braille) != 0) _braille(_backend, pointer);
                } else if ((_capabilities & Braille) != 0) {
                    LastError = _braille(_backend, pointer);
                } else {
                    LastError = _output(_backend, pointer, interrupt);
                }
                return LastError == 0;
            } finally { Marshal.FreeHGlobal(pointer); }
        }
        public bool IsSpeaking()
        {
            if (_backend == IntPtr.Zero || (_capabilities & SpeakingStatus) == 0) return false;
            bool speaking; LastError = _status(_backend, out speaking); return LastError == 0 && speaking;
        }
        public void Stop() { if (_backend != IntPtr.Zero && (_capabilities & Stops) != 0) LastError = _stop(_backend); }
        private static string ReadUtf8(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero) return null; int length = 0;
            while (length < 65536 && Marshal.ReadByte(pointer, length) != 0) length++;
            byte[] bytes = new byte[length]; Marshal.Copy(pointer, bytes, 0, length); return Encoding.UTF8.GetString(bytes);
        }
        public void Dispose()
        {
            if (_backend != IntPtr.Zero) { _freeBackend(_backend); _backend = IntPtr.Zero; }
            if (_context != IntPtr.Zero) { _shutdown(_context); _context = IntPtr.Zero; }
            if (_library != IntPtr.Zero) { FreeLibrary(_library); _library = IntPtr.Zero; }
        }
    }
}
