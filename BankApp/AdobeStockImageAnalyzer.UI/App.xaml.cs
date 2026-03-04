using System;
using System.Windows;
using AdobeStockImageAnalyzer.Application.DependencyInjection;
using AdobeStockImageAnalyzer.Infrastructure.DependencyInjection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AdobeStockImageAnalyzer.UI;

public partial class App : System.Windows.Application
{
    private IHost? _host;

    /// <summary>
    /// Configure and build the generic host that backs the WPF application.
    /// This gives us a single, centralized DI container and logging pipeline.
    /// </summary>
    private static IHostBuilder CreateHostBuilder() =>
        Host.CreateDefaultBuilder()
            .ConfigureLogging(builder =>
            {
                builder.ClearProviders();
                builder.AddConsole();
            })
            .ConfigureServices((_, services) =>
            {
                services
                    .AddApplication()
                    .AddInfrastructure();

                // UI registrations.
                services.AddSingleton<MainWindow>();
                services.AddSingleton<ViewModels.MainWindowViewModel>();
            });

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _host = CreateHostBuilder().Build();

        // Warm up DI and logging early so startup errors surface quickly.
        _host.Start();

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync(TimeSpan.FromSeconds(5));
            _host.Dispose();
        }

        base.OnExit(e);
    }
}
