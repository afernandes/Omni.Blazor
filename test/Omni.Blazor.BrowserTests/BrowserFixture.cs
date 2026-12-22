using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Playwright;

namespace Omni.Blazor.BrowserTests;

public sealed class BrowserFixture : IAsyncLifetime
{
    private readonly List<string> _serverOutput = [];
    private Process? _server;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public string BaseUrl { get; private set; } = string.Empty;

    /// <summary>
    /// True when serving the prepared GitHub Pages artifact instead of running a host.
    /// Some things only exist in that artifact — the workflow assembles them.
    /// </summary>
    public bool ServesPreparedSite { get; private set; }

    public ValueTask InitializeAsync() => StartAsync(null);

    internal ValueTask StartUploadHostAsync(string environment) => StartAsync(environment);

    internal ValueTask StartTemplatesAsync() => StartAsync(null, templates: true);

    internal ValueTask StartCircuitHostAsync(int? port = null)
        => StartAsync(null, circuitOnly: true, circuitPort: port);

    private async ValueTask StartAsync(string? uploadEnvironment, bool templates = false,
        bool circuitOnly = false, int? circuitPort = null)
    {
        string repositoryRoot = FindRepositoryRoot();
        string configuration = Environment.GetEnvironmentVariable("OMNI_BROWSER_CONFIGURATION") ?? "Release";
        string hostMode = Environment.GetEnvironmentVariable("OMNI_BROWSER_HOST") ?? "server";
        string pathBase = NormalizePathBase(Environment.GetEnvironmentVariable("OMNI_BROWSER_PATH_BASE"));
        string? staticRoot = Environment.GetEnvironmentVariable("OMNI_BROWSER_STATIC_ROOT");
        if (templates)
        {
            staticRoot = null;
            pathBase = "";
        }
        ServesPreparedSite = !string.IsNullOrWhiteSpace(staticRoot);
        string project = hostMode.Equals("wasm", StringComparison.OrdinalIgnoreCase)
            ? "src/Forneria.Demo/Forneria.Demo.Wasm/Forneria.Demo.Wasm.csproj"
            : "src/Forneria.Demo/Forneria.Demo/Forneria.Demo.csproj";
        if (templates)
            project = "src/Omni.Templates/Omni.Templates.Host/Omni.Templates.Host.csproj";
        int port = circuitPort ?? ReservePort();
        string origin = $"http://127.0.0.1:{port}";
        BaseUrl = $"{origin}{pathBase}";

        ProcessStartInfo startInfo = string.IsNullOrWhiteSpace(staticRoot)
            ? CreateDotNetHost(repositoryRoot, project, configuration, origin)
            : CreateStaticHost(repositoryRoot, staticRoot, pathBase, port);
        if (uploadEnvironment is not null)
            startInfo.ArgumentList.Insert(1, "--no-launch-profile");
        startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = uploadEnvironment ?? "Development";
        startInfo.Environment["DOTNET_ENVIRONMENT"] = uploadEnvironment ?? "Development";
        startInfo.Environment["DemoUploads__Enabled"] = uploadEnvironment is null ? "false" : "true";
        startInfo.Environment["DOTNET_NOLOGO"] = "true";

        _server = new Process { StartInfo = startInfo, EnableRaisingEvents = true };
        _server.OutputDataReceived += CaptureServerOutput;
        _server.ErrorDataReceived += CaptureServerOutput;
        if (!_server.Start()) throw new InvalidOperationException("The showcase server did not start.");
        _server.BeginOutputReadLine();
        _server.BeginErrorReadLine();

        try
        {
            await WaitForServerAsync();
            if (uploadEnvironment is not null || circuitOnly) return;
            _playwright = await Playwright.CreateAsync();
            IBrowserType browserType = (Environment.GetEnvironmentVariable("OMNI_BROWSER_ENGINE") ?? "chromium").ToLowerInvariant() switch
            {
                "chromium" => _playwright.Chromium,
                "firefox" => _playwright.Firefox,
                "webkit" => _playwright.Webkit,
                var unsupported => throw new InvalidOperationException($"Unsupported browser engine: {unsupported}")
            };
            _browser = await browserType.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true
            });
        }
        catch
        {
            try { await DisposeAsync(); }
            catch { /* Preserve the initialization exception. */ }
            throw;
        }
    }

    private static ProcessStartInfo CreateDotNetHost(
        string repositoryRoot,
        string project,
        string configuration,
        string origin)
    {
        ProcessStartInfo startInfo = new("dotnet")
        {
            WorkingDirectory = repositoryRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("run");
        startInfo.ArgumentList.Add("--project");
        startInfo.ArgumentList.Add(project);
        startInfo.ArgumentList.Add("--configuration");
        startInfo.ArgumentList.Add(configuration);
        startInfo.ArgumentList.Add("--no-build");
        startInfo.ArgumentList.Add("--");
        startInfo.ArgumentList.Add("--urls");
        startInfo.ArgumentList.Add(origin);
        return startInfo;
    }

    private static ProcessStartInfo CreateStaticHost(
        string repositoryRoot,
        string staticRoot,
        string pathBase,
        int port)
    {
        ProcessStartInfo startInfo = new("python")
        {
            WorkingDirectory = repositoryRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("scripts/serve_github_pages.py");
        startInfo.ArgumentList.Add("--directory");
        startInfo.ArgumentList.Add(Path.GetFullPath(staticRoot, repositoryRoot));
        startInfo.ArgumentList.Add("--path-base");
        startInfo.ArgumentList.Add(pathBase);
        startInfo.ArgumentList.Add("--port");
        startInfo.ArgumentList.Add(port.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return startInfo;
    }

    public async Task<IBrowserContext> CreateContextAsync(bool hasTouch = false, int width = 1280, int height = 900)
    {
        ObjectDisposedException.ThrowIf(_browser is null, this);
        IBrowserContext context = await _browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = width, Height = height },
            HasTouch = hasTouch,
            ReducedMotion = ReducedMotion.Reduce,
            // Library strings resolve against the browser's UI culture now, so without a
            // fixed locale every assertion on one of them depends on the agent: the CI
            // Chromium is en-US and rendered "Confirm" where the suite expects "Confirmar".
            // Pinning it keeps these tests about behaviour rather than about language.
            Locale = "pt-BR"
        });
        context.SetDefaultTimeout(15_000);
        await context.AddInitScriptAsync(NavigationFocusRecorder);
        return context;
    }

    /// <summary>
    /// Records that the framework's post-navigation focus has happened.
    ///
    /// Routes.razor carries the template's &lt;FocusOnNavigate Selector="h1" /&gt;, which
    /// moves focus to the page heading — and it runs on the interactive render, which is
    /// later than every readiness signal a test can see: the DOM is complete, the data is
    /// right and aria-busy has already cleared. Anything focused before that point loses
    /// focus to the heading without warning, and a key pressed on it is delivered to the
    /// heading instead. Runs as an init script so the listener is installed before any
    /// page script, and re-runs on each navigation so the flag tracks the current page.
    /// </summary>
    private const string NavigationFocusRecorder =
        """
        window.__omniNavigationFocusLanded = false;
        window.addEventListener(
            'focusin',
            event => {
                if (event.target?.tagName === 'H1') window.__omniNavigationFocusLanded = true;
            },
            true);
        """;

    /// <summary>
    /// Waits until <c>FocusOnNavigate</c> has moved focus to the page heading. Call this
    /// after navigating and before focusing anything, or the framework will take the focus
    /// back mid-test. See <see cref="NavigationFocusRecorder"/>.
    /// </summary>
    public static async Task WaitForNavigationFocusAsync(IPage page)
    {
        var phase = "bootstrap";
        try
        {
            // The WASM host replaces its placeholder before FocusOnNavigate runs.
            // Give cold runtime startup a separate budget without relaxing focus assertions.
            await using var boot = await page.WaitForFunctionAsync(
                "() => !document.querySelector('#app > [data-omni-boot]')",
                options: new() { PollingInterval = 100, Timeout = 30_000 });
            phase = "focus";
            await using var signal = await page.WaitForFunctionAsync(
                "() => window.__omniNavigationFocusLanded === true",
                options: new() { PollingInterval = 50 });
        }
        catch (TimeoutException timeout) when (!page.IsClosed)
        {
            // Distinguish a slow boot from missing markup or focus without logging field values.
            var state = await page.EvaluateAsync<string>("""
                () => JSON.stringify({
                    document: document.readyState,
                    heading: !!document.querySelector('h1'),
                    active: document.activeElement?.tagName,
                    focusRecorded: window.__omniNavigationFocusLanded,
                    elapsedMs: Math.round(performance.now())
                })
                """);
            throw new TimeoutException($"Navigation {phase} timed out. {state}", timeout);
        }
    }

    /// <summary>
    /// Opens a page, optionally slowing its main thread down by
    /// <c>OMNI_BROWSER_CPU_THROTTLE</c> (a CDP multiplier — 20 means twenty times slower).
    /// Timing races here do not reproduce on a developer machine at full speed; throttling
    /// is what turns "flaky on CI" into something reproducible on the first attempt.
    /// </summary>
    public static async Task<IPage> NewPageAsync(IBrowserContext context)
    {
        IPage page = await context.NewPageAsync();
        if (!int.TryParse(Environment.GetEnvironmentVariable("OMNI_BROWSER_CPU_THROTTLE"), out int rate)
            || rate <= 1)
        {
            return page;
        }

        ICDPSession session = await context.NewCDPSessionAsync(page);
        await session.SendAsync("Emulation.setCPUThrottlingRate", new Dictionary<string, object>
        {
            ["rate"] = rate
        });
        return page;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            if (_browser is not null) await _browser.DisposeAsync();
        }
        finally
        {
            _playwright?.Dispose();
            try
            {
                if (_server is { HasExited: false })
                {
                    _server.Kill(entireProcessTree: true);
                    await _server.WaitForExitAsync();
                }
            }
            finally
            {
                if (_server is not null)
                {
                    _server.OutputDataReceived -= CaptureServerOutput;
                    _server.ErrorDataReceived -= CaptureServerOutput;
                    _server.Dispose();
                }
            }
        }
    }

    private async Task WaitForServerAsync()
    {
        using HttpClient client = new() { Timeout = TimeSpan.FromSeconds(2) };
        using CancellationTokenSource timeout = new(TimeSpan.FromSeconds(60));
        while (!timeout.IsCancellationRequested)
        {
            if (_server?.HasExited == true)
                throw new InvalidOperationException($"Showcase server exited early.{Environment.NewLine}{GetServerOutput()}");
            try
            {
                using HttpResponseMessage response = await client.GetAsync(
                    $"{BaseUrl}/",
                    timeout.Token);
                if (response.StatusCode == HttpStatusCode.OK) return;
            }
            catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
            {
                // The host is still starting.
            }
            await Task.Delay(200, timeout.Token);
        }
        throw new TimeoutException($"Showcase server did not become ready.{Environment.NewLine}{GetServerOutput()}");
    }

    private string GetServerOutput()
    {
        lock (_serverOutput) return string.Join(Environment.NewLine, _serverOutput);
    }

    private void CaptureServerOutput(object sender, DataReceivedEventArgs args)
    {
        if (args.Data is null) return;
        lock (_serverOutput)
        {
            if (_serverOutput.Count == 200) _serverOutput.RemoveAt(0);
            _serverOutput.Add(args.Data);
        }
    }

    private static int ReservePort()
    {
        TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    private static string NormalizePathBase(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        string pathBase = value.Trim();
        if (pathBase.Contains('?', StringComparison.Ordinal) || pathBase.Contains('#', StringComparison.Ordinal))
            throw new InvalidOperationException("OMNI_BROWSER_PATH_BASE cannot contain a query or fragment.");
        pathBase = pathBase.Trim('/');
        return pathBase.Length == 0 ? string.Empty : $"/{pathBase}";
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Omni.Blazor.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate the Omni.Blazor repository root.");
    }

    // Settle the initial route scroll before measuring keyboard-induced movement.
    // Never reposition after the key under test.
    internal static Task PositionControlAsync(ILocator control, string block = "center") =>
        control.EvaluateAsync("""
            async (element, block) => {
                const deadline = performance.now() + 5000;
                let previous;
                let stable = 0;
                for (let frame = 0; performance.now() < deadline; frame++) {
                    if (!element.isConnected) throw Error("Control detached during positioning");
                    // Reissuing the request on every frame can race WebKit's pending scroll.
                    if (frame % 12 === 0) element.scrollIntoView({ block, behavior: "instant" });
                    await new Promise(requestAnimationFrame);
                    const r = element.getBoundingClientRect();
                    const hit = document.elementFromPoint(r.left + r.width / 2, r.top + r.height / 2);
                    // Scroll offsets are integral even when a control ends at a fractional CSS pixel.
                    const visible = element.contains(hit) && Math.round(r.top) >= 0 && Math.round(r.bottom) <= innerHeight;
                    stable = visible && Math.abs(previous - r.top) < 1 ? stable + 1 : 0;
                    if (stable >= 6) return;
                    previous = r.top;
                }
                throw Error("Control did not settle in the viewport");
            }
            """, block);

}

[CollectionDefinition(Name)]
public sealed class BrowserCollection : ICollectionFixture<BrowserFixture>
{
    public const string Name = "Omni showcase browser";
}
