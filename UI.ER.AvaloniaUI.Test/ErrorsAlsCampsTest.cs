using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Microsoft.Extensions.DependencyInjection;
using UI.ER.AvaloniaUI.Controls;
using UI.ER.AvaloniaUI.Pages;
using UI.ER.AvaloniaUI.Services;
using UI.ER.AvaloniaUI.Test.Headless;
using UI.ER.ViewModels.ViewModels;
using Xunit;

namespace UI.ER.AvaloniaUI.Test
{
    /// <summary>
    /// Una regla de validació trencada desactiva el botó de desar. Si a més no es pinta
    /// enlloc, l'usuari es queda davant d'un botó gris sense saber què li falta: és el
    /// que passava amb les dates i amb els camps de selecció, que són controls compostos
    /// i es quedaven l'error sense reenviar-lo al <c>TextBox</c> de dins.
    /// </summary>
    /// <remarks>
    /// Obren els formularis de debò, amb el tema de debò, sobre una base de dades buida.
    /// Amb la variable d'entorn <c>CAPTURES</c> apuntant a una carpeta, a més hi deixen
    /// un PNG de cada formulari.
    /// </remarks>
    public class ErrorsAlsCampsTest
    {
        public static IEnumerable<object[]> FormularisDAlta()
            => Vistes.Finestres
                .Where(v => v.Name.EndsWith("CreateWindow", StringComparison.Ordinal))
                .Select(v => new object[] { v });

        [AvaloniaTheory]
        [MemberData(nameof(FormularisDAlta))]
        public void TotaReglaTrencadaEsVeuEnAlgunCamp(Type formulari)
        {
            // Per comprensió sobre els formularis reals: un d'alta nou entra sol aquí, i
            // si lliga una propietat validada a un control que no en pinta l'error, fa
            // vermell.
            using var contenidor = new Contenidor();
            var finestra = Obre(contenidor, formulari);

            var trencades = ErrorsDelViewModel(finestra);
            var pintades = ErrorsPintats(finestra);
            Captura(finestra, formulari.Name);

            Assert.NotEmpty(trencades); // un formulari d'alta en blanc no es pot desar
            Assert.True(trencades.All(pintades.Contains),
                $"{formulari.Name}: regles trencades que cap camp ensenya: "
                + string.Join(" | ", trencades.Except(pintades)));

            finestra.Close();
        }

        [AvaloniaFact]
        public void UnaDataMalEscritaEsMarcaAlCampIEsDesmarcaEnCorregirla()
        {
            using var contenidor = new Contenidor();
            var finestra = Obre(contenidor, typeof(AlumneCreateWindow));
            var data = finestra.GetVisualDescendants().OfType<DateInput>().First()
                .GetVisualDescendants().OfType<TextBox>().Single();

            Assert.False(DataValidationErrors.GetHasErrors(data)); // opcional: en blanc val

            data.Text = "31.02.2026";
            Bombeja();
            Captura(finestra, "AlumneCreateWindow-data-incorrecta");
            Assert.Contains("Comprova el format de la data: dd.mm.aaaa", Missatges(data));

            data.Text = "28.02.2026";
            Bombeja();
            Assert.False(DataValidationErrors.GetHasErrors(data));

            finestra.Close();
        }

        [AvaloniaFact]
        public void UnCampDeSeleccioObligatoriBuitEsMarca()
        {
            using var contenidor = new Contenidor();
            var finestra = Obre(contenidor, typeof(ActuacioCreateWindow));
            var vm = (ActuacioCreateViewModel)finestra.DataContext!;

            var alumne = finestra.GetVisualDescendants().OfType<LookupInput>()
                .Single(l => l.Label == "Alumne")
                .GetVisualDescendants().OfType<TextBox>().Single();

            Assert.Contains("Cal informar l'alumne sobre el que es fa l'actuació", Missatges(alumne));

            vm.AlumneTxt = "Pons, Laia";
            Bombeja();
            Assert.False(DataValidationErrors.GetHasErrors(alumne));

            finestra.Close();
        }

        [AvaloniaFact]
        public void LaDataDeLActuacioEsObligatoria()
        {
            // Abans la regla la donava per bona en blanc, el botó s'activava i desar
            // petava amb un MomentDeLactuacio!.Value sobre null.
            using var contenidor = new Contenidor();
            var finestra = Obre(contenidor, typeof(ActuacioCreateWindow));
            var vm = (ActuacioCreateViewModel)finestra.DataContext!;

            vm.MomentDeLactuacioTxt = string.Empty;
            Bombeja();

            Assert.Contains("Cal informar la data de l'actuació: dd.mm.aaaa", ErrorsPintats(finestra));

            finestra.Close();
        }

        [AvaloniaTheory]
        [MemberData(nameof(FormularisDAlta))]
        public void AmbReglesTrencadesNoEsPotDesar(Type formulari)
        {
            using var contenidor = new Contenidor();
            var finestra = Obre(contenidor, formulari);

            var desar = finestra.DataContext!.GetType().GetProperty("SubmitCommand")!
                .GetValue(finestra.DataContext) as System.Windows.Input.ICommand;

            Assert.False(desar!.CanExecute(null));

            finestra.Close();
        }

        private static Window Obre(Contenidor contenidor, Type formulari)
        {
            var finestra = (Window)typeof(IWindowFactory)
                .GetMethod(nameof(IWindowFactory.Get))!
                .MakeGenericMethod(formulari)
                .Invoke(contenidor.GetRequiredService<IWindowFactory>(), [Array.Empty<object>()])!;

            finestra.Show();
            Bombeja();

            return finestra;
        }

        /// <summary>
        /// Deixa acabar la càrrega inicial dels ViewModels, que és asíncrona i toca la
        /// base de dades fora del fil de la UI.
        /// </summary>
        private static void Bombeja()
        {
            for (var i = 0; i < 10; i++)
            {
                Dispatcher.UIThread.RunJobs();
                Thread.Sleep(10);
            }
        }

        private static List<string> ErrorsDelViewModel(Window finestra)
            => ((INotifyDataErrorInfo)finestra.DataContext!).GetErrors(null)
                .Cast<object>()
                .Select(e => e.ToString()!)
                .ToList();

        /// <summary>
        /// El que es veu de debò: els textos pintats a la finestra. Que el control tingui
        /// l'error apuntat no compta, perquè hi ha plantilles que no l'ensenyen.
        /// </summary>
        private static List<string> ErrorsPintats(Window finestra)
            => finestra.GetVisualDescendants().OfType<TextBlock>()
                .Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text))
                .Select(t => t.Text!)
                .ToList();

        private static IEnumerable<string> Missatges(Control control)
            => (DataValidationErrors.GetErrors(control) ?? []).Select(e => e.ToString()!);

        private static void Captura(Window finestra, string nom)
        {
            if (Environment.GetEnvironmentVariable("CAPTURES") is not { Length: > 0 } carpeta)
                return;

            // Els missatges d'error entren amb una animació d'opacitat d'un segon.
            for (var i = 0; i < 12; i++)
            {
                Thread.Sleep(100);
                Dispatcher.UIThread.RunJobs();
                AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            }

            finestra.CaptureRenderedFrame()?.Save(Path.Combine(carpeta, nom + ".png"));
        }
    }
}
