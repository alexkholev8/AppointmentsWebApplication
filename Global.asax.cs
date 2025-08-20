using AppointmentsWebApplication.DAL;
using AppointmentsWebApplication.GlobalData;
using AppointmentsWebApplication.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace AppointmentsWebApplication
{
    public class Global : System.Web.HttpApplication
    {
        private static Timer _timer;
        private static DateTime _lastRunDate = DateTime.MinValue;

        protected void Application_Start(object sender, EventArgs e)
        {
            _timer = new Timer(Callback, null, TimeSpan.Zero, TimeSpan.FromMinutes(5));
        }

        private static async void Callback(object state)
        {
            var now = DateTime.Now;

            if (_lastRunDate.Date != now.Date && now.Hour == 0)
            {
                _lastRunDate = now;
                for (int i = 0; i <= 12 && DateTime.Now.Hour < 6; i++) // 12 attempts until 06:00 
                {
                    bool ok = await AppointmentService.TryFetchAndStoreAppointmentsAsync();

                    if (ok) break;
                    
                    await Task.Delay(TimeSpan.FromMinutes(30));
                }

                // In the case of fail — create error lor and/or send e-mail
                DatabaseHelper.SaveErrorLog("FAILED TO RETRIEVE APPOINTMENTS!");
            }
        }

        protected void Application_End(object sender, EventArgs e)
        {
            _timer?.Dispose();
        }
    }
}