// DruToTaskbarTap.cpp — Lightweight MIT-licensed Windows 11 XAML Taskbar Appearance Proxy (TAP)
// Uses Microsoft's official Windows.UI.Xaml.dll InitializeXamlDiagnosticsEx + IVisualTreeService3 API
// to cleanly hide/restore Windows 11's XAML BackgroundFill & BackgroundStroke elements so DruTo's
// Taskbar Studio can render genuine Clear, Blur, Acrylic, and Opaque taskbars on Windows 11 22H2–26H2.

#define WIN32_LEAN_AND_MEAN
#include <windows.h>
#include <ocidl.h>
#include <xamlOM.h>
#include <unknwn.h>
#ifdef GetCurrentTime
#undef GetCurrentTime
#endif
#include <winrt/base.h>
#include <winrt/Windows.Foundation.h>
#include <winrt/Windows.UI.Core.h>
#include <winrt/Windows.UI.Xaml.h>

#include <atomic>
#include <cstdint>
#include <mutex>
#include <string>
#include <vector>

using namespace winrt::Windows::UI::Core;
using namespace winrt::Windows::UI::Xaml;

// {D7A91E42-6F38-4C1B-9A25-8E31D7003112}
static const CLSID CLSID_DruToTaskbarTap =
{ 0xd7a91e42, 0x6f38, 0x4c1b, { 0x9a, 0x25, 0x8e, 0x31, 0xd7, 0x00, 0x31, 0x12 } };

static constexpr wchar_t kSharedMemName[] = L"Local\\DruTo_TaskbarTap_State_v1";
static constexpr wchar_t kStateEventName[] = L"Local\\DruTo_TaskbarTap_Event_v1";

struct DruToTapSharedState
{
    uint32_t version;
    uint32_t hideBackground;    // 1 = hide BackgroundFill & BackgroundStroke, 0 = restore Windows default
    uint32_t hideStroke;        // 1 = hide BackgroundStroke
    uint32_t hostPid;           // DruToSmartAssistant.exe PID (auto-restore on host exit/crash)
    uint32_t tapAlive;          // Written by TAP = 1 while active
    uint32_t foundElements;     // Count of tracked BackgroundFill / BackgroundStroke nodes
    uint32_t unloadRequested;   // Set to 1 by host to cleanly detach
    uint32_t reserved;
};

static std::atomic<long> g_dllRefCount{ 0 };

struct TrackedElement
{
    InstanceHandle handle = 0;
    bool isStroke = false;
    winrt::weak_ref<UIElement> element;
    int64_t propToken = 0;
};

class DruToTapSite : public IObjectWithSite, public IVisualTreeServiceCallback2
{
public:
    DruToTapSite()
    {
        g_dllRefCount.fetch_add(1);
    }

    ~DruToTapSite()
    {
        Shutdown();
        g_dllRefCount.fetch_sub(1);
    }

    // IUnknown
    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        if (riid == IID_IUnknown || riid == IID_IObjectWithSite)
        {
            *ppv = static_cast<IObjectWithSite*>(this);
            AddRef();
            return S_OK;
        }
        if (riid == __uuidof(IVisualTreeServiceCallback) || riid == __uuidof(IVisualTreeServiceCallback2))
        {
            *ppv = static_cast<IVisualTreeServiceCallback2*>(this);
            AddRef();
            return S_OK;
        }
        *ppv = nullptr;
        return E_NOINTERFACE;
    }

    ULONG STDMETHODCALLTYPE AddRef() override
    {
        return static_cast<ULONG>(m_refCount.fetch_add(1) + 1);
    }

    ULONG STDMETHODCALLTYPE Release() override
    {
        long count = m_refCount.fetch_sub(1) - 1;
        if (count == 0) delete this;
        return static_cast<ULONG>(count);
    }

    // IObjectWithSite
    HRESULT STDMETHODCALLTYPE SetSite(IUnknown* pUnkSite) override
    {
        if (!pUnkSite)
        {
            Shutdown();
            return S_OK;
        }

        m_site.copy_from(pUnkSite);
        m_xamlDiagnostics = m_site.try_as<IXamlDiagnostics>();
        m_visualTreeService = m_site.try_as<IVisualTreeService3>();

        OpenSharedMemory();

        if (m_visualTreeService)
        {
            m_visualTreeService->AdviseVisualTreeChange(this);
        }

        StartWatcherThread();
        return S_OK;
    }

    HRESULT STDMETHODCALLTYPE GetSite(REFIID riid, void** ppvSite) override
    {
        if (!ppvSite) return E_POINTER;
        if (!m_site)
        {
            *ppvSite = nullptr;
            return E_FAIL;
        }
        return m_site->QueryInterface(riid, ppvSite);
    }

    // IVisualTreeServiceCallback
    HRESULT STDMETHODCALLTYPE OnVisualTreeChange(
        ParentChildRelation /*relation*/,
        VisualElement element,
        VisualMutationType mutationType) override
    {
        try
        {
            if (mutationType == Remove)
            {
                std::lock_guard<std::mutex> lock(m_mutex);
                for (auto it = m_tracked.begin(); it != m_tracked.end(); ++it)
                {
                    if (it->handle == element.Handle)
                    {
                        m_tracked.erase(it);
                        UpdateFoundCountLocked();
                        break;
                    }
                }
                return S_OK;
            }

            if (mutationType == Add && element.Name)
            {
                bool isFill = (_wcsicmp(element.Name, L"BackgroundFill") == 0);
                bool isStroke = (_wcsicmp(element.Name, L"BackgroundStroke") == 0);

                if (isFill || isStroke)
                {
                    TrackElement(element.Handle, isStroke);
                }
            }
        }
        catch (...) {}
        return S_OK;
    }

    // IVisualTreeServiceCallback2
    HRESULT STDMETHODCALLTYPE OnElementStateChanged(
        InstanceHandle /*element*/,
        VisualElementState /*elementState*/,
        LPCWSTR /*context*/) noexcept override
    {
        return S_OK;
    }

private:
    void OpenSharedMemory()
    {
        m_hMap = OpenFileMappingW(FILE_MAP_ALL_ACCESS, FALSE, kSharedMemName);
        if (m_hMap)
        {
            m_shared = static_cast<DruToTapSharedState*>(
                MapViewOfFile(m_hMap, FILE_MAP_ALL_ACCESS, 0, 0, sizeof(DruToTapSharedState)));
            if (m_shared)
            {
                m_shared->tapAlive = 1;
            }
        }
        m_hEvent = OpenEventW(SYNCHRONIZE, FALSE, kStateEventName);
    }

    bool ShouldHide(bool isStroke) const
    {
        if (!m_shared || m_stopping.load()) return false;
        return isStroke ? (m_shared->hideStroke != 0 || m_shared->hideBackground != 0) : (m_shared->hideBackground != 0);
    }

    void UpdateFoundCountLocked()
    {
        if (m_shared) m_shared->foundElements = static_cast<uint32_t>(m_tracked.size());
    }

    void TrackElement(InstanceHandle handle, bool isStroke)
    {
        if (!m_xamlDiagnostics) return;

        winrt::com_ptr<IInspectable> insp;
        if (FAILED(m_xamlDiagnostics->GetIInspectableFromHandle(handle, insp.put())) || !insp)
            return;

        auto uiEl = insp.try_as<UIElement>();
        if (!uiEl) return;

        auto weak = winrt::make_weak(uiEl);
        {
            std::lock_guard<std::mutex> lock(m_mutex);
            for (const auto& t : m_tracked)
                if (t.handle == handle) return;

            TrackedElement item;
            item.handle = handle;
            item.isStroke = isStroke;
            item.element = weak;
            m_tracked.push_back(item);
            UpdateFoundCountLocked();
        }

        // Dispatch onto the XAML UI thread to apply initial opacity & guard against Explorer resetting it!
        auto dispatcher = uiEl.Dispatcher();
        if (!dispatcher) return;

        AddRef(); // Keep TAP alive while async callback runs
        dispatcher.RunAsync(CoreDispatcherPriority::Normal, [this, weak, handle, isStroke]()
        {
            try
            {
                if (auto el = weak.get())
                {
                    // Guard: if Explorer tries to reset Opacity back to 1.0 while Taskbar Studio is active, keep it 0.0!
                    auto token = el.RegisterPropertyChangedCallback(
                        UIElement::OpacityProperty(),
                        [this, isStroke](DependencyObject const& sender, DependencyProperty const&)
                        {
                            try
                            {
                                if (ShouldHide(isStroke))
                                {
                                    auto u = sender.try_as<UIElement>();
                                    if (u && u.Opacity() > 0.001) u.Opacity(0.0);
                                }
                            }
                            catch (...) {}
                        });

                    {
                        std::lock_guard<std::mutex> lock(m_mutex);
                        for (auto& t : m_tracked)
                        {
                            if (t.handle == handle) { t.propToken = token; break; }
                        }
                    }

                    if (ShouldHide(isStroke))
                        el.Opacity(0.0);
                }
            }
            catch (...) {}
            Release();
        });
    }

    void ApplyCurrentStateToAll(bool forceRestore)
    {
        std::vector<TrackedElement> copy;
        {
            std::lock_guard<std::mutex> lock(m_mutex);
            copy = m_tracked;
        }

        for (const auto& item : copy)
        {
            try
            {
                if (auto el = item.element.get())
                {
                    bool hide = !forceRestore && ShouldHide(item.isStroke);
                    auto dispatcher = el.Dispatcher();
                    if (dispatcher)
                    {
                        auto weak = item.element;
                        int64_t tok = item.propToken;
                        dispatcher.RunAsync(CoreDispatcherPriority::Normal, [weak, hide, forceRestore, tok]()
                        {
                            try
                            {
                                if (auto u = weak.get())
                                {
                                    if (forceRestore && tok != 0)
                                        u.UnregisterPropertyChangedCallback(UIElement::OpacityProperty(), tok);
                                    u.Opacity(hide ? 0.0 : 1.0);
                                }
                            }
                            catch (...) {}
                        });
                    }
                }
            }
            catch (...) {}
        }
    }

    void StartWatcherThread()
    {
        m_stopEvent = CreateEventW(nullptr, TRUE, FALSE, nullptr);
        AddRef();
        m_watcherThread = CreateThread(nullptr, 0, [](LPVOID param) -> DWORD
        {
            auto* self = static_cast<DruToTapSite*>(param);
            self->WatcherLoop();
            self->Release();
            return 0;
        }, this, 0, nullptr);
    }

    void WatcherLoop()
    {
        HANDLE hHost = nullptr;
        if (m_shared && m_shared->hostPid > 4)
            hHost = OpenProcess(SYNCHRONIZE, FALSE, m_shared->hostPid);

        while (!m_stopping.load())
        {
            HANDLE handles[3];
            DWORD count = 0;
            handles[count++] = m_stopEvent;
            if (m_hEvent) handles[count++] = m_hEvent;
            if (hHost) handles[count++] = hHost;

            DWORD wait = WaitForMultipleObjects(count, handles, FALSE, 1500);
            if (m_stopping.load()) break;

            // Host process exited or crashed -> automatically restore taskbar!
            if (hHost && wait == WAIT_OBJECT_0 + (m_hEvent ? 2 : 1))
            {
                m_stopping.store(true);
                ApplyCurrentStateToAll(true);
                if (m_shared) m_shared->tapAlive = 0;
                break;
            }

            if (m_shared && m_shared->unloadRequested != 0)
            {
                m_stopping.store(true);
                ApplyCurrentStateToAll(true);
                m_shared->tapAlive = 0;
                break;
            }

            ApplyCurrentStateToAll(false);
        }

        if (hHost) CloseHandle(hHost);

        if (m_visualTreeService)
        {
            try { m_visualTreeService->UnadviseVisualTreeChange(this); } catch (...) {}
        }
    }

    void Shutdown()
    {
        if (m_stopping.exchange(true)) return;
        if (m_stopEvent) SetEvent(m_stopEvent);

        ApplyCurrentStateToAll(true);

        if (m_watcherThread && GetCurrentThreadId() != GetThreadId(m_watcherThread))
        {
            WaitForSingleObject(m_watcherThread, 1500);
            CloseHandle(m_watcherThread);
            m_watcherThread = nullptr;
        }
        if (m_stopEvent) { CloseHandle(m_stopEvent); m_stopEvent = nullptr; }

        if (m_visualTreeService)
        {
            try { m_visualTreeService->UnadviseVisualTreeChange(this); } catch (...) {}
            m_visualTreeService = nullptr;
        }
        m_xamlDiagnostics = nullptr;
        m_site = nullptr;

        if (m_shared)
        {
            m_shared->tapAlive = 0;
            UnmapViewOfFile(m_shared);
            m_shared = nullptr;
        }
        if (m_hMap) { CloseHandle(m_hMap); m_hMap = nullptr; }
        if (m_hEvent) { CloseHandle(m_hEvent); m_hEvent = nullptr; }
    }

    std::atomic<long> m_refCount{ 1 };
    std::atomic<bool> m_stopping{ false };
    std::mutex m_mutex;
    std::vector<TrackedElement> m_tracked;

    winrt::com_ptr<IUnknown> m_site;
    winrt::com_ptr<IXamlDiagnostics> m_xamlDiagnostics;
    winrt::com_ptr<IVisualTreeService3> m_visualTreeService;

    HANDLE m_hMap = nullptr;
    DruToTapSharedState* m_shared = nullptr;
    HANDLE m_hEvent = nullptr;
    HANDLE m_stopEvent = nullptr;
    HANDLE m_watcherThread = nullptr;
};

class DruToTapFactory : public IClassFactory
{
public:
    DruToTapFactory() { g_dllRefCount.fetch_add(1); }
    ~DruToTapFactory() { g_dllRefCount.fetch_sub(1); }

    HRESULT STDMETHODCALLTYPE QueryInterface(REFIID riid, void** ppv) override
    {
        if (!ppv) return E_POINTER;
        if (riid == IID_IUnknown || riid == IID_IClassFactory)
        {
            *ppv = static_cast<IClassFactory*>(this);
            AddRef();
            return S_OK;
        }
        *ppv = nullptr;
        return E_NOINTERFACE;
    }

    ULONG STDMETHODCALLTYPE AddRef() override { return static_cast<ULONG>(m_ref.fetch_add(1) + 1); }
    ULONG STDMETHODCALLTYPE Release() override
    {
        long c = m_ref.fetch_sub(1) - 1;
        if (c == 0) delete this;
        return static_cast<ULONG>(c);
    }

    HRESULT STDMETHODCALLTYPE CreateInstance(IUnknown* pUnkOuter, REFIID riid, void** ppvObject) override
    {
        if (pUnkOuter) return CLASS_E_NOAGGREGATION;
        auto* site = new (std::nothrow) DruToTapSite();
        if (!site) return E_OUTOFMEMORY;
        HRESULT hr = site->QueryInterface(riid, ppvObject);
        site->Release();
        return hr;
    }

    HRESULT STDMETHODCALLTYPE LockServer(BOOL fLock) override
    {
        if (fLock) g_dllRefCount.fetch_add(1);
        else g_dllRefCount.fetch_sub(1);
        return S_OK;
    }

private:
    std::atomic<long> m_ref{ 1 };
};

BOOL APIENTRY DllMain(HMODULE hModule, DWORD reason, LPVOID)
{
    if (reason == DLL_PROCESS_ATTACH)
        DisableThreadLibraryCalls(hModule);
    return TRUE;
}

STDAPI DllGetClassObject(REFCLSID rclsid, REFIID riid, LPVOID* ppv)
{
    if (!ppv) return E_POINTER;
    if (rclsid != CLSID_DruToTaskbarTap) return CLASS_E_CLASSNOTAVAILABLE;

    auto* factory = new (std::nothrow) DruToTapFactory();
    if (!factory) return E_OUTOFMEMORY;
    HRESULT hr = factory->QueryInterface(riid, ppv);
    factory->Release();
    return hr;
}

STDAPI DllCanUnloadNow()
{
    return g_dllRefCount.load() == 0 ? S_OK : S_FALSE;
}
