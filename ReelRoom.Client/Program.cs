using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using ReelRoom.Client.Interop;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.Services.AddScoped<YouTubePlayerInterop>();

await builder.Build().RunAsync();
