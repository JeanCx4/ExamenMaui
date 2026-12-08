using System;
using ExamenApp.Services;

Console.WriteLine("==================================================================");
Console.WriteLine("  INICIANDO VALIDACIÓN AUTOMATIZADA DE REGLAS DE NEGOCIO (SQLite)");
Console.WriteLine("==================================================================");

var resultado = await ValidadorReglasNegocio.EjecutarTodasLasPruebasAsync();

Console.WriteLine();
Console.WriteLine(resultado.Detalle);
Console.WriteLine("==================================================================");
Console.WriteLine($"RESULTADO FINAL: {resultado.PruebasExitosas} de {resultado.TotalPruebas} Reglas Aprobadas.");
Console.WriteLine($"ESTADO: {(resultado.TodasAprobadas ? "100% FUNCIONAL Y CORRECTO" : "ERRORES DETECTADOS")}");
Console.WriteLine("==================================================================");

if (!resultado.TodasAprobadas)
{
    Environment.Exit(1);
}
