using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using ExamenApp.Models;

namespace ExamenApp.Views
{
    public partial class RegistroBonchePage : ContentPage
    {
        private readonly int _cajaId;
        private readonly int? _boncheId;
        private Caja? _caja;
        private List<Variedad> _variedades = new();
        private Bonche? _boncheExistente;

        public RegistroBonchePage(int cajaId, int? boncheId = null)
        {
            InitializeComponent();
            _cajaId = cajaId;
            _boncheId = boncheId;

            Title = _boncheId.HasValue ? "✏️ Editar Bonche" : "🌹 Nuevo Bonche";
            BtnGuardar.Text = _boncheId.HasValue ? "Actualizar Bonche" : "Guardar Bonche";
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await InicializarPantallaAsync();
        }

        private async Task InicializarPantallaAsync()
        {
            try
            {
                _caja = await App.Database.GetCajaByIdAsync(_cajaId);
                if (_caja == null)
                {
                    await DisplayAlert("Error", "Caja no encontrada.", "Aceptar");
                    await Navigation.PopAsync();
                    return;
                }

                LabelCajaDestino.Text = $"Caja: {_caja.CodigoEtiqueta} ({_caja.Cliente}) - {_caja.TipoCaja}";

                var resumen = await App.Database.GetResumenCajaAsync(_cajaId);
                LabelCupoCaja.Text = $"Estado actual: {resumen.BonchesValidos} de {_caja.CapacidadMaxima} bonches válidos ({_caja.TipoCaja})";

                _variedades = await App.Database.GetVariedadesAsync();
                PickerVariedad.ItemsSource = _variedades;

                if (_boncheId.HasValue)
                {
                    _boncheExistente = await App.Database.GetBoncheByIdAsync(_boncheId.Value);
                    if (_boncheExistente != null)
                    {
                        var varSel = _variedades.FirstOrDefault(v => v.Id == _boncheExistente.VariedadId);
                        if (varSel != null)
                        {
                            PickerVariedad.SelectedItem = varSel;
                        }

                        EntryBloque.Text = _boncheExistente.Bloque;
                        EntryCosechador.Text = _boncheExistente.Cosechador;
                        EntryLongitud.Text = _boncheExistente.LongitudCm.ToString("0.#");
                        SwitchRechazado.IsToggled = _boncheExistente.Rechazado;
                        EntryCausaRechazo.Text = _boncheExistente.CausaRechazo ?? string.Empty;

                        ActualizarTallosYValidacion();
                    }
                }
                else
                {
                    // Valores por defecto para nuevo bonche
                    if (_variedades.Count > 0 && PickerVariedad.SelectedItem == null)
                    {
                        PickerVariedad.SelectedIndex = 0;
                    }
                    EntryLongitud.Text = "70";
                    ActualizarTallosYValidacion();
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Error al inicializar: {ex.Message}", "Aceptar");
            }
        }

        private void OnVariedadChanged(object sender, EventArgs e)
        {
            if (PickerVariedad.SelectedItem is Variedad variedad)
            {
                LabelRangoVariedad.Text = $"Rango admitido para {variedad.Nombre} ({variedad.Color}): {variedad.LongitudMinCm:0.#} cm a {variedad.LongitudMaxCm:0.#} cm (Regla 2).";
                ActualizarTallosYValidacion();
            }
        }

        private void OnLongitudTextChanged(object sender, TextChangedEventArgs e)
        {
            ActualizarTallosYValidacion();
        }

        /// <summary>
        /// Aplica en tiempo real la Regla 3 (conteo automático de tallos)
        /// y la Regla 2 (validación visual del rango de variedad).
        /// </summary>
        private void ActualizarTallosYValidacion()
        {
            if (!double.TryParse(EntryLongitud.Text?.Trim(), out double longitud) || longitud <= 0)
            {
                LabelTallosCalculados.Text = "25 tallos";
                LabelExplicacionTallos.Text = "Ingrese una longitud válida en cm.";
                LabelValidacionLongitud.IsVisible = false;
                return;
            }

            // Regla de negocio 3:
            // "Cada bonche tiene 25 tallos, salvo los de 80 cm o más, que tienen 20."
            int tallos = Bonche.CalcularTallos(longitud);
            LabelTallosCalculados.Text = $"{tallos} tallos";
            LabelExplicacionTallos.Text = longitud >= 80.0
                ? "Regla 3: Longitud ≥ 80 cm → 20 tallos por bonche."
                : "Regla 3: Longitud < 80 cm → 25 tallos por bonche.";

            // Regla de negocio 2:
            // "La longitud de cada bonche debe estar dentro del rango definido para su variedad."
            if (PickerVariedad.SelectedItem is Variedad variedad)
            {
                if (longitud < variedad.LongitudMinCm || longitud > variedad.LongitudMaxCm)
                {
                    LabelValidacionLongitud.IsVisible = true;
                    LabelValidacionLongitud.Text = $"⚠️ Longitud fuera de rango para {variedad.Nombre}: debe estar entre {variedad.LongitudMinCm:0.#} y {variedad.LongitudMaxCm:0.#} cm.";
                }
                else
                {
                    LabelValidacionLongitud.IsVisible = false;
                }
            }
        }

        private void OnRechazadoToggled(object sender, ToggledEventArgs e)
        {
            LayoutCausaRechazo.IsVisible = e.Value;
            if (!e.Value)
            {
                EntryCausaRechazo.Text = string.Empty;
                PickerCausasComunes.SelectedIndex = -1;
            }
        }

        private void OnCausaComunChanged(object sender, EventArgs e)
        {
            if (PickerCausasComunes.SelectedItem is string causa && !causa.StartsWith("Otra"))
            {
                EntryCausaRechazo.Text = causa;
            }
        }

        private async void OnGuardarClicked(object sender, EventArgs e)
        {
            if (PickerVariedad.SelectedItem is not Variedad variedad)
            {
                await DisplayAlert("Validación", "Debe seleccionar una variedad de rosa.", "Aceptar");
                PickerVariedad.Focus();
                return;
            }

            var bloque = EntryBloque.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(bloque))
            {
                await DisplayAlert("Validación", "Debe ingresar el bloque de donde se cortaron las flores.", "Aceptar");
                EntryBloque.Focus();
                return;
            }

            var cosechador = EntryCosechador.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(cosechador))
            {
                await DisplayAlert("Validación", "Debe ingresar el nombre de la persona que cosechó.", "Aceptar");
                EntryCosechador.Focus();
                return;
            }

            if (!double.TryParse(EntryLongitud.Text?.Trim(), out double longitud) || longitud <= 0)
            {
                await DisplayAlert("Validación", "Ingrese una longitud numérica válida mayor a 0 en cm.", "Aceptar");
                EntryLongitud.Focus();
                return;
            }

            // Regla de Negocio 2
            if (longitud < variedad.LongitudMinCm || longitud > variedad.LongitudMaxCm)
            {
                await DisplayAlert("Regla 2 Incumplida", 
                    $"La longitud ({longitud:0.#} cm) no está dentro del rango definido para la variedad '{variedad.Nombre}' " +
                    $"({variedad.LongitudMinCm:0.#} cm a {variedad.LongitudMaxCm:0.#} cm). Corrija la longitud antes de continuar.", 
                    "Aceptar");
                EntryLongitud.Focus();
                return;
            }

            bool rechazado = SwitchRechazado.IsToggled;
            string? causaRechazo = EntryCausaRechazo.Text?.Trim();

            if (rechazado && string.IsNullOrWhiteSpace(causaRechazo))
            {
                await DisplayAlert("Validación", "Si el bonche es marcado como rechazado, debe indicar obligatoriamente la causa del rechazo.", "Aceptar");
                EntryCausaRechazo.Focus();
                return;
            }

            // Regla de Negocio 3
            int tallos = Bonche.CalcularTallos(longitud);

            var boncheAGuardar = _boncheExistente ?? new Bonche();
            boncheAGuardar.CajaId = _cajaId;
            boncheAGuardar.VariedadId = variedad.Id;
            boncheAGuardar.Bloque = bloque;
            boncheAGuardar.Cosechador = cosechador;
            boncheAGuardar.LongitudCm = longitud;
            boncheAGuardar.Tallos = tallos;
            boncheAGuardar.Rechazado = rechazado;
            boncheAGuardar.CausaRechazo = rechazado ? causaRechazo : null;

            var resultado = await App.Database.GuardarBoncheAsync(boncheAGuardar);
            if (resultado.Exito)
            {
                await DisplayAlert("Éxito", resultado.Mensaje, "Aceptar");
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Atención - Regla de Negocio", resultado.Mensaje, "Aceptar");
            }
        }

        private async void OnCancelarClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }
    }
}
