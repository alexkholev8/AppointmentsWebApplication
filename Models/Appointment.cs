using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Messaging;
using System.Web;

namespace AppointmentsWebApplication.Models
{
    public class Appointment
    {

        public int AppId { get; set; }
        public DateTime AppDate { get; set; }
        public bool IsActive { get; set; }
        public int DiaryInternalId { get; set; }
        public string DiaryInternalName { get; set; }
        public int PatientNumber { get; set; }
        public string FullName { get; set; }
        public string Gender { get; set; }
        public DateTime BirthDate { get; set; }
        public string Phone { get; set; }
        public int ClinicInternalIdNumber { get; set; }
        public string ClinicInternalIdName { get; set; }
        public string ClinicName { get; set; }
        public int Age { get; set; }

        public static int GetAge(DateTime birthDate) => DateTime.Now.Year - birthDate.Year;
    }
}