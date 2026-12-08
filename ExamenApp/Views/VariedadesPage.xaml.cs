using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using ExamenApp.Models;

namespace ExamenApp.Views
{
    public partial class VariedadesPage : ContentPage
    {
        public VariedadesPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await CargarVariedadesAsync();
        }

        private async Task CargarVariedadesAsync()
        {
            try
            {
                var lista = await App.Database.GetVariedadesAsync();
                CollectionViewVariedades.ItemsSource = lista;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Error al cargar variedades: {ex.Message}", "Aceptar");
            }
        }

        private async void OnGuardarVariedadClicked(object sender, EventArgs e)
        {
            var nombre = EntryNombre.Text?.Trim() ?? string.Empty;
            var color = EntryColor.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(color))
            {
                await DisplayAlert("Validación", "Por favor ingrese el nombre y color de la variedad.", "Aceptar");
                return;
            }

            if (!double.TryParse(EntryMinCm.Text?.Trim(), out double minCm) || minCm <= 0)
            {
                await DisplayAlert("Validación", "Ingrese una longitud mínima válida mayor a 0 cm.", "Aceptar");
                return;
            }

            if (!double.TryParse(EntryMaxCm.Text?.Trim(), out double maxCm) || maxCm < minCm)
            {
                await DisplayAlert("Validación", "La longitud máxima debe ser mayor o igual a la mínima.", "Aceptar");
                return;
            }

            var nuevaVariedad = new Variedad
            {
                Nombre = nombre,
                Color = color,
                LongitudMinCm = minCm,
                LongitudMaxCm = maxCm
            };

            var res = await App.Database.GuardarVariedadAsync(nuevaVariedad);
            if (res.Exito)
            {
                await DisplayAlert("Éxito", $"Variedad '{nombre}' agregada al catálogo.", "Aceptar");
                EntryNombre.Text = string.Empty;
                EntryColor.Text = string.Empty;
                EntryMinCm.Text = string.Empty;
                EntryMaxCm.Text = string.Empty;
                await CargarVariedadesAsync();
            }
            else
            {
                await DisplayAlert("Error", res.Mensaje, "Aceptar");
            }
        }
    }
}
