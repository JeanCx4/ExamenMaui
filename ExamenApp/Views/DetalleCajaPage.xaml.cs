using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using ExamenApp.Models;

namespace ExamenApp.Views
{
    public partial class DetalleCajaPage : ContentPage
    {
        private readonly int _cajaId;
        private Caja? _caja;
        private ResumenCaja? _resumen;

        public DetalleCajaPage(int cajaId)
        {
            InitializeComponent();
            _cajaId = cajaId;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CargarDatosAsync();
        }

        private async Task CargarDatosAsync()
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

                // 1. Encabezado Maestro
                LabelCodigoEtiqueta.Text = _caja.CodigoEtiqueta;
                LabelCliente.Text = $"Cliente: {_caja.Cliente}";
                LabelTipoCaja.Text = $"Tipo: {_caja.TipoCaja} (Máx {_caja.CapacidadMaxima} bonches válidos)";
                LabelEstado.Text = _caja.EstadoBadge;
                BorderBadgeEstado.BackgroundColor = Color.FromArgb(_caja.EstadoColorHex);

                if (_caja.EsCerrada && _caja.FechaCierre.HasValue)
                {
                    LabelFechas.Text = $"Cerrada el: {_caja.FechaCierre:dd/MM/yyyy HH:mm}";
                }
                else
                {
                    LabelFechas.Text = $"Creada el: {_caja.FechaCreacion:dd/MM/yyyy HH:mm}";
                }

                if (!string.IsNullOrWhiteSpace(_caja.MotivoReapertura))
                {
                    BorderMotivoReapertura.IsVisible = true;
                    LabelMotivoReapertura.Text = _caja.MotivoReapertura;
                }
                else
                {
                    BorderMotivoReapertura.IsVisible = false;
                }

                // 2. Resumen en Tiempo Real (Regla 4)
                _resumen = await App.Database.GetResumenCajaAsync(_cajaId);
                LabelResumenBonches.Text = $"{_resumen.BonchesValidos} / {_resumen.CapacidadMaxima}";
                LabelBonchesRechazados.Text = $"{_resumen.BonchesRechazados} rech.";
                LabelResumenTallos.Text = _resumen.TotalTallos.ToString();
                LabelResumenVariedadesCount.Text = _resumen.VariedadesDistintasCount.ToString();
                LabelResumenVariedadesNombres.Text = _resumen.VariedadesTexto;
                ProgressBarCapacidad.Progress = _resumen.ProgresoCupo;

                // Color de la barra de progreso
                if (_resumen.BonchesValidos >= _resumen.CapacidadMaxima)
                    ProgressBarCapacidad.ProgressColor = Color.FromArgb("#E74C3C"); // Lleno
                else
                    ProgressBarCapacidad.ProgressColor = Color.FromArgb("#2ECC71"); // Con cupo

                // 3. Botones de acción según Estado (Regla 5)
                if (_caja.EsCerrada)
                {
                    BtnAgregarBonche.IsEnabled = false;
                    BtnAgregarBonche.BackgroundColor = Color.FromArgb("#BDC3C7");
                    BtnCerrarOReabrir.Text = "Reabrir Caja";
                    BtnCerrarOReabrir.BackgroundColor = Color.FromArgb("#2980B9");
                }
                else
                {
                    BtnAgregarBonche.IsEnabled = true;
                    BtnAgregarBonche.BackgroundColor = Color.FromArgb("#27AE60");
                    BtnCerrarOReabrir.Text = "Cerrar Caja";
                    BtnCerrarOReabrir.BackgroundColor = Color.FromArgb("#E67E22");
                }

                // 4. Lista de Bonches (Detalle)
                var bonches = await App.Database.GetBonchesByCajaIdAsync(_cajaId);
                CollectionViewBonches.ItemsSource = bonches;
                LabelTotalBonchesHeader.Text = $"({bonches.Count} en total: {_resumen.BonchesValidos} válidos, {_resumen.BonchesRechazados} rechazados)";
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Error al cargar la información: {ex.Message}", "Aceptar");
            }
        }

        private async void OnAgregarBoncheClicked(object sender, EventArgs e)
        {
            if (_caja != null && _caja.EsCerrada)
            {
                await DisplayAlert("Regla 5", "Una caja cerrada no puede editarse. Debe reabrirla indicando obligatoriamente el motivo.", "Aceptar");
                return;
            }

            if (_resumen != null && !_resumen.TieneCupoDisponible)
            {
                bool continuar = await DisplayAlert("Capacidad Máxima", 
                    $"Esta caja {_caja?.TipoCaja} ya tiene el máximo de {_caja?.CapacidadMaxima} bonches válidos.\n" +
                    "Solo puede registrar bonches si son RECHAZADOS (Regla 1).\n¿Desea continuar?", 
                    "Sí", "Cancelar");

                if (!continuar)
                    return;
            }

            await Navigation.PushAsync(new RegistroBonchePage(_cajaId));
        }

        private async void OnEditarBoncheClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is Bonche bonche)
            {
                if (_caja != null && _caja.EsCerrada)
                {
                    await DisplayAlert("Regla 5", "Una caja cerrada no puede editarse. Para modificar un bonche debe reabrir la caja indicando obligatoriamente el motivo.", "Aceptar");
                    return;
                }

                await Navigation.PushAsync(new RegistroBonchePage(_cajaId, bonche.Id));
            }
        }

        private async void OnEliminarBoncheClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is Bonche bonche)
            {
                if (_caja != null && _caja.EsCerrada)
                {
                    await DisplayAlert("Regla 5", "Una caja cerrada no puede editarse. Para modificarla debe reabrir indicando el motivo.", "Aceptar");
                    return;
                }

                bool confirmar = await DisplayAlert("Confirmar", 
                    $"¿Desea eliminar el bonche de variedad '{bonche.VariedadNombre}' ({bonche.InfoTallos})?", 
                    "Sí, eliminar", "Cancelar");

                if (confirmar)
                {
                    var res = await App.Database.EliminarBoncheAsync(bonche.Id);
                    if (res.Exito)
                    {
                        await CargarDatosAsync();
                    }
                    else
                    {
                        await DisplayAlert("Error", res.Mensaje, "Aceptar");
                    }
                }
            }
        }

        private async void OnCerrarOReabrirClicked(object sender, EventArgs e)
        {
            if (_caja == null)
                return;

            if (_caja.EsCerrada)
            {
                // Regla 5: Reabrir caja indicando obligatoriamente el motivo
                string motivo = await DisplayPromptAsync(
                    "Reabrir Caja (Regla 5)", 
                    "Para modificar una caja cerrada debe reabrir indicando OBLIGATORIAMENTE el motivo:", 
                    "Reabrir Caja", 
                    "Cancelar", 
                    placeholder: "Ej: Inspección fitosanitaria solicitó cambiar bonche defectuoso");

                if (string.IsNullOrWhiteSpace(motivo))
                {
                    if (motivo != null)
                    {
                        await DisplayAlert("Motivo Obligatorio", "Regla 5: El motivo de reapertura es obligatorio para poder modificar la caja.", "Aceptar");
                    }
                    return;
                }

                var res = await App.Database.ReabrirCajaAsync(_cajaId, motivo);
                if (res.Exito)
                {
                    await DisplayAlert("Caja Reabierta", res.Mensaje, "Aceptar");
                    await CargarDatosAsync();
                }
                else
                {
                    await DisplayAlert("Atención", res.Mensaje, "Aceptar");
                }
            }
            else
            {
                // Regla 6: No se permite cerrar una caja vacía ni una caja con únicamente bonches rechazados
                if (_resumen != null && !_resumen.PuedeCerrarse)
                {
                    await DisplayAlert("No se puede cerrar (Regla 6)", _resumen.MotivoNoCierre, "Aceptar");
                    return;
                }

                bool confirmar = await DisplayAlert("Confirmar Cierre de Caja", 
                    $"¿Está seguro de cerrar la caja {_caja.CodigoEtiqueta}?\n" +
                    $"Contiene {_resumen?.BonchesValidos} bonche(s) válido(s) con {_resumen?.TotalTallos} tallos en total.\n" +
                    "Una vez cerrada no podrá modificarse sin reabrirla con un motivo justificado.", 
                    "Sí, cerrar caja", "Cancelar");

                if (confirmar)
                {
                    var res = await App.Database.CerrarCajaAsync(_cajaId);
                    if (res.Exito)
                    {
                        await DisplayAlert("Caja Cerrada", res.Mensaje, "Aceptar");
                        await CargarDatosAsync();
                    }
                    else
                    {
                        await DisplayAlert("Error", res.Mensaje, "Aceptar");
                    }
                }
            }
        }
    }
}
