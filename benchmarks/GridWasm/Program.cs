using GridBrowser;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Omni.Blazor;
using Radzen;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<Probe>("#app");
builder.Services.AddOmniComponents();
builder.Services.AddRadzenComponents();
await builder.Build().RunAsync();
