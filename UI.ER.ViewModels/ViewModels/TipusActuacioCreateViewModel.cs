using System.Reactive;
using ReactiveUI;
using ReactiveUI.Validation.Extensions;
using Dtoo = DTO.o.DTOs;
using System.Threading.Tasks;
using BusinessLayer.Abstract.Services;
using Dtoi = DTO.i.DTOs;
using System.Linq;
using System.Collections.Generic;
using BusinessLayer.Abstract.Exceptions;
using DynamicData.Binding;
using BusinessLayer.Abstract.Generic;

namespace UI.ER.ViewModels.ViewModels
{
    public class TipusActuacioCreateViewModel : ViewModelBase, ISubmitViewModel<Dtoo.TipusActuacio>
    {

        private readonly IServiceFactory _serveis;

        public TipusActuacioCreateViewModel(IServiceFactory serveis)
        {
            _serveis = serveis;

            SubmitCommand = ReactiveCommand.CreateFromTask(CreateData, this.IsValid());

            SetValidations();
        }

        // Les mateixes regles que comprova el servei, avançades aquí perquè l'error es
        // pinti al camp mentre s'escriu i no en una llista després de desar.
        private void SetValidations()
        {
            this.ValidationRule(
                x => x.Nom,
                value => !string.IsNullOrWhiteSpace(value),
                "Cal informar el nom");
        }

        private string _Codi = string.Empty;
        public string Codi
        {
            get => _Codi;
            set => this.RaiseAndSetIfChanged(ref _Codi, value);
        }
        private string _Nom = string.Empty;
        public string Nom
        {
            get => _Nom;
            set => this.RaiseAndSetIfChanged(ref _Nom, value);
        }

        private void DTO2ModelView(Dtoo.TipusActuacio? data)
        {
            if (data == null) return;

            Codi = data.Codi;
            Nom = data.Nom;
        }
        private void BrokenRules2ModelView(List<BrokenRule> brokenRules)
        {
            BrokenRules.Clear();
            BrokenRules.AddRange(brokenRules.Select(x => x.Message));
        }
        public virtual async Task<Dtoo.TipusActuacio?> CreateData()
        {
            BrokenRules.Clear();

            // preparar paràmetres
            var Parms = new Dtoi.TipusActuacioCreateParms(Codi, Nom, true);

            // cridar backend
            using var bl = _serveis.GetBLOperation<ITipusActuacioCreate>();
            var dto = await bl.Create(Parms);
            var data = dto.Data;

            // actualitzar dades amb el resultat
            DTO2ModelView(data);
            BrokenRules2ModelView(dto.BrokenRules);

            return data;
        }

        public ObservableCollectionExtended<string> BrokenRules { get; } = new();

        public ReactiveCommand<Unit, Dtoo.TipusActuacio?> SubmitCommand { get; }



    }
}