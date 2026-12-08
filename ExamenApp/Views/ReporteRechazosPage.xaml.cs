using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace ExamenApp.Views
{
    public partial class ReporteRechazosPage : ContentPage
    {
        public ReporteRechazosPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CargarReporteAsync();
        }

        private async Task CargarReporteAsync()
        {
            try
            {
                var stats = await App.Database.GetEstadisticasRechazosAsync();

                LabelTotalEvaluados.Text = stats.TotalBonchesEvaluados.ToString();
                LabelTotalValidos.Text = stats.TotalValidos.ToString();
                LabelTotalRechazados.Text = stats.TotalRechazados.ToString();
                LabelPorcentajeRechazo.Text = $"{stats.PorcentajeRechazo:0.#}%";

                LabelTasaTexto.Text = $"{stats.PorcentajeRechazo:0.#}% ({stats.TotalRechazados} de {stats.TotalBonchesEvaluados})";
                ProgressBarTasaRechazo.Progress = stats.TotalBonchesEvaluados > 0 
                    ? (double)stats.TotalRechazados / stats.TotalBonchesEvaluados 
                    : 0;

                CollectionViewPorCausa.ItemsSource = stats.PorCausa;
                CollectionViewPorCosechador.ItemsSource = stats.PorCosechador;
                CollectionViewPorBloque.ItemsSource = stats.PorBloque;
                CollectionViewBonchesRechazados.ItemsSource = stats.BonchesRechazados;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Error al cargar reporte: {ex.Message}", "Aceptar");
            }
        }
    }
}
