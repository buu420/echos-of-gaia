#include <cstdint>
#include <cstring>

// Test-only C ABI fixture: successful initialization followed by rejected output.
// This is loaded only from the isolated probe directory, never installed.
static void* const nvda = reinterpret_cast<void*>(3);
static bool ready = false;
extern "C" {
void* __cdecl prism_init(void*) { return reinterpret_cast<void*>(1); }
void __cdecl prism_shutdown(void*) { }
void* __cdecl prism_registry_create_best(void*) { return reinterpret_cast<void*>(2); }
void __cdecl prism_backend_free(void*) { }
void* __cdecl prism_registry_create(void*, std::uint64_t id) {
    return id == 0x89CC19C5C4AC1A56ULL ? nvda : nullptr;
}
int __cdecl prism_backend_initialize(void* backend) {
    ready = backend == nvda;
    return ready ? 0 : 6;
}
const char* __cdecl prism_backend_name(void* backend) { return backend == nvda ? "NVDA" : "OneCore"; }
int __cdecl prism_backend_output(void*, const char*, bool) { return 6; }
int __cdecl prism_backend_speak(void* backend, const char* text, bool interrupt) {
    if (backend == nvda)
        return ready && interrupt && std::strcmp(text, "Restored focus") == 0 ? 0 : 6;
    if (interrupt && std::strcmp(text, "Current focus") == 0) return 0;
    if (std::strcmp(text, "Rejected text") == 0) return 13;
    return 6;
}
int __cdecl prism_backend_braille(void*, const char*) { return 6; }
int __cdecl prism_backend_is_speaking(void*, bool* speaking) { *speaking = false; return 0; }
int __cdecl prism_backend_stop(void*) { return 0; }
std::uint64_t __cdecl prism_backend_get_features(void*) { return (1ULL << 2) | (1ULL << 4); }
}
