using AppointmentsWebApplication.DAL;
using AppointmentsWebApplication.Models;
using Newtonsoft.Json;
using Org.BouncyCastle.Bcpg;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Policy;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;

namespace AppointmentsWebApplication.Services
{
    public class AppointmentService
    {
        private const string ApiUrl = "https://example.com/api/appointments"; // replace by real addredd

        public static async Task<bool> TryFetchAndStoreAppointmentsAsync(string testFileName = null)
        {
            try
            {
                string responseString;

                if (!string.IsNullOrWhiteSpace(testFileName))
                { 
                    // Test mode
                    string path = testFileName;
                    responseString = File.ReadAllText(path);
                }
                else
                {
                    // Real API
                    using (var client = new HttpClient())
                    {
                        var requestBody = new { Source = "BOnline" };
                        var content = new StringContent(JsonConvert.SerializeObject(requestBody), Encoding.UTF8, "application/json");
                        var response = await client.PostAsync(ApiUrl, content);
                        responseString = await response.Content.ReadAsStringAsync();
                    }
                }

                var apiResult = JsonConvert.DeserializeObject<ApiResponse>(responseString);

                if (apiResult?.Status == 1 && apiResult.Appointments != null)
                {
                    var validAppointments = apiResult.Appointments.Where(IsValid).ToList();
                    DatabaseHelper.SaveAppointments(validAppointments);
                    return true;
                }
                else
                {
                    DatabaseHelper.SaveErrorLog(apiResult?.ErrorMessage ?? "API returned an error or null result");
                    return false;
                }
            }
            catch (Exception ex)
            {
                DatabaseHelper.SaveErrorLog("Exception: " + ex.Message);
                return false;
            }
        }

        // alternative non-async function
        public static bool TryFetchAndStoreAppointments()
        {
            try
            {
                string path = HttpContext.Current.Server.MapPath("~/App_Data/fake_response_success.json");

                if (!System.IO.File.Exists(path))
                    return false;

                string json = File.ReadAllText(path);

                    var result = JsonConvert.DeserializeObject<ApiResponse>(json);

                if (result?.Status == 1 && result.Appointments != null)
                {
                    DatabaseHelper.SaveAppointments(result.Appointments);
                    return true;
                }
                else
                {
                    DatabaseHelper.SaveErrorLog(result?.ErrorMessage ?? "Failed to retrieve appointments");
                    return false;
                }
            }
            catch (Exception ex)
            {
                DatabaseHelper.SaveErrorLog("Error in TryFetchAndStoreAppointmentsAsync: " + ex.Message);
                return false;
            }
        }

        private class ApiResponse
        {
            public int Status { get; set; }
            public string ErrorMessage { get; set; }
            public List<Appointment> Appointments { get; set; }
        }

        private static bool IsValid(Appointment app)
        {
            string errorMessage = null;
            StringBuilder sbErrorMessage = new StringBuilder();

            if (app == null || app.AppId == 0)
            {
                DatabaseHelper.SaveErrorLog("Appointment is not defined");
                return false;
            }

            if (app.PatientNumber == 0)
            {
                sbErrorMessage.Append("Patient Number is not defined; ");
            }
            if (string.IsNullOrWhiteSpace(app.FullName))
            {
                sbErrorMessage.Append("Patient's Full Name is not defined; ");
            }
            if (app.BirthDate <= DateTime.MinValue)
            {
                sbErrorMessage.Append("Patient's Birth Date is wrong; ");
            }
            if (string.IsNullOrEmpty(app.Phone) || !IsValidPhoneNumber(app.Phone))
            {
                sbErrorMessage.Append("Patient's Phone Number is not correct; ");
            } 

            if (!string.IsNullOrEmpty(errorMessage = sbErrorMessage.ToString().Trim()))
            {
                DatabaseHelper.SaveErrorLog(errorMessage, app.AppId, app.PatientNumber);
                return false;
            }
            
            return true;
        }

        private static bool IsValidPhoneNumber(string phoneNumber)
        {
            // Plain number format (without dash): 05XXXXXXXX
            string patternPlain = @"^05[0-9]{8}$";

            // Format with the dash: 05X-XXXXXXX
            string patternDashed = @"^05[0-9]-[0-9]{7}$";

            return Regex.IsMatch(phoneNumber, patternPlain) || Regex.IsMatch(phoneNumber, patternDashed);
        }
    }
}