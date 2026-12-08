
using System;
using Microsoft.Maui.Controls;
using ExamenApp.Models;

namespace ExamenApp.Views
{
    public partial class NuevaCajaPage : ContentPage
    {
        public NuevaCajaPage()
        {
            InitializeComponent();
            PickerTipoCaja.SelectedIndex = 0; // QB por defecto
        }

        private void OnTipoCajaChanged(object sender, EventArgs e)
        {
            if (PickerTipoCaja.SelectedIndex == 1)
            {
                LabelReglaCapacidad.Text = "Ha seleccionado Half Box (HB): Admite hasta un máximo de 8 bonches válidos.";
            }
            else
            {
                LabelReglaCapacidad.Text = "Ha seleccionado Quarter Box (QB): Admite hasta un máximo de 4 bonches válidos.";
            }
        }

        private async void OnGuardarCajaClicked(object sender, EventArgs e)
        {
            var codigo = EntryCodigoEtiqueta.Text?.Trim() ?? string.Empty;
            var cliente = EntryCliente.Text?.Trim() ?? string.Empty;
            string tipoCaja = (PickerTipoCaja.SelectedIndex == 1) ? "HB" : "QB";

            if (string.IsNullOrWhiteSpace(codigo))
            {
                await DisplayAlert("Validación", "Por favor ingrese el código de etiqueta de la caja.", "Aceptar");
                EntryCodigoEtiqueta.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(cliente))
            {
                await DisplayAlert("Validación", "Por favor ingrese el cliente o destino de la caja.", "Aceptar");
                EntryCliente.Focus();
                return;
            }

            var nuevaCaja = new Caja
            {
                CodigoEtiqueta = codigo.ToUpperInvariant(),
                Cliente = cliente,
                TipoCaja = tipoCaja,
                Estado = "Armando",
                FechaCreacion = DateTime.Now
            };

            var resultado = await App.Database.GuardarCajaAsync(nuevaCaja);
            if (resultado.Exito)
            {
                await DisplayAlert("Caja Registrada", $"Caja {nuevaCaja.CodigoEtiqueta} ({nuevaCaja.TipoCaja}) creada correctamente.", "Aceptar");
                await Navigation.PopAsync();
            }
            else
            {
                await DisplayAlert("Error al Guardar", resultado.Mensaje, "Aceptar");
            }
        }

        private async void OnCancelarClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }
    }
}
