using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace AppointmentsWebApplication.Models
{
    public class ErrorLog
    {
        public DateTime CreatedAt { get; set; }
        public string Message { get; set; }
        public int? AppId { get; set; }
        public int? PatientNumber { get; set; }
    }
}