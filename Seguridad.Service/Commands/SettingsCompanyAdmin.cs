using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Seguridad.Database;
using Seguridad.Models.Dto;
using Seguridad.Service.Queries;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Seguridad.Service.Commands
{
    /// <summary>Error que el portal puede mostrar tal cual; <see cref="Estado"/> es el código HTTP.</summary>
    public class SettingsAdminException : Exception
    {
        public int Estado { get; }

        public SettingsAdminException(int estado, string mensaje) : base(mensaje)
        {
            Estado = estado;
        }
    }

    /// <summary>
    /// Consulta y cambia las variables que la app baja de
    /// ApplicationConfig/GetSettingsCompany (SP GetListSettingsByCompany):
    /// ApplicationsSettings es el catálogo de nombres, común a todas las
    /// compañías, y SettingsValue el valor de cada una.
    ///
    /// Va con SQL parametrizado sobre la conexión del contexto, sin entidades en
    /// ApplicationDbContext, para no tocar los archivos existentes del proyecto.
    ///
    /// Reglas:
    ///  - Las privadas (<see cref="SettingsPrivados"/>) nunca devuelven su valor;
    ///    solo se reemplazan.
    ///  - SERVIDOR y EVAAPI no se pueden crear: los arma GetSettingsCompany y una
    ///    fila con ese nombre lo rompería (claves repetidas en el diccionario).
    ///  - Tampoco se crean nombres repetidos en el catálogo, por la misma razón.
    ///  - Active no se cambia aquí: apagaría la variable para todas las compañías.
    /// </summary>
    public class SettingsCompanyAdmin
    {
        public const int LargoNombre = 50;
        public const int LargoValor = 150;

        private static readonly string[] Reservadas = { "SERVIDOR", "EVAAPI" };
        private static readonly Regex NombreValido = new("^[A-Z0-9_]+$");

        private readonly ApplicationDbContext _context;

        public SettingsCompanyAdmin(ApplicationDbContext context)
        {
            _context = context;
        }

        public static string NormalizarCompania(string? compania) => (compania ?? "").Trim().ToUpperInvariant();

        public static string NormalizarNombre(string? nombre) => (nombre ?? "").Trim().ToUpperInvariant();

        public async Task<SettingsCompaniaDto> Listar(string? compania)
        {
            var cmpy = await ValidarCompania(compania);
            var resultado = new SettingsCompaniaDto { Compania = cmpy };

            await using (var cmd = await Comando(
                @"SELECT AP.IdConfig, AP.ConfigName, AP.Active, S.Value
                  FROM dbo.SettingsValue S
                  JOIN dbo.ApplicationsSettings AP ON S.IdConfig = AP.IdConfig
                  WHERE S.IDCompanyTenant = @Compania
                  ORDER BY AP.ConfigName",
                new SqlParameter("@Compania", cmpy)))
            await using (var lector = await cmd.ExecuteReaderAsync())
            {
                while (await lector.ReadAsync())
                {
                    var nombre = lector.IsDBNull(1) ? "" : lector.GetString(1).Trim();
                    var valor = lector.IsDBNull(3) ? null : lector.GetString(3);
                    resultado.Variables.Add(Dto(
                        lector.GetInt32(0), nombre, valor, !lector.IsDBNull(2) && lector.GetBoolean(2)));
                }
            }

            await using (var cmd = await Comando(
                @"SELECT IDCompanyTenant, APIUrlTenant, UserAPITenant
                  FROM dbo.Tenants
                  WHERE IDCompanyTenant IN (@Compania, @CompaniaTest)",
                new SqlParameter("@Compania", cmpy),
                new SqlParameter("@CompaniaTest", cmpy + "_TEST")))
            await using (var lector = await cmd.ExecuteReaderAsync())
            {
                while (await lector.ReadAsync())
                {
                    var id = lector.IsDBNull(0) ? "" : lector.GetString(0).Trim();
                    var url = lector.IsDBNull(1) ? "" : lector.GetString(1).Trim();
                    resultado.Servidores.Add(new ServidorCompaniaDto
                    {
                        IDCompanyTenant = id,
                        Ambiente = id.EndsWith("_TEST", StringComparison.OrdinalIgnoreCase) ? "Pruebas" : "Producción",
                        // Igual que el SP: APIUrlTenant + 'api/v1/'.
                        Url = url.Length == 0 ? null : url + "api/v1/",
                        Usuario = lector.IsDBNull(2) ? null : lector.GetString(2).Trim(),
                    });
                }
            }

            resultado.Servidores = resultado.Servidores.OrderBy(s => s.Ambiente == "Producción" ? 0 : 1).ToList();
            return resultado;
        }

        public async Task<List<SettingCatalogoDto>> Catalogo()
        {
            var lista = new List<SettingCatalogoDto>();
            await using var cmd = await Comando(
                "SELECT IdConfig, ConfigName, Active FROM dbo.ApplicationsSettings ORDER BY ConfigName");
            await using var lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync())
            {
                if (lector.IsDBNull(1)) continue;
                lista.Add(new SettingCatalogoDto
                {
                    IdConfig = lector.GetInt32(0),
                    // Sin recortar: así se compara con lo que de verdad recibe la app.
                    ConfigName = lector.GetString(1),
                    Activa = !lector.IsDBNull(2) && lector.GetBoolean(2),
                });
            }
            return lista;
        }

        /// <summary>
        /// Crea o cambia una variable. Devuelve cómo quedó y si fue alta, para la
        /// auditoría.
        /// </summary>
        public async Task<(SettingAdminDto Variable, bool Creada)> Guardar(GuardarSettingDto? datos)
        {
            if (datos == null) throw new SettingsAdminException(400, "No llegaron datos.");

            var cmpy = await ValidarCompania(datos.Compania);
            var valor = (datos.Value ?? "").Trim();
            if (valor.Length > LargoValor)
                throw new SettingsAdminException(400, $"El valor no puede pasar de {LargoValor} caracteres (tiene {valor.Length}).");

            var catalogo = await Catalogo();

            if (datos.IdConfig is int id && id > 0)
            {
                var variable = catalogo.FirstOrDefault(c => c.IdConfig == id)
                    ?? throw new SettingsAdminException(404, "La variable ya no existe en el catálogo.");
                var esPrivada = SettingsPrivados.EsPrivado(variable.ConfigName);
                if (esPrivada && valor.Length == 0)
                    throw new SettingsAdminException(400, "Escribe el nuevo valor: el de una variable privada no se puede dejar vacío.");

                var filas = await Ejecutar(
                    "UPDATE dbo.SettingsValue SET Value = @Valor WHERE IDCompanyTenant = @Compania AND IdConfig = @Id",
                    new SqlParameter("@Valor", valor),
                    new SqlParameter("@Compania", cmpy),
                    new SqlParameter("@Id", id));
                if (filas == 0)
                    throw new SettingsAdminException(404, $"La compañía {cmpy} ya no tiene la variable {variable.ConfigName}.");

                return (Dto(id, variable.ConfigName, valor, variable.Activa), false);
            }

            var nombre = NormalizarNombre(datos.ConfigName);
            if (nombre.Length == 0) throw new SettingsAdminException(400, "Escribe el nombre de la variable.");
            if (nombre.Length > LargoNombre)
                throw new SettingsAdminException(400, $"El nombre no puede pasar de {LargoNombre} caracteres.");
            if (!NombreValido.IsMatch(nombre))
                throw new SettingsAdminException(400, "El nombre solo puede tener letras sin tilde, números y guion bajo.");
            if (Reservadas.Contains(nombre))
                throw new SettingsAdminException(400, $"{nombre} no es una variable: la arma el servidor con los datos de la compañía.");
            if (SettingsPrivados.EsPrivado(nombre) && valor.Length == 0)
                throw new SettingsAdminException(400, "Una variable privada necesita un valor.");

            // Solo se reutiliza el nombre idéntico: la app busca la clave tal cual
            // (EMPRESA), y una fila " empresa " le llegaría con otra clave. Si hay
            // una parecida se avisa en vez de crear un casi duplicado.
            var existentes = catalogo.Where(c => c.ConfigName == nombre).ToList();
            var parecida = catalogo.FirstOrDefault(c => c.ConfigName != nombre && NormalizarNombre(c.ConfigName) == nombre);
            if (existentes.Count == 0 && parecida != null)
                throw new SettingsAdminException(409,
                    $"El catálogo ya tiene \"{parecida.ConfigName}\" (id {parecida.IdConfig}), escrita distinto a {nombre}. " +
                    "Hay que corregir ese nombre en la base antes de usarlo.");
            var actuales = await Listar(cmpy);
            if (existentes.Any(e => actuales.Variables.Any(v => v.IdConfig == e.IdConfig)))
                throw new SettingsAdminException(409, $"La compañía {cmpy} ya tiene la variable {nombre}: edítala en la lista.");

            await using var tx = await _context.Database.BeginTransactionAsync();
            int idConfig;
            bool activa;
            if (existentes.Count > 0)
            {
                // Si hay más de una fila con el mismo nombre se usa la activa más antigua.
                var elegida = existentes.OrderByDescending(e => e.Activa).ThenBy(e => e.IdConfig).First();
                idConfig = elegida.IdConfig;
                activa = elegida.Activa;
            }
            else
            {
                await using var alta = await Comando(
                    "INSERT INTO dbo.ApplicationsSettings (ConfigName, Active) OUTPUT INSERTED.IdConfig VALUES (@Nombre, 1)",
                    new SqlParameter("@Nombre", nombre));
                idConfig = Convert.ToInt32(await alta.ExecuteScalarAsync());
                activa = true;
            }

            await Ejecutar(
                "INSERT INTO dbo.SettingsValue (IdConfig, IDCompanyTenant, Value) VALUES (@Id, @Compania, @Valor)",
                new SqlParameter("@Id", idConfig),
                new SqlParameter("@Compania", cmpy),
                new SqlParameter("@Valor", valor));
            await tx.CommitAsync();

            return (Dto(idConfig, nombre, valor, activa), true);
        }

        /// <summary>
        /// Quita la variable de la compañía (la fila de SettingsValue). El nombre
        /// sigue en el catálogo para las demás. Devuelve el nombre, para la auditoría.
        /// </summary>
        public async Task<string> Eliminar(string? compania, int idConfig)
        {
            var cmpy = await ValidarCompania(compania);
            var variable = (await Listar(cmpy)).Variables.FirstOrDefault(v => v.IdConfig == idConfig)
                ?? throw new SettingsAdminException(404, $"La compañía {cmpy} no tiene esa variable.");

            await Ejecutar(
                "DELETE FROM dbo.SettingsValue WHERE IDCompanyTenant = @Compania AND IdConfig = @Id",
                new SqlParameter("@Compania", cmpy),
                new SqlParameter("@Id", idConfig));
            return variable.ConfigName;
        }

        private static SettingAdminDto Dto(int id, string nombre, string? valor, bool activa)
        {
            var esPrivada = SettingsPrivados.EsPrivado(nombre);
            return new SettingAdminDto
            {
                IdConfig = id,
                ConfigName = nombre,
                Value = esPrivada ? null : valor,
                EsPrivada = esPrivada,
                TieneValor = !string.IsNullOrEmpty(valor),
                Activa = activa,
            };
        }

        /// <summary>La compañía debe existir en Tenants con ese código exacto (sin _TEST).</summary>
        private async Task<string> ValidarCompania(string? compania)
        {
            var cmpy = NormalizarCompania(compania);
            if (cmpy.Length == 0) throw new SettingsAdminException(400, "Falta la compañía.");
            if (cmpy.Length > LargoNombre || cmpy.EndsWith("_TEST"))
                throw new SettingsAdminException(400, $"Compañía no válida: {cmpy}.");

            await using var cmd = await Comando(
                "SELECT COUNT(1) FROM dbo.Tenants WHERE IDCompanyTenant = @Compania",
                new SqlParameter("@Compania", cmpy));
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 0)
                throw new SettingsAdminException(404, $"No existe la compañía {cmpy}.");
            return cmpy;
        }

        private async Task<int> Ejecutar(string sql, params SqlParameter[] parametros)
        {
            await using var cmd = await Comando(sql, parametros);
            return await cmd.ExecuteNonQueryAsync();
        }

        /// <summary>Comando sobre la conexión del contexto, dentro de su transacción si hay una abierta.</summary>
        private async Task<DbCommand> Comando(string sql, params SqlParameter[] parametros)
        {
            await _context.Database.OpenConnectionAsync();
            var cmd = _context.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = sql;
            cmd.Transaction = _context.Database.CurrentTransaction?.GetDbTransaction();
            cmd.Parameters.AddRange(parametros);
            return cmd;
        }
    }
}
