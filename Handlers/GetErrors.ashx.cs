using AppointmentsWebApplication.DAL;
using AppointmentsWebApplication.Services;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AppointmentsWebApplication.Handlers
{
    /// <summary>
    /// Summary description for GetErrors
    /// </summary>
    public class GetErrors : IHttpHandler
    {

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json";  // "text/plain" - by default
            var list = DatabaseHelper.LoadErrors();
            var json = JsonConvert.SerializeObject(list);
            context.Response.Write(json);
            MailSender.SendEmail(list);
            //context.Response.Write("Hello from GetErrors");
        }

        public bool IsReusable => false;
    }
}