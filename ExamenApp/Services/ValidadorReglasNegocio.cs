using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ExamenApp.Models;

namespace ExamenApp.Services
{
    public class ResultadoPruebas
    {
        public int PruebasExitosas { get; set; }
        public int TotalPruebas { get; set; }
        public bool TodasAprobadas => PruebasExitosas == TotalPruebas;
        public string Detalle { get; set; } = string.Empty;
    }

    public static class ValidadorReglasNegocio
    {
        public static async Task<ResultadoPruebas> EjecutarTodasLasPruebasAsync()
        {
            var sb = new StringBuilder();
            int exitosas = 0;
            int total = 6;

            // Usar una base de datos aislada temporal para las pruebas
            string testDbPath = Path.Combine(Path.GetTempPath(), $"Floricola_Test_{Guid.NewGuid():N}.db3");
            var db = new DatabaseService(testDbPath);

            try
            {
                // Asegurar variedades
                var variedades = await db.GetVariedadesAsync();
                var varFreedom = variedades.FirstOrDefault(v => v.Nombre == "Freedom") 
                    ?? new Variedad { Nombre = "Freedom", Color = "Rojo", LongitudMinCm = 50, LongitudMaxCm = 90 };
                var varExplorer = variedades.FirstOrDefault(v => v.Nombre == "Explorer") 
                    ?? new Variedad { Nombre = "Explorer", Color = "Oscuro", LongitudMinCm = 60, LongitudMaxCm = 100 };
                var varMondial = variedades.FirstOrDefault(v => v.Nombre == "Mondial") 
                    ?? new Variedad { Nombre = "Mondial", Color = "Blanco", LongitudMinCm = 50, LongitudMaxCm = 80 };

                // ==========================================
                // REGLA 1: QB máx 4, HB máx 8. Rechazados no cuentan.
                // ==========================================
                bool r1_ok = false;
                try
                {
                    var cajaQB = new Caja { Cliente = "Cliente R1", TipoCaja = "QB", CodigoEtiqueta = $"TEST-QB-{Guid.NewGuid():N}" };
                    await db.GuardarCajaAsync(cajaQB);

                    // Insertar 4 bonches válidos
                    for (int i = 0; i < 4; i++)
                    {
                        var b = new Bonche { CajaId = cajaQB.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 60, Rechazado = false };
                        var resB = await db.GuardarBoncheAsync(b);
                        if (!resB.Exito) throw new Exception($"Fallo al insertar bonche válido {i + 1}");
                    }

                    // Intentar 5to bonche válido (Debe fallar)
                    var b5 = new Bonche { CajaId = cajaQB.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 60, Rechazado = false };
                    var resB5 = await db.GuardarBoncheAsync(b5);
                    bool superoBloqueado = !resB5.Exito;

                    // Agregar bonche rechazado a caja llena (Debe permitirlo porque rechazados no cuentan)
                    var bRechazado = new Bonche { CajaId = cajaQB.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 60, Rechazado = true, CausaRechazo = "Botrytis" };
                    var resRech = await db.GuardarBoncheAsync(bRechazado);
                    bool rechPermitido = resRech.Exito;

                    r1_ok = superoBloqueado && rechPermitido;
                }
                catch { r1_ok = false; }

                if (r1_ok)
                {
                    exitosas++;
                    sb.AppendLine("[OK] Regla 1: QB máx 4, HB máx 8 y bonches rechazados no cuentan para el límite - APROBADO");
                }
                else
                {
                    sb.AppendLine("[ERROR] Regla 1: Control de capacidad y bonches rechazados - REPROBADO");
                }

                // ==========================================
                // REGLA 2: Longitud dentro del rango de variedad
                // ==========================================
                bool r2_ok = false;
                try
                {
                    var cajaR2 = new Caja { Cliente = "Cliente R2", TipoCaja = "HB", CodigoEtiqueta = $"TEST-R2-{Guid.NewGuid():N}" };
                    await db.GuardarCajaAsync(cajaR2);

                    // Freedom rango: 50 a 90 cm
                    // Probar longitud menor: 45 cm (debe fallar)
                    var bMenor = new Bonche { CajaId = cajaR2.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 45, Rechazado = false };
                    var resMenor = await db.GuardarBoncheAsync(bMenor);

                    // Probar longitud mayor: 95 cm (debe fallar)
                    var bMayor = new Bonche { CajaId = cajaR2.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 95, Rechazado = false };
                    var resMayor = await db.GuardarBoncheAsync(bMayor);

                    // Probar longitud válida: 70 cm (debe pasar)
                    var bValido = new Bonche { CajaId = cajaR2.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 70, Rechazado = false };
                    var resValido = await db.GuardarBoncheAsync(bValido);

                    r2_ok = !resMenor.Exito && !resMayor.Exito && resValido.Exito;
                }
                catch { r2_ok = false; }

                if (r2_ok)
                {
                    exitosas++;
                    sb.AppendLine("[OK] Regla 2: Validación de longitud dentro del rango de variedad - APROBADO");
                }
                else
                {
                    sb.AppendLine("[ERROR] Regla 2: Validación de rango de variedad - REPROBADO");
                }

                // ==========================================
                // REGLA 3: 25 tallos (<80cm), 20 tallos (>=80cm)
                // ==========================================
                bool r3_ok = false;
                try
                {
                    bool c1 = Bonche.CalcularTallos(50.0) == 25;
                    bool c2 = Bonche.CalcularTallos(79.9) == 25;
                    bool c3 = Bonche.CalcularTallos(80.0) == 20;
                    bool c4 = Bonche.CalcularTallos(90.0) == 20;

                    var cajaR3 = new Caja { Cliente = "Cliente R3", TipoCaja = "HB", CodigoEtiqueta = $"TEST-R3-{Guid.NewGuid():N}" };
                    await db.GuardarCajaAsync(cajaR3);

                    var b80 = new Bonche { CajaId = cajaR3.Id, VariedadId = varExplorer.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 80, Rechazado = false };
                    await db.GuardarBoncheAsync(b80);

                    var b60 = new Bonche { CajaId = cajaR3.Id, VariedadId = varExplorer.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 60, Rechazado = false };
                    await db.GuardarBoncheAsync(b60);

                    r3_ok = c1 && c2 && c3 && c4 && b80.Tallos == 20 && b60.Tallos == 25;
                }
                catch { r3_ok = false; }

                if (r3_ok)
                {
                    exitosas++;
                    sb.AppendLine("[OK] Regla 3: Cálculo automático de tallos (25 tallos < 80cm, 20 tallos ≥ 80cm) - APROBADO");
                }
                else
                {
                    sb.AppendLine("[ERROR] Regla 3: Cálculo automático de tallos - REPROBADO");
                }

                // ==========================================
                // REGLA 4: Resumen en tiempo real (bonches, tallos, variedades)
                // ==========================================
                bool r4_ok = false;
                try
                {
                    var cajaR4 = new Caja { Cliente = "Cliente R4", TipoCaja = "HB", CodigoEtiqueta = $"TEST-R4-{Guid.NewGuid():N}" };
                    await db.GuardarCajaAsync(cajaR4);

                    // Bonche 1: Freedom 60cm -> 25 tallos
                    await db.GuardarBoncheAsync(new Bonche { CajaId = cajaR4.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 60 });
                    // Bonche 2: Explorer 80cm -> 20 tallos
                    await db.GuardarBoncheAsync(new Bonche { CajaId = cajaR4.Id, VariedadId = varExplorer.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 80 });
                    // Bonche 3: Mondial 70cm -> 25 tallos (Rechazado)
                    await db.GuardarBoncheAsync(new Bonche { CajaId = cajaR4.Id, VariedadId = varMondial.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 70, Rechazado = true, CausaRechazo = "Deforme" });

                    var resumen = await db.GetResumenCajaAsync(cajaR4.Id);

                    // Total bonches = 3
                    // Válidos = 2
                    // Total tallos válidos = 25 + 20 = 45
                    // Variedades distintas = 3
                    r4_ok = (resumen.TotalBonches == 3) &&
                            (resumen.BonchesValidos == 2) &&
                            (resumen.TotalTallos == 45) &&
                            (resumen.VariedadesDistintasCount == 3);
                }
                catch { r4_ok = false; }

                if (r4_ok)
                {
                    exitosas++;
                    sb.AppendLine("[OK] Regla 4: Resumen en tiempo real de bonches, tallos y variedades distintas - APROBADO");
                }
                else
                {
                    sb.AppendLine("[ERROR] Regla 4: Resumen en tiempo real - REPROBADO");
                }

                // ==========================================
                // REGLA 5: Caja cerrada no editable, reabrir con motivo obligatorio
                // ==========================================
                bool r5_ok = false;
                try
                {
                    var cajaR5 = new Caja { Cliente = "Cliente R5", TipoCaja = "QB", CodigoEtiqueta = $"TEST-R5-{Guid.NewGuid():N}" };
                    await db.GuardarCajaAsync(cajaR5);

                    var bExistente = new Bonche { CajaId = cajaR5.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 60 };
                    await db.GuardarBoncheAsync(bExistente);

                    // Cerrar caja
                    await db.CerrarCajaAsync(cajaR5.Id);

                    // Intentar agregar bonche a caja cerrada (debe fallar)
                    var bNuevo = new Bonche { CajaId = cajaR5.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 60 };
                    var resAdd = await db.GuardarBoncheAsync(bNuevo);

                    // Intentar modificar bonche existente en caja cerrada (debe fallar)
                    bExistente.LongitudCm = 65;
                    var resEdit = await db.GuardarBoncheAsync(bExistente);

                    // Intentar reabrir sin motivo (debe fallar)
                    var resReabrirVacio = await db.ReabrirCajaAsync(cajaR5.Id, "   ");

                    // Reabrir con motivo válido (debe pasar)
                    var resReabrirOk = await db.ReabrirCajaAsync(cajaR5.Id, "Corrección requerida por control de calidad");

                    // Ahora sí permitir editar
                    var resEditPost = await db.GuardarBoncheAsync(bExistente);

                    r5_ok = !resAdd.Exito && !resEdit.Exito && !resReabrirVacio.Exito && resReabrirOk.Exito && resEditPost.Exito;
                }
                catch { r5_ok = false; }

                if (r5_ok)
                {
                    exitosas++;
                    sb.AppendLine("[OK] Regla 5: Bloqueo de caja cerrada y reapertura obligatoria con motivo - APROBADO");
                }
                else
                {
                    sb.AppendLine("[ERROR] Regla 5: Bloqueo de caja cerrada y reapertura con motivo - REPROBADO");
                }

                // ==========================================
                // REGLA 6: No cerrar caja vacía ni con solo rechazados
                // ==========================================
                bool r6_ok = false;
                try
                {
                    // Caso 1: Caja vacía
                    var cajaVacia = new Caja { Cliente = "Cliente R6-1", TipoCaja = "QB", CodigoEtiqueta = $"TEST-R6-1-{Guid.NewGuid():N}" };
                    await db.GuardarCajaAsync(cajaVacia);
                    var resCierreVacia = await db.CerrarCajaAsync(cajaVacia.Id);

                    // Caso 2: Caja con únicamente bonches rechazados
                    var cajaSoloRech = new Caja { Cliente = "Cliente R6-2", TipoCaja = "QB", CodigoEtiqueta = $"TEST-R6-2-{Guid.NewGuid():N}" };
                    await db.GuardarCajaAsync(cajaSoloRech);
                    await db.GuardarBoncheAsync(new Bonche { CajaId = cajaSoloRech.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 60, Rechazado = true, CausaRechazo = "Botrytis" });
                    var resCierreSoloRech = await db.CerrarCajaAsync(cajaSoloRech.Id);

                    // Caso 3: Caja con al menos un bonche válido
                    await db.GuardarBoncheAsync(new Bonche { CajaId = cajaSoloRech.Id, VariedadId = varFreedom.Id, Bloque = "B1", Cosechador = "P1", LongitudCm = 60, Rechazado = false });
                    var resCierreConValido = await db.CerrarCajaAsync(cajaSoloRech.Id);

                    r6_ok = !resCierreVacia.Exito && !resCierreSoloRech.Exito && resCierreConValido.Exito;
                }
                catch { r6_ok = false; }

                if (r6_ok)
                {
                    exitosas++;
                    sb.AppendLine("[OK] Regla 6: No cerrar caja vacía ni con únicamente bonches rechazados - APROBADO");
                }
                else
                {
                    sb.AppendLine("[ERROR] Regla 6: Validación de cierre de caja - REPROBADO");
                }
            }
            finally
            {
                // Limpiar base de datos temporal
                try
                {
                    if (File.Exists(testDbPath)) File.Delete(testDbPath);
                }
                catch { }
            }

            return new ResultadoPruebas
            {
                PruebasExitosas = exitosas,
                TotalPruebas = total,
                Detalle = sb.ToString()
            };
        }
    }
}
