using AppointmentsWebApplication.DAL;
using AppointmentsWebApplication.Models;
using AppointmentsWebApplication.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.IO;
using System.Net;

namespace AppointmentsWebApplication.Handlers
{
    /// <summary>
    /// Summary description for TestFetch
    /// </summary>
    public class TestFetch : IHttpHandler
    {
        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "text/plain";

            try
            {
                string fileParam = context.Request["file"];
                string fileName = string.IsNullOrEmpty(fileParam)
                    ? "fake_response_success.json"
                    : fileParam.EndsWith(".json") ? fileParam : fileParam + ".json";

                string fullPath = context.Server.MapPath("~/App_Data/" + fileName);

                if (!File.Exists(fullPath))
                {
                    context.Response.StatusCode = (int) HttpStatusCode.NotFound;
                    context.Response.Write($"❌ File not found: {HttpUtility.JavaScriptStringEncode(fileName)}");
                    return;
                }

                var task = AppointmentService.TryFetchAndStoreAppointmentsAsync(fullPath);
                task.Wait();

                if (task.Result)
                {
                    context.Response.Write($"✔ OK: Data loaded from {HttpUtility.JavaScriptStringEncode(fileName)}");
                }
                else
                {
                    context.Response.StatusCode = (int) HttpStatusCode.InternalServerError;
                    context.Response.Write($"❌ Error: Failed to process file {HttpUtility.JavaScriptStringEncode(fileName)}");
                }
            }
            catch (Exception ex)
            {
                string safeMessage = HttpUtility.JavaScriptStringEncode(ex.Message);
                context.Response.StatusCode = (int) HttpStatusCode.InternalServerError;
                context.Response.Write($"❌ Exception: {safeMessage}");

                try
                {
                    DatabaseHelper.SaveErrorLog("TestFetch exception: " + ex.Message);
                }
                catch
                {
                    /* Silent fail — it's impossible to write error log to DB if DB or proper Table does not exist */
                    safeMessage = HttpUtility.JavaScriptStringEncode(ex.Message);
                    context.Response.Write($"<script>alert('❌ Error: {safeMessage}');</script>");
                }
            }
        }

        public bool IsReusable => false;
    }
}