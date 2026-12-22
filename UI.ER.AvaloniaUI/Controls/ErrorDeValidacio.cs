using System;
using Avalonia;
using Avalonia.Controls;

namespace UI.ER.AvaloniaUI.Controls
{
    /// <summary>
    /// Reenvia al <c>TextBox</c> intern l'error de validació que ha rebut el control
    /// compost que l'embolcalla, perquè es pinti igual que en un <c>TextBox</c> lligat
    /// directament al ViewModel: etiqueta i línia en vermell, i el missatge a sota.
    /// </summary>
    /// <remarks>
    /// No n'hi ha prou amb un <c>DataValidationErrors.SetError</c>: el <c>TextBox</c>
    /// intern té el seu propi binding cap al control compost, i cada vegada que aquell
    /// binding publica un valor —en lligar-se, o en canviar el text— es declara ell
    /// mateix sense errors i esborra el que se li havia posat. Per això es guarda el
    /// darrer error i es torna a posar quan algú altre l'ha tret.
    /// </remarks>
    internal sealed class ErrorDeValidacio
    {
        private readonly Control _desti;
        private Exception? _error;

        public ErrorDeValidacio(Control desti)
        {
            _desti = desti;
            _desti.PropertyChanged += QuanCanviaElDesti;
        }

        public void Mostra(Exception? error)
        {
            _error = error;
            DataValidationErrors.SetError(_desti, error);
        }

        private void QuanCanviaElDesti(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == DataValidationErrors.HasErrorsProperty
                && _error is not null
                && !DataValidationErrors.GetHasErrors(_desti))
            {
                DataValidationErrors.SetError(_desti, _error);
            }
        }
    }
}
