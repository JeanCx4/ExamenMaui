
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using ExamenApp.Models;

namespace ExamenApp.Views
{
    public partial class ListaCajasPage : ContentPage
    {
        private List<Caja> _todasLasCajas = new();
        private string _filtroEstado = "Todas";

        public ListaCajasPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CargarCajasAsync();
        }

        private async Task CargarCajasAsync()
        {
            try
            {
                RefreshViewCajas.IsRefreshing = true;
                _todasLasCajas = await App.Database.GetCajasAsync();
                AplicarFiltros();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"No se pudieron cargar las cajas: {ex.Message}", "Aceptar");
            }
            finally
            {
                RefreshViewCajas.IsRefreshing = false;
            }
        }

        private void AplicarFiltros()
        {
            var texto = SearchBarCajas.Text?.Trim().ToLowerInvariant() ?? string.Empty;

            var filtradas = _todasLasCajas.AsEnumerable();

            if (_filtroEstado == "Armando")
                filtradas = filtradas.Where(c => !c.EsCerrada);
            else if (_filtroEstado == "Cerradas")
                filtradas = filtradas.Where(c => c.EsCerrada);

            if (!string.IsNullOrWhiteSpace(texto))
            {
                filtradas = filtradas.Where(c => 
                    c.CodigoEtiqueta.ToLowerInvariant().Contains(texto) || 
                    c.Cliente.ToLowerInvariant().Contains(texto));
            }

            CollectionViewCajas.ItemsSource = filtradas.ToList();
        }

        private async void OnRefreshing(object sender, EventArgs e)
        {
            await CargarCajasAsync();
        }

        private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
        {
            AplicarFiltros();
        }

        private void OnFiltroTodasClicked(object sender, EventArgs e)
        {
            _filtroEstado = "Todas";
            ActualizarEstiloBotonesFiltro(BtnFiltroTodas);
            AplicarFiltros();
        }

        private void OnFiltroArmandoClicked(object sender, EventArgs e)
        {
            _filtroEstado = "Armando";
            ActualizarEstiloBotonesFiltro(BtnFiltroArmando);
            AplicarFiltros();
        }

        private void OnFiltroCerradasClicked(object sender, EventArgs e)
        {
            _filtroEstado = "Cerradas";
            ActualizarEstiloBotonesFiltro(BtnFiltroCerradas);
            AplicarFiltros();
        }

        private void ActualizarEstiloBotonesFiltro(Button seleccionado)
        {
            BtnFiltroTodas.BackgroundColor = Color.FromArgb("#E2E8F0");
            BtnFiltroTodas.TextColor = Color.FromArgb("#2C3E50");

            BtnFiltroArmando.BackgroundColor = Color.FromArgb("#E2E8F0");
            BtnFiltroArmando.TextColor = Color.FromArgb("#2C3E50");

            BtnFiltroCerradas.BackgroundColor = Color.FromArgb("#E2E8F0");
            BtnFiltroCerradas.TextColor = Color.FromArgb("#2C3E50");

            seleccionado.BackgroundColor = Color.FromArgb("#2C3E50");
            seleccionado.TextColor = Colors.White;
        }

        private async void OnNuevaCajaClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new NuevaCajaPage());
        }

        private async void OnVerDetalleClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is Caja caja)
            {
                await Navigation.PushAsync(new DetalleCajaPage(caja.Id));
            }
        }

        private async void OnEliminarCajaClicked(object sender, EventArgs e)
        {
            if (sender is Button btn && btn.CommandParameter is Caja caja)
            {
                bool confirmar = await DisplayAlert("Confirmar Eliminación", 
                    $"¿Está seguro de eliminar la caja {caja.CodigoEtiqueta} ({caja.Cliente}) y todos sus bonches asociados?", 
                    "Sí, eliminar", "Cancelar");

                if (confirmar)
                {
                    var res = await App.Database.EliminarCajaAsync(caja.Id);
                    if (res.Exito)
                    {
                        await DisplayAlert("Éxito", res.Mensaje, "Aceptar");
                        await CargarCajasAsync();
                    }
                    else
                    {
                        await DisplayAlert("Atención", res.Mensaje, "Aceptar");
                    }
                }
            }
        }

        private async void OnReporteRechazosClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new ReporteRechazosPage());
        }

        private async void OnVariedadesClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new VariedadesPage());
        }

        private async void OnTestReglasClicked(object sender, EventArgs e)
        {
            try
            {
                var res = await ExamenApp.Services.ValidadorReglasNegocio.EjecutarTodasLasPruebasAsync();
                string titulo = res.TodasAprobadas
                    ? "🎉 Todas las Reglas Aprobadas (6/6)"
                    : $"⚠️ Pruebas ({res.PruebasExitosas}/{res.TotalPruebas})";

                await DisplayAlert(titulo, res.Detalle, "Entendido");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error en Pruebas", ex.Message, "Aceptar");
            }
        }
    }
}
