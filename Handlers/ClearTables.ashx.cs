using AppointmentsWebApplication.DAL;
using AppointmentsWebApplication.GlobalData;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Net;
using System.Web;

namespace AppointmentsWebApplication.Handlers
{
    /// <summary>
    /// Deletion from Appointments and Errors tables (universal procedure for MSSQL and MySQL)
    /// </summary>
    public class ClearTables : IHttpHandler
    {
        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "text/plain";

            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = DbSettings.DeleteFromAppointmentsSql;
                        cmd.ExecuteNonQuery();
                    }

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = DbSettings.DeleteFromErrorsSql;
                        cmd.ExecuteNonQuery();
                    }
                }

                context.Response.Write("✅ OK: All tables cleared.");
            }
            catch (Exception ex)
            {
                // Логируем, если возможно (внутри метода try/catch)
                try
                {
                    DatabaseHelper.SaveErrorLog("ClearTables exception: " + ex.Message);
                }
                catch { /* fail silently */ }

                context.Response.StatusCode = (int) HttpStatusCode.InternalServerError; ;
                context.Response.Write("❌ ERROR clearing tables: " + ex.Message);
            }
        }
        public bool IsReusable => false;
    }
}