using AppointmentsWebApplication.DAL;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AppointmentsWebApplication.Handlers
{
    /// <summary>
    /// Summary description for GetAppointments
    /// </summary>
    public class GetAppointments : IHttpHandler
    {

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json";  // "text/plain"; - by default
            var list = DatabaseHelper.LoadAppointments();
            var json = JsonConvert.SerializeObject(list);
            context.Response.Write(json);
            //context.Response.Write("Hello from GetAppointments");
        }

        public bool IsReusable => false;
    }
}