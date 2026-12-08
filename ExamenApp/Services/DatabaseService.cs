using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SQLite;
using ExamenApp.Models;

namespace ExamenApp.Services
{
    public class ResultadoOperacion
    {
        public bool Exito { get; set; }
        public string Mensaje { get; set; } = string.Empty;

        public static ResultadoOperacion Ok(string mensaje = "Operación exitosa") => new() { Exito = true, Mensaje = mensaje };
        public static ResultadoOperacion Error(string mensaje) => new() { Exito = false, Mensaje = mensaje };
    }

    public class DatabaseService
    {
        private SQLiteAsyncConnection? _database;
        private readonly string _dbPath;

        public DatabaseService()
        {
#if MACCATALYST || IOS || ANDROID || WINDOWS
            try
            {
                _dbPath = Path.Combine(Microsoft.Maui.Storage.FileSystem.AppDataDirectory, "FloricolaPostcosecha_v1.db3");
            }
            catch
            {
                _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FloricolaPostcosecha_v1.db3");
            }
#else
            _dbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "FloricolaPostcosecha_v1.db3");
#endif
        }

        public DatabaseService(string customDbPath)
        {
            _dbPath = customDbPath;
        }

        private async Task InitAsync()
        {
            if (_database != null)
                return;

            _database = new SQLiteAsyncConnection(_dbPath);

            await _database.CreateTableAsync<Variedad>();
            await _database.CreateTableAsync<Caja>();
            await _database.CreateTableAsync<Bonche>();

            await SeedVariedadesAsync();
            await SeedDemoDataSiVacioAsync();
        }

        #region Catálogo de Variedades

        public async Task<List<Variedad>> GetVariedadesAsync()
        {
            await InitAsync();
            return await _database!.Table<Variedad>().OrderBy(v => v.Nombre).ToListAsync();
        }

        public async Task<Variedad?> GetVariedadByIdAsync(int id)
        {
            await InitAsync();
            return await _database!.Table<Variedad>().FirstOrDefaultAsync(v => v.Id == id);
        }

        public async Task<ResultadoOperacion> GuardarVariedadAsync(Variedad variedad)
        {
            await InitAsync();
            if (string.IsNullOrWhiteSpace(variedad.Nombre))
                return ResultadoOperacion.Error("El nombre de la variedad es obligatorio.");

            if (string.IsNullOrWhiteSpace(variedad.Color))
                return ResultadoOperacion.Error("El color es obligatorio.");

            if (variedad.LongitudMinCm <= 0 || variedad.LongitudMaxCm <= 0 || variedad.LongitudMinCm > variedad.LongitudMaxCm)
                return ResultadoOperacion.Error("El rango de longitud no es válido (Min debe ser menor o igual a Max y mayor a 0).");

            if (variedad.Id == 0)
                await _database!.InsertAsync(variedad);
            else
                await _database!.UpdateAsync(variedad);

            return ResultadoOperacion.Ok("Variedad guardada correctamente.");
        }

        private async Task SeedVariedadesAsync()
        {
            var count = await _database!.Table<Variedad>().CountAsync();
            if (count > 0)
                return;

            var semillas = new List<Variedad>
            {
                new() { Nombre = "Freedom", Color = "Rojo Clásico", LongitudMinCm = 50, LongitudMaxCm = 90 },
                new() { Nombre = "Explorer", Color = "Rojo Terciopelo", LongitudMinCm = 60, LongitudMaxCm = 100 },
                new() { Nombre = "Mondial", Color = "Blanco Puro", LongitudMinCm = 50, LongitudMaxCm = 80 },
                new() { Nombre = "Paloma", Color = "Blanco con Borde Rosado", LongitudMinCm = 40, LongitudMaxCm = 70 },
                new() { Nombre = "Vendela", Color = "Crema / Marfil", LongitudMinCm = 50, LongitudMaxCm = 80 },
                new() { Nombre = "Pink Floyd", Color = "Fucsia Vibrante", LongitudMinCm = 50, LongitudMaxCm = 90 },
                new() { Nombre = "Esperance", Color = "Bicolor Rosado/Verde", LongitudMinCm = 50, LongitudMaxCm = 80 },
                new() { Nombre = "High & Magic", Color = "Bicolor Amarillo/Rojo", LongitudMinCm = 40, LongitudMaxCm = 70 }
            };

            await _database.InsertAllAsync(semillas);
        }

        #endregion

        #region Gestión de Cajas (Maestro)

        public async Task<List<Caja>> GetCajasAsync()
        {
            await InitAsync();
            return await _database!.Table<Caja>().OrderByDescending(c => c.FechaCreacion).ToListAsync();
        }

        public async Task<Caja?> GetCajaByIdAsync(int id)
        {
            await InitAsync();
            return await _database!.Table<Caja>().FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<ResultadoOperacion> GuardarCajaAsync(Caja caja)
        {
            await InitAsync();

            if (string.IsNullOrWhiteSpace(caja.Cliente))
                return ResultadoOperacion.Error("El nombre del cliente es obligatorio.");

            if (string.IsNullOrWhiteSpace(caja.CodigoEtiqueta))
                return ResultadoOperacion.Error("El código de etiqueta es obligatorio.");

            caja.CodigoEtiqueta = caja.CodigoEtiqueta.Trim().ToUpperInvariant();
            caja.TipoCaja = (caja.TipoCaja?.ToUpperInvariant() == "HB") ? "HB" : "QB";

            // Validar unicidad de código de etiqueta
            var existente = await _database!.Table<Caja>()
                .FirstOrDefaultAsync(c => c.CodigoEtiqueta == caja.CodigoEtiqueta && c.Id != caja.Id);

            if (existente != null)
                return ResultadoOperacion.Error($"Ya existe una caja con el código de etiqueta '{caja.CodigoEtiqueta}'.");

            if (caja.Id == 0)
            {
                caja.Estado = "Armando";
                caja.FechaCreacion = DateTime.Now;
                await _database.InsertAsync(caja);
            }
            else
            {
                // Regla 5: Una caja cerrada no puede editarse
                var actual = await GetCajaByIdAsync(caja.Id);
                if (actual != null && actual.EsCerrada && actual.Estado == caja.Estado)
                {
                    return ResultadoOperacion.Error("Una caja cerrada no puede editarse. Debe reabrirse indicando el motivo.");
                }

                await _database.UpdateAsync(caja);
            }

            return ResultadoOperacion.Ok("Caja guardada con éxito.");
        }

        public async Task<ResultadoOperacion> EliminarCajaAsync(int cajaId)
        {
            await InitAsync();
            var caja = await GetCajaByIdAsync(cajaId);
            if (caja == null)
                return ResultadoOperacion.Error("Caja no encontrada.");

            if (caja.EsCerrada)
                return ResultadoOperacion.Error("No se puede eliminar una caja que se encuentra cerrada.");

            // Eliminar bonches de la caja
            var bonches = await _database!.Table<Bonche>().Where(b => b.CajaId == cajaId).ToListAsync();
            foreach (var b in bonches)
            {
                await _database.DeleteAsync(b);
            }

            await _database.DeleteAsync(caja);
            return ResultadoOperacion.Ok("Caja y sus bonches eliminados correctamente.");
        }

        /// <summary>
        /// Regla de negocio 6:
        /// No se permite cerrar una caja vacía ni una caja que contenga únicamente bonches rechazados.
        /// </summary>
        public async Task<ResultadoOperacion> CerrarCajaAsync(int cajaId)
        {
            await InitAsync();
            var caja = await GetCajaByIdAsync(cajaId);
            if (caja == null)
                return ResultadoOperacion.Error("Caja no encontrada.");

            if (caja.EsCerrada)
                return ResultadoOperacion.Error("La caja ya se encuentra cerrada.");

            var bonches = await _database!.Table<Bonche>().Where(b => b.CajaId == cajaId).ToListAsync();

            if (bonches.Count == 0)
                return ResultadoOperacion.Error("Regla 6: No se permite cerrar una caja vacía. Debe contener al menos un bonche válido.");

            var bonchesValidos = bonches.Count(b => !b.Rechazado);
            if (bonchesValidos == 0)
                return ResultadoOperacion.Error("Regla 6: No se permite cerrar una caja que contenga únicamente bonches rechazados. Debe tener al menos un bonche válido.");

            caja.Estado = "Cerrada";
            caja.FechaCierre = DateTime.Now;

            await _database.UpdateAsync(caja);
            return ResultadoOperacion.Ok($"Caja {caja.CodigoEtiqueta} cerrada exitosamente con {bonchesValidos} bonche(s) válido(s).");
        }

        /// <summary>
        /// Regla de negocio 5:
        /// Una caja cerrada no puede editarse. Para modificarla se debe reabrir indicando obligatoriamente el motivo.
        /// </summary>
        public async Task<ResultadoOperacion> ReabrirCajaAsync(int cajaId, string motivo)
        {
            await InitAsync();
            var caja = await GetCajaByIdAsync(cajaId);
            if (caja == null)
                return ResultadoOperacion.Error("Caja no encontrada.");

            if (!caja.EsCerrada)
                return ResultadoOperacion.Error("La caja ya se encuentra abierta (Estado: Armando).");

            if (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length < 3)
                return ResultadoOperacion.Error("Regla 5: Para modificar la caja debe reabrir indicando obligatoriamente el motivo.");

            caja.Estado = "Armando";
            caja.FechaCierre = null;
            caja.MotivoReapertura = motivo.Trim();

            await _database!.UpdateAsync(caja);
            return ResultadoOperacion.Ok($"Caja {caja.CodigoEtiqueta} reabierta con éxito. Motivo: {caja.MotivoReapertura}");
        }

        #endregion

        #region Gestión de Bonches (Detalle)

        public async Task<List<Bonche>> GetBonchesByCajaIdAsync(int cajaId)
        {
            await InitAsync();
            var bonches = await _database!.Table<Bonche>()
                .Where(b => b.CajaId == cajaId)
                .OrderByDescending(b => b.FechaRegistro)
                .ToListAsync();

            var variedades = (await GetVariedadesAsync()).ToDictionary(v => v.Id, v => v);
            var caja = await GetCajaByIdAsync(cajaId);

            foreach (var b in bonches)
            {
                if (variedades.TryGetValue(b.VariedadId, out var varObj))
                {
                    b.VariedadNombre = varObj.Nombre;
                    b.VariedadColor = varObj.Color;
                }
                if (caja != null)
                {
                    b.ClienteCaja = caja.Cliente;
                    b.CodigoEtiquetaCaja = caja.CodigoEtiqueta;
                }
            }

            return bonches;
        }

        public async Task<Bonche?> GetBoncheByIdAsync(int id)
        {
            await InitAsync();
            var bonche = await _database!.Table<Bonche>().FirstOrDefaultAsync(b => b.Id == id);
            if (bonche != null)
            {
                var variedad = await GetVariedadByIdAsync(bonche.VariedadId);
                if (variedad != null)
                {
                    bonche.VariedadNombre = variedad.Nombre;
                    bonche.VariedadColor = variedad.Color;
                }
                var caja = await GetCajaByIdAsync(bonche.CajaId);
                if (caja != null)
                {
                    bonche.ClienteCaja = caja.Cliente;
                    bonche.CodigoEtiquetaCaja = caja.CodigoEtiqueta;
                }
            }
            return bonche;
        }

        /// <summary>
        /// Valida y guarda un Bonche aplicando las Reglas de Negocio 1, 2, 3 y 5:
        /// Regla 1: Límite de bonches (QB máx 4, HB máx 8). Bonches rechazados no cuentan.
        /// Regla 2: La longitud debe estar dentro del rango definido para su variedad.
        /// Regla 3: Cada bonche tiene 25 tallos, salvo los de 80 cm o más, que tienen 20.
        /// Regla 5: Una caja cerrada no puede editarse.
        /// </summary>
        public async Task<ResultadoOperacion> GuardarBoncheAsync(Bonche bonche)
        {
            await InitAsync();

            // 1. Validar existencia y estado de la caja (Regla 5)
            var caja = await GetCajaByIdAsync(bonche.CajaId);
            if (caja == null)
                return ResultadoOperacion.Error("La caja especificada no existe.");

            if (caja.EsCerrada)
                return ResultadoOperacion.Error("Regla 5: Una caja cerrada no puede editarse. Para modificarla se debe reabrir indicando obligatoriamente el motivo.");

            // 2. Validar variedad
            var variedad = await GetVariedadByIdAsync(bonche.VariedadId);
            if (variedad == null)
                return ResultadoOperacion.Error("Debe seleccionar una variedad válida.");

            // 3. Validar campos obligatorios
            if (string.IsNullOrWhiteSpace(bonche.Bloque))
                return ResultadoOperacion.Error("El campo 'Bloque' es obligatorio.");

            if (string.IsNullOrWhiteSpace(bonche.Cosechador))
                return ResultadoOperacion.Error("El campo 'Cosechador' es obligatorio.");

            if (bonche.LongitudCm <= 0)
                return ResultadoOperacion.Error("La longitud debe ser un número positivo mayor a 0.");

            // 4. Regla de negocio 2:
            // "La longitud de cada bonche debe estar dentro del rango definido para su variedad."
            if (bonche.LongitudCm < variedad.LongitudMinCm || bonche.LongitudCm > variedad.LongitudMaxCm)
            {
                return ResultadoOperacion.Error(
                    $"Regla 2: La longitud ({bonche.LongitudCm:0.#} cm) no está dentro del rango permitido para la variedad '{variedad.Nombre}' " +
                    $"({variedad.LongitudMinCm:0.#} cm a {variedad.LongitudMaxCm:0.#} cm).");
            }

            // 5. Regla de negocio 3:
            // "Cada bonche tiene 25 tallos, salvo los de 80 cm o más, que tienen 20."
            bonche.Tallos = Bonche.CalcularTallos(bonche.LongitudCm);

            // 6. Validar causa de rechazo si aplica
            if (bonche.Rechazado)
            {
                if (string.IsNullOrWhiteSpace(bonche.CausaRechazo))
                    return ResultadoOperacion.Error("Si el bonche es rechazado, debe indicar obligatoriamente la causa del rechazo.");
            }
            else
            {
                bonche.CausaRechazo = null;

                // 7. Regla de negocio 1:
                // "Una caja QB admite máximo 4 bonches y una caja HB máximo 8. Los bonches rechazados no cuentan para este límite."
                var bonchesExistentes = await _database!.Table<Bonche>()
                    .Where(b => b.CajaId == caja.Id && !b.Rechazado && b.Id != bonche.Id)
                    .CountAsync();

                int capacidad = caja.CapacidadMaxima;
                if (bonchesExistentes >= capacidad)
                {
                    return ResultadoOperacion.Error(
                        $"Regla 1: Una caja {caja.TipoCaja} admite máximo {capacidad} bonches válidos. " +
                        $"Actualmente ya contiene {bonchesExistentes} bonches válidos. No se pueden agregar más bonches a esta caja.");
                }
            }

            // 8. Inserción o actualización
            if (bonche.Id == 0)
            {
                bonche.FechaRegistro = DateTime.Now;
                await _database!.InsertAsync(bonche);
            }
            else
            {
                await _database!.UpdateAsync(bonche);
            }

            return ResultadoOperacion.Ok("Bonche guardado correctamente.");
        }

        public async Task<ResultadoOperacion> EliminarBoncheAsync(int boncheId)
        {
            await InitAsync();
            var bonche = await GetBoncheByIdAsync(boncheId);
            if (bonche == null)
                return ResultadoOperacion.Error("Bonche no encontrado.");

            var caja = await GetCajaByIdAsync(bonche.CajaId);
            if (caja != null && caja.EsCerrada)
                return ResultadoOperacion.Error("Regla 5: Una caja cerrada no puede editarse. Debe reabrirse para modificarla.");

            await _database!.DeleteAsync(bonche);
            return ResultadoOperacion.Ok("Bonche eliminado con éxito.");
        }

        #endregion

        #region Resumen en Tiempo Real (Regla 4)

        /// <summary>
        /// Regla de negocio 4:
        /// La pantalla de la caja debe mostrar en tiempo real el número de bonches,
        /// el total de tallos y las variedades distintas que contiene.
        /// </summary>
        public async Task<ResumenCaja> GetResumenCajaAsync(int cajaId)
        {
            await InitAsync();
            var caja = await GetCajaByIdAsync(cajaId);
            int capacidad = caja?.CapacidadMaxima ?? 4;

            var bonches = await _database!.Table<Bonche>()
                .Where(b => b.CajaId == cajaId)
                .ToListAsync();

            var variedadesDict = (await GetVariedadesAsync()).ToDictionary(v => v.Id, v => v.Nombre);

            int totalBonches = bonches.Count;
            int bonchesValidos = bonches.Count(b => !b.Rechazado);
            int bonchesRechazados = bonches.Count(b => b.Rechazado);

            // Total de tallos: suma de tallos de bonches válidos
            int totalTallos = bonches.Where(b => !b.Rechazado).Sum(b => b.Tallos);

            // Variedades distintas (de los bonches válidos o todos los bonches de la caja)
            var variedadesIds = bonches.Select(b => b.VariedadId).Distinct().ToList();
            var variedadesNombres = variedadesIds
                .Where(id => variedadesDict.ContainsKey(id))
                .Select(id => variedadesDict[id])
                .OrderBy(n => n)
                .ToList();

            return new ResumenCaja
            {
                TotalBonches = totalBonches,
                BonchesValidos = bonchesValidos,
                BonchesRechazados = bonchesRechazados,
                CapacidadMaxima = capacidad,
                TotalTallos = totalTallos,
                VariedadesDistintasCount = variedadesNombres.Count,
                VariedadesNombres = variedadesNombres
            };
        }

        #endregion

        #region Reporte de Rechazos

        public async Task<EstadisticasRechazo> GetEstadisticasRechazosAsync()
        {
            await InitAsync();

            var todosLosBonches = await _database!.Table<Bonche>().ToListAsync();
            var variedades = (await GetVariedadesAsync()).ToDictionary(v => v.Id, v => v.Nombre);
            var cajas = (await GetCajasAsync()).ToDictionary(c => c.Id, c => c);

            var rechazados = todosLosBonches.Where(b => b.Rechazado).ToList();

            foreach (var r in rechazados)
            {
                if (variedades.TryGetValue(r.VariedadId, out var nomVar))
                    r.VariedadNombre = nomVar;

                if (cajas.TryGetValue(r.CajaId, out var cajaObj))
                {
                    r.ClienteCaja = cajaObj.Cliente;
                    r.CodigoEtiquetaCaja = cajaObj.CodigoEtiqueta;
                }
            }

            int totalEvaluados = todosLosBonches.Count;
            int totalRechazos = rechazados.Count;
            int totalValidos = totalEvaluados - totalRechazos;

            // Desglose por causa
            var porCausa = rechazados
                .GroupBy(b => string.IsNullOrWhiteSpace(b.CausaRechazo) ? "Sin causa especificada" : b.CausaRechazo.Trim())
                .Select(g => new DesgloseCausa
                {
                    Causa = g.Key,
                    Cantidad = g.Count(),
                    Porcentaje = totalRechazos > 0 ? ((double)g.Count() / totalRechazos) * 100.0 : 0
                })
                .OrderByDescending(c => c.Cantidad)
                .ToList();

            // Desglose por cosechador
            var porCosechador = rechazados
                .GroupBy(b => b.Cosechador)
                .Select(g => new DesgloseItem
                {
                    Clave = string.IsNullOrWhiteSpace(g.Key) ? "No registrado" : g.Key,
                    Cantidad = g.Count()
                })
                .OrderByDescending(i => i.Cantidad)
                .ToList();

            // Desglose por bloque
            var porBloque = rechazados
                .GroupBy(b => b.Bloque)
                .Select(g => new DesgloseItem
                {
                    Clave = string.IsNullOrWhiteSpace(g.Key) ? "No registrado" : g.Key,
                    Cantidad = g.Count()
                })
                .OrderByDescending(i => i.Cantidad)
                .ToList();

            // Desglose por variedad
            var porVariedad = rechazados
                .GroupBy(b => b.VariedadNombre)
                .Select(g => new DesgloseItem
                {
                    Clave = string.IsNullOrWhiteSpace(g.Key) ? "Desconocida" : g.Key,
                    Cantidad = g.Count()
                })
                .OrderByDescending(i => i.Cantidad)
                .ToList();

            return new EstadisticasRechazo
            {
                TotalBonchesEvaluados = totalEvaluados,
                TotalValidos = totalValidos,
                TotalRechazados = totalRechazos,
                PorCausa = porCausa,
                PorCosechador = porCosechador,
                PorBloque = porBloque,
                PorVariedad = porVariedad,
                BonchesRechazados = rechazados.OrderByDescending(b => b.FechaRegistro).ToList()
            };
        }

        #endregion

        #region Datos de Prueba / Demostración Inicial

        private async Task SeedDemoDataSiVacioAsync()
        {
            var countCajas = await _database!.Table<Caja>().CountAsync();
            if (countCajas > 0)
                return;

            var variedades = await _database.Table<Variedad>().ToListAsync();
            if (variedades.Count < 3)
                return;

            var varFreedom = variedades.FirstOrDefault(v => v.Nombre == "Freedom") ?? variedades[0];
            var varExplorer = variedades.FirstOrDefault(v => v.Nombre == "Explorer") ?? variedades[1];
            var varMondial = variedades.FirstOrDefault(v => v.Nombre == "Mondial") ?? variedades[2];

            // 1. Caja QB en proceso de armado
            var caja1 = new Caja
            {
                Cliente = "Miami Floral Import (USA)",
                TipoCaja = "QB",
                CodigoEtiqueta = "EXP-QB-101",
                Estado = "Armando",
                FechaCreacion = DateTime.Now.AddHours(-3)
            };
            await _database.InsertAsync(caja1);

            // Bonches para caja 1: 2 válidos y 1 rechazado
            await _database.InsertAsync(new Bonche
            {
                CajaId = caja1.Id,
                VariedadId = varFreedom.Id,
                Bloque = "Bloque B-01",
                Cosechador = "Carlos Mendoza",
                LongitudCm = 70,
                Tallos = 25,
                Rechazado = false,
                FechaRegistro = DateTime.Now.AddHours(-2.5)
            });

            await _database.InsertAsync(new Bonche
            {
                CajaId = caja1.Id,
                VariedadId = varExplorer.Id,
                Bloque = "Bloque B-04",
                Cosechador = "María Guallichico",
                LongitudCm = 80,
                Tallos = 20, // >= 80cm -> 20 tallos
                Rechazado = false,
                FechaRegistro = DateTime.Now.AddHours(-2)
            });

            await _database.InsertAsync(new Bonche
            {
                CajaId = caja1.Id,
                VariedadId = varFreedom.Id,
                Bloque = "Bloque B-01",
                Cosechador = "Carlos Mendoza",
                LongitudCm = 65,
                Tallos = 25,
                Rechazado = true,
                CausaRechazo = "Presencia de Botrytis en pétalos",
                FechaRegistro = DateTime.Now.AddHours(-1.8)
            });

            // 2. Caja HB Completa y Cerrada
            var caja2 = new Caja
            {
                Cliente = "EuroRoses Amsterdam (NL)",
                TipoCaja = "HB",
                CodigoEtiqueta = "EXP-HB-202",
                Estado = "Cerrada",
                FechaCreacion = DateTime.Now.AddDays(-1),
                FechaCierre = DateTime.Now.AddHours(-12)
            };
            await _database.InsertAsync(caja2);

            // Agregar bonches a caja 2
            await _database.InsertAsync(new Bonche
            {
                CajaId = caja2.Id,
                VariedadId = varMondial.Id,
                Bloque = "Bloque B-02",
                Cosechador = "Luis Tipán",
                LongitudCm = 70,
                Tallos = 25,
                Rechazado = false,
                FechaRegistro = DateTime.Now.AddHours(-15)
            });

            await _database.InsertAsync(new Bonche
            {
                CajaId = caja2.Id,
                VariedadId = varExplorer.Id,
                Bloque = "Bloque B-04",
                Cosechador = "María Guallichico",
                LongitudCm = 90,
                Tallos = 20,
                Rechazado = false,
                FechaRegistro = DateTime.Now.AddHours(-14)
            });

            await _database.InsertAsync(new Bonche
            {
                CajaId = caja2.Id,
                VariedadId = varMondial.Id,
                Bloque = "Bloque B-02",
                Cosechador = "Luis Tipán",
                LongitudCm = 50,
                Tallos = 25,
                Rechazado = true,
                CausaRechazo = "Tallo débil y torcido",
                FechaRegistro = DateTime.Now.AddHours(-13)
            });

            // 3. Caja QB para pruebas inmediatas del usuario
            var caja3 = new Caja
            {
                Cliente = "Andes Flowers New York",
                TipoCaja = "QB",
                CodigoEtiqueta = "EXP-QB-103",
                Estado = "Armando",
                FechaCreacion = DateTime.Now.AddMinutes(-30)
            };
            await _database.InsertAsync(caja3);
        }

        #endregion
    }
}
