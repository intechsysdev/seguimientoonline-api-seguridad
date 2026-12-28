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


        [AllowAnonymous]
        [HttpPost]
        [Route("GenerateCashRecp/isProd/{isProd}")]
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

        [AllowAnonymous]
        [HttpPost]
        [Route("UpdateCashRecp/isProd/{isProd}")]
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

        [AllowAnonymous]
        [HttpPost]
        [Route("UpdatePaymentsFromTransfers/isProd/{isProd}")]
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

        [AllowAnonymous]
        [HttpGet]
        [Route("CheckPaymentExists/isProd/{isProd}")]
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
