using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Seguridad.Database;
using Seguridad.Models;
using Seguridad.Models.Dto;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Seguridad.Service.Queries
{

    public interface IApplicationConfigQueries
    {
        Task<List<ApplicationConfigE>> GetList();
        Task<ApplicationConfigE> GetDetail(Guid id);
        Task<ApplicationConfigDto> GetValueByName(string name);
        /// <summary>
        /// Variables de la compañía que se pueden entregar a las apps. Excluye las
        /// privadas (ver <see cref="SettingsPrivados"/>): este resultado sale por
        /// endpoints anónimos y se reenvía a otros servicios. MCP
        /// </summary>
        Task<List<SettingsCompanyE>> GetSettingsCompany(string name, bool isProd = false);

        /// <summary>
        /// Todas las variables de la compañía, incluidas las privadas (llaves de
        /// Claude y del MCP). Solo para uso dentro del servidor: nunca devolver
        /// este resultado en una respuesta HTTP.
        /// </summary>
        Task<List<SettingsCompanyE>> GetSettingsCompanyConPrivadas(string name, bool isProd = false);

    }

    /// <summary>
    /// Variables de GetListSettingsByCompany que no deben salir del servidor. Se
    /// reconocen por el prefijo del nombre, así una variable privada nueva queda
    /// protegida con solo llamarla CLAUDE... o MCP...
    /// </summary>
    public static class SettingsPrivados
    {
        private static readonly string[] Prefijos = { "CLAUDE", "MCP" };

        public static bool EsPrivado(string? nombre) =>
            !string.IsNullOrWhiteSpace(nombre) &&
            Prefijos.Any(p => nombre.Trim().StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }
    public class ApplicationConfigQueries : IApplicationConfigQueries
    {
        private readonly ApplicationDbContext _context;

        public ApplicationConfigQueries(
            ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<ApplicationConfigE>> GetList()
        {
            List<ApplicationConfigE> lstConfiguraciones = null;
            try
            {

                lstConfiguraciones = await _context.ApplicationsConfig.ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return lstConfiguraciones;
        }

        public async Task<ApplicationConfigE> GetDetail(Guid id)
        {
            ApplicationConfigE model = null;
            try
            {

                model = await _context.ApplicationsConfig.FindAsync(id);

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return model;
        }

        public async Task<ApplicationConfigDto> GetValueByName(string name)
        {
            List<ApplicationConfigDto> model = null;
            try
            {

                model = await _context.ApplicationConfigDtos.FromSqlRaw("GetApplicationConfigValues @NameConfig ",
                    new SqlParameter("NameConfig", name)).ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return model.FirstOrDefault();
        }

        public async Task<List<SettingsCompanyE>> GetSettingsCompany(string name, bool isProd = false)
        {
            var todas = await GetSettingsCompanyConPrivadas(name, isProd);
            return todas.Where(x => !SettingsPrivados.EsPrivado(x.ConfigName)).ToList();
        }

        public async Task<List<SettingsCompanyE>> GetSettingsCompanyConPrivadas(string name, bool isProd = false)
        {
            List<SettingsCompanyE> model = null;
            try
            {

                model = await _context.SettingsCompanies.FromSqlRaw("GetListSettingsByCompany @CompanyTenant,@isProd ",
                    new SqlParameter("CompanyTenant", name),
                    new SqlParameter("isProd", isProd)).ToListAsync();

            }
            catch (Exception ex)
            {

                throw new Exception(ex.Message);
            }
            return model;
        }

    }
}
