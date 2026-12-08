using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;
using ExamenApp.Services;
using ExamenApp.Views;

namespace ExamenApp
{
    public partial class App : Application
    {
        public static DatabaseService Database { get; private set; } = new DatabaseService();

        public App()
        {
            InitializeComponent();
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var navPage = new NavigationPage(new ListaCajasPage())
            {
                BarBackgroundColor = Color.FromArgb("#2C3E50"),
                BarTextColor = Colors.White
            };

            return new Window(navPage);
        }
    }
}