using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Seguridad.Models;
using Seguridad.Models.Dto;
using Seguridad.Service.Eva;
using Seguridad.Service.Queries;
using System.Text;

namespace Seguridad.API.Controllers
{
    /// <summary>Puente de pagos: recibe el pago y lo entrega al API de la compañía.</summary>
    [Route("api/[controller]")]
    [ApiController]
    public class CashRecpController : ControllerBase
    {

        private readonly IEvaHelper _evaHelper;
        private readonly IApplicationConfigQueries _applicationConfigQueries;
        public CashRecpController(IEvaHelper evaHelper, IApplicationConfigQueries applicationConfigQueries)
        {
            _evaHelper = evaHelper;
            _applicationConfigQueries = applicationConfigQueries;
        }


        /// <summary>Registrar un pago</summary>
        /// <remarks>
        /// Busca el servidor de la compañía (`csh_cmpy`) y le envía el pago, con una fila por cada factura de
        /// `facturas`. Se puede reenviar con el mismo número de transacción: actualiza las filas en vez de
        /// duplicarlas.
        ///
        /// Si el pago es en efectivo y no está rechazado, la compañía genera el recibo y **lo envía al
        /// cliente** por WhatsApp y correo.
        ///
        /// `config` lo completa el API: no lo envíe.
        /// </remarks>
        [AllowAnonymous]
        [HttpPost]
        [Route("GenerateCashRecp/isProd/{isProd}")]
        [ProducesResponseType(typeof(ApiResponse<string>), 200)]
        [ProducesResponseType(typeof(ApiResponse<string>), 500)]
        public async Task<IActionResult> GenerateCashRecp(mob_rcashrecp_payment payment, bool isProd)
        {
            try
            {
                List<SettingsCompanyE> lst = await _applicationConfigQueries.GetSettingsCompany(payment.csh_cmpy, isProd);

                string servidor = lst.Where(X => X.ConfigName == "SERVIDOR").FirstOrDefault().Value;
                foreach (var item in lst)
                {
                    if (item.ConfigName == "SERVIDOR")
                    {
                        item.Value = item.Value.Split(";")[0];
                    }
                }
                string encodedCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(servidor.Split(";")[1]));
                var settingsDictionary = lst.ToDictionary(item => item.ConfigName, item => item.Value);
                settingsDictionary.Add("EVAAPI", encodedCredentials);

                payment.config = settingsDictionary;

                var result = await _evaHelper.InsertCash(payment, settingsDictionary["SERVIDOR"]);
                return StatusCode(result.StatusCode, (object)result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<string>.Error(ex.Message, 500));
            }
        }

        /// <summary>Actualizar el estado de un pago</summary>
        /// <remarks>
        /// Cambia el estado de una transacción ya registrada, por ejemplo cuando la pasarela confirma o rechaza
        /// el pago. `config` lo completa el API.
        /// </remarks>
        [AllowAnonymous]
        [HttpPost]
        [Route("UpdateCashRecp/isProd/{isProd}")]
        [ProducesResponseType(typeof(ApiResponse<string>), 200)]
        [ProducesResponseType(typeof(ApiResponse<string>), 500)]
        public async Task<IActionResult> UpdateCashRecp(mob_rcashrecp_payment_updated payment, bool isProd)
        {
            try
            {
                List<SettingsCompanyE> lst = await _applicationConfigQueries.GetSettingsCompany(payment.csh_cmpy, isProd);

                string servidor = lst.Where(X => X.ConfigName == "SERVIDOR").FirstOrDefault().Value;
                foreach (var item in lst)
                {
                    if (item.ConfigName == "SERVIDOR")
                    {
                        item.Value = item.Value.Split(";")[0];
                    }
                }
                string encodedCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(servidor.Split(";")[1]));
                var settingsDictionary = lst.ToDictionary(item => item.ConfigName, item => item.Value);
                settingsDictionary.Add("EVAAPI", encodedCredentials);

                payment.config = settingsDictionary;

                var result = await _evaHelper.UpdateEstadoYMarca(payment, settingsDictionary["SERVIDOR"]);
                return StatusCode(result.StatusCode, (object)result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<string>.Error(ex.Message, 500));
            }
        }

        /// <summary>Aplicar las transferencias bancarias confirmadas</summary>
        /// <remarks>
        /// Pide a la compañía que cruce sus pagos pendientes con las transferencias que ya confirmó el banco.
        /// No recibe cuerpo.
        /// </remarks>
        [AllowAnonymous]
        [HttpPost]
        [Route("UpdatePaymentsFromTransfers/isProd/{isProd}")]
        [ProducesResponseType(typeof(ApiResponse<string>), 200)]
        [ProducesResponseType(typeof(ApiResponse<string>), 500)]
        public async Task<IActionResult> UpdatePaymentsFromTransfers(string cmpy, bool isProd)
        {
            try
            {
                List<SettingsCompanyE> lst = await _applicationConfigQueries.GetSettingsCompany(cmpy, isProd);

                string servidor = lst.Where(X => X.ConfigName == "SERVIDOR").FirstOrDefault().Value;
                foreach (var item in lst)
                {
                    if (item.ConfigName == "SERVIDOR")
                    {
                        item.Value = item.Value.Split(";")[0];
                    }
                }
                string encodedCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(servidor.Split(";")[1]));
                var settingsDictionary = lst.ToDictionary(item => item.ConfigName, item => item.Value);
                settingsDictionary.Add("EVAAPI", encodedCredentials);

                var result = await _evaHelper.UpdatePaymentsFromTransfers(settingsDictionary, settingsDictionary["SERVIDOR"]);
                return StatusCode(result.StatusCode, (object)result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<string>.Error(ex.Message, 500));
            }
        }

        /// <summary>Saber si un pago ya está registrado</summary>
        /// <remarks>
        /// Busca la transacción y la factura en la compañía. `ResultData` es `true` si ya existe.
        /// </remarks>
        [AllowAnonymous]
        [HttpGet]
        [Route("CheckPaymentExists/isProd/{isProd}")]
        [ProducesResponseType(typeof(ApiResponse<bool>), 200)]
        [ProducesResponseType(typeof(ApiResponse<bool>), 500)]
        public async Task<IActionResult> CheckPaymentExists(string cmpy, string transaccionNumero, int inv, bool isProd)
        {
            try
            {
                List<SettingsCompanyE> lst = await _applicationConfigQueries.GetSettingsCompany(cmpy, isProd);

                string servidor = lst.Where(X => X.ConfigName == "SERVIDOR").FirstOrDefault().Value;
                foreach (var item in lst)
                {
                    if (item.ConfigName == "SERVIDOR")
                    {
                        item.Value = item.Value.Split(";")[0];
                    }
                }
                string encodedCredentials = Convert.ToBase64String(Encoding.UTF8.GetBytes(servidor.Split(";")[1]));
                var settingsDictionary = lst.ToDictionary(item => item.ConfigName, item => item.Value);
                settingsDictionary.Add("EVAAPI", encodedCredentials);

                Dictionary<string, string> config = settingsDictionary;

                var result = await _evaHelper.CheckPaymentExists(config, cmpy, transaccionNumero, inv, settingsDictionary["SERVIDOR"]);
                return StatusCode(result.StatusCode, (object)result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, ApiResponse<bool>.Error(ex.Message, 500));
            }
        }


    }
}
