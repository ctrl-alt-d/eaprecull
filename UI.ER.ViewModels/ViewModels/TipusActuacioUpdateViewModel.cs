using System.Reactive;
using ReactiveUI;
using ReactiveUI.Validation.Extensions;
using Dtoo = DTO.o.DTOs;
using CommonInterfaces;
using System.Threading.Tasks;
using BusinessLayer.Abstract.Services;
using System.Reactive.Concurrency;
using Dtoi = DTO.i.DTOs;
using System.Linq;
using DynamicData.Binding;
using BusinessLayer.Abstract.Generic;

namespace UI.ER.ViewModels.ViewModels
{
    public class TipusActuacioUpdateViewModel : ViewModelBase, ISubmitViewModel<Dtoo.TipusActuacio>, IId
    {

        private readonly IServiceFactory _serveis;

        public TipusActuacioUpdateViewModel(IServiceFactory serveis, int id)
        {
            _serveis = serveis;
            Id = id;
            RxApp.MainThreadScheduler.Schedule(LoadData);

            SubmitCommand = ReactiveCommand.CreateFromTask(UpdateData, this.IsValid());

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
        public int Id { get; }
        public string IdTxt => $"TipusActuacio #{Id}";

        private string _Codi = string.Empty;
        public string Codi
        {
            get => _Codi;
            set
            {
                // if (string.IsNullOrWhiteSpace(value))
                // {
                //     throw new NotifyDataErrorInfo("Aquest camp no pot quedat buit.");
                // }

                this.RaiseAndSetIfChanged(ref _Codi, value);
            }
        }
        private string _Nom = string.Empty;
        public string Nom
        {
            get => _Nom;
            set => this.RaiseAndSetIfChanged(ref _Nom, value);
        }

        private bool _EsActiu;
        public bool EsActiu
        {
            get { return _EsActiu; }
            protected set { this.RaiseAndSetIfChanged(ref _EsActiu, value); }
        }

        protected virtual async void LoadData()
        {
            // Clear brokenRules
            BrokenRules.Clear();

            // Backend request
            using var bl = _serveis.GetBLOperation<ITipusActuacioSet>();
            var dto = await bl.FromId(Id);

            // Update UI
            BrokenRules.AddRange(dto.BrokenRules.Select(x => x.Message));
            DTO2ModelView(dto.Data);
        }

        private void DTO2ModelView(Dtoo.TipusActuacio? data)
        {
            if (data == null) return;

            Codi = data.Codi;
            Nom = data.Nom;
            EsActiu = data.EsActiu;
        }

        public virtual async Task<Dtoo.TipusActuacio?> UpdateData()
        {
            // Clear brokenRules
            BrokenRules.Clear();

            // preparar paràmetres
            var Parms = new Dtoi.TipusActuacioUpdateParms(Id, Codi, Nom, EsActiu);

            // cridar backend
            using var bl = _serveis.GetBLOperation<ITipusActuacioUpdate>();
            var dto = await bl.Update(Parms);
            var data = dto.Data;

            // actualitzar dades amb el resultat
            DTO2ModelView(data);
            BrokenRules.AddRange(dto.BrokenRules.Select(x => x.Message));

            //
            return data;
        }

        public ObservableCollectionExtended<string> BrokenRules { get; } = new();

        public ReactiveCommand<Unit, Dtoo.TipusActuacio?> SubmitCommand { get; }


    }
}