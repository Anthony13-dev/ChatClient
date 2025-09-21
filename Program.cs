//using Microsoft.AspNetCore.Components.Web;
//using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
//using ChatClient;

//var builder = WebAssemblyHostBuilder.CreateDefault(args);
//builder.RootComponents.Add<App>("#app");
//builder.RootComponents.Add<HeadOutlet>("head::after");

//builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

//await builder.Build().RunAsync();

using ChatClient;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using System.Net.NetworkInformation;


var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");


// Set your backend base address (adjust port printed by ChatApp)
var backend = builder.Configuration["BackendBase"] ?? "http://localhost:5091";//"http://localhost:5189";


builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(backend) });
builder.Services.AddScoped<AppState>();


await builder.Build().RunAsync();
