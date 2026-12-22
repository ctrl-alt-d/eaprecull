using System;
using Avalonia;
using Avalonia.Headless;
using BusinessLayer.DI;
using DataLayer;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using ReactiveUI.Avalonia;
using UI.ER.AvaloniaUI.DI;
using UI.ER.AvaloniaUI.Test.Headless;

[assembly: AvaloniaTestApplication(typeof(AppDeProva))]

namespace UI.ER.AvaloniaUI.Test.Headless
{
    /// <summary>
    /// L'aplicació de debò —els seus estils, el seu tema, les seves vistes— però sense
    /// finestra ni base de dades de l'usuari: és el que permet obrir un formulari real
    /// dins d'un test i mirar què pinta.
    /// </summary>
    /// <remarks>
    /// Hereta d'<see cref="App"/> perquè es carregui <c>App.axaml</c>, i només en
    /// sobreescriu l'arrencada: la de producció munta el contenidor contra el
    /// <c>BaseDeDades.db</c> de Documents i hi aplica migracions.
    /// </remarks>
    public class AppDeProva : App
    {
        public static AppBuilder BuildAvaloniaApp()
            => AppBuilder
                .Configure<AppDeProva>()
                .UseSkia()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .UseReactiveUI();

        public override void OnFrameworkInitializationCompleted() { }
    }

    /// <summary>
    /// El contenidor sencer de l'aplicació sobre una base de dades en memòria, buida i
    /// amb les migracions posades. Una per test.
    /// </summary>
    internal sealed class Contenidor : IServiceProvider, IDisposable
    {
        private readonly SqliteConnection _guardia;
        private readonly ServiceProvider _serveis;

        public Contenidor()
        {
            var cadena = $"Data Source={Guid.NewGuid():N};Mode=Memory;Cache=Shared";

            // Una base de dades en memòria viu mentre hi hagi una connexió oberta.
            _guardia = new SqliteConnection(cadena);
            _guardia.Open();

            var services = new ServiceCollection();
            services.AddDbContextFactory<AppDbContext>(opt =>
                opt.UseSqlite(cadena)
                   .ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning)));

            _serveis = services
                .BusinessLayerConfigureServices()
                .UIConfigureServices()
                .BuildServiceProvider();

            using var context = _serveis
                .GetRequiredService<IDbContextFactory<AppDbContext>>()
                .CreateDbContext();
            context.Database.Migrate();
        }

        public object? GetService(Type serviceType) => _serveis.GetService(serviceType);

        public void Dispose()
        {
            _serveis.Dispose();
            _guardia.Dispose();
        }
    }
}
