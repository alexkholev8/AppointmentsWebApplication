using AppointmentsWebApplication.GlobalData;
using AppointmentsWebApplication.Models;
using Google.Protobuf.WellKnownTypes;
using MySql.Data.MySqlClient;
using Mysqlx.Crud;
using Org.BouncyCastle.Pqc.Crypto.Utilities;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Common;
using System.Data.SqlClient;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.Remoting.Contexts;
using System.Web;
using System.Web.Services.Description;
using System.Web.UI.WebControls.WebParts;

namespace AppointmentsWebApplication.DAL
{
    public enum DatabaseType
    {
        Undefined = -1,
        SqlServer,
        MySql
    }

    public enum Tables
    { 
        AppointmentsTable,
        ErrorsTable
    }

    public enum Fields : int
    { 
        AppId,
        PatientNumber
    }
    public static class DatabaseHelper
    {
        #region DEFINITIONS_AND_VALIDATIONS
        private static readonly string TargetDatabase = DbSettings.TargetDatabase;

        private static string ConnectionString = ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;
        //public static DatabaseType dataBaseType => DetectDatabaseType();
        public static DatabaseType dataBaseType;
        static DatabaseHelper()
        {
            dataBaseType = DatabaseType.Undefined;
        }

        public static IDbConnection GetConnection()
        {
            if (dataBaseType == DatabaseType.MySql)
                return new MySqlConnection(ConnectionString ?? DbSettings.mysqlConnStr);
            else
                return new SqlConnection(ConnectionString ?? DbSettings.mssqlConnStr);
        }

        private static DatabaseType DetectDatabaseType()
        {
            if (!string.IsNullOrEmpty(ConnectionString))
            {
                var connStr = ConnectionString.ToLower();

                // Obvious signs of MySQL
                if (connStr.Contains("mysql") || connStr.Contains("allowzerodatetime") || connStr.Contains("convertzerodatetime"))
                    return DatabaseType.MySql;

                // If SqlClient is explicitly specified or the string is MSSQL specific
                if (connStr.Contains("data source=") || connStr.Contains("integrated security") || connStr.Contains("trusted_connection"))
                    return DatabaseType.SqlServer;

                // Fallback: по providerName
                var conn = ConfigurationManager.ConnectionStrings["DefaultConnection"];
                if (conn?.ProviderName?.ToLower().Contains("mysql") == true)
                    return DatabaseType.MySql;
                if (conn?.ProviderName?.ToLower().Contains("sqlclient") == true)
                    return DatabaseType.SqlServer;
            }
             
            return GetDatabaseTypeAndConnectionString();
        }

        private static DatabaseType GetDatabaseTypeAndConnectionString()
        {
            DatabaseType dbType = DatabaseType.Undefined;

            try
            {
                using (var mysql = new MySqlConnection(DbSettings.mysqlConnStr))
                {
                    mysql.Open();
                    ConnectionString = mysql.ConnectionString;
                    dbType = DatabaseType.MySql;
                }
            }
            catch (MySqlException ex)
            {
                throw new NotSupportedException($"{AppSettings.SQL_CONN_FAILED[(int)DatabaseType.MySql]}" + ex.Message);
            }
            catch (InvalidOperationException)
            {
                throw new InvalidOperationException(AppSettings.DBO_GENER_ERROR);
            }

            try
            {
                using (var mssql = new SqlConnection(DbSettings.mssqlConnStr))
                {
                    mssql.Open();
                    ConnectionString = mssql.ConnectionString;
                    dbType = DatabaseType.SqlServer;
                }
            }
            catch (SqlException ex)
            {
                throw new NotSupportedException($"{AppSettings.SQL_CONN_FAILED[(int)DatabaseType.SqlServer]}" + ex.Message);
            }
            catch (InvalidOperationException)
            {
                throw new InvalidOperationException(AppSettings.DBO_GENER_ERROR);
            }

            return dbType;
        }

        public static void EnsureDatabaseAndTablesExist()
        {
            if (dataBaseType == DatabaseType.Undefined)
                dataBaseType = DetectDatabaseType();

            CreateDatabaseIfNeeded();
            if (AppSettings.isDataBaseExist)
            {
                CreateTablesIfNotExist();
            }
        }

        private static void CreateDatabaseIfNeeded()
        {
            if (AppSettings.isDataBaseExist)
                return;

            string errorMessage = null;
            try
            {
                if (dataBaseType == DatabaseType.MySql)
                {
                    var builder = new MySqlConnectionStringBuilder(ConnectionString);
                    var db = TargetDatabase;

                    using (var conn = new MySqlConnection(builder.ConnectionString.Replace($"Database={db};", "")))
                    {
                        conn.Open();
                        using (var cmd = new MySqlCommand($"CREATE DATABASE IF NOT EXISTS {db};", conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                else
                {
                    var builder = new SqlConnectionStringBuilder(ConnectionString);
                    using (var conn = new SqlConnection(builder.ConnectionString.Replace(builder.InitialCatalog, "master")))
                    {
                        conn.Open();
                        using (var cmd = new SqlCommand($"IF DB_ID('{TargetDatabase}') IS NULL CREATE DATABASE {TargetDatabase};", conn))
                        {
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is MySqlException ||
                ex is DbException ||
                ex is InvalidOperationException ||
                ex is ConfigurationErrorsException)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                if (!string.IsNullOrEmpty(errorMessage))
                {
                    // throw new NotSupportedException($"{AppSettings.DBO_FATAL_ERROR}:\n{errorMessage}");
                    string safeMessage = HttpUtility.JavaScriptStringEncode($"{AppSettings.DBO_FATAL_ERROR}: {errorMessage}");
                    HttpContext.Current?.Response.Write($"<script>alert('❌ {safeMessage}');</script>");
                }
                else
                {
                    AppSettings.isDataBaseExist = true;
                }
            }
        }

        private static void CreateTablesIfNotExist()
        {
            string appointmentsSql;
            string errorsSql;

            switch (dataBaseType)
            {
                case DatabaseType.MySql:
                    appointmentsSql = DbSettings.CheckTabAppointmentsMySql;
                    errorsSql = DbSettings.CheckTabErrorsMySql;
                    break;

                case DatabaseType.SqlServer:
                    appointmentsSql = DbSettings.CheckTabAppointmentsMsSql;
                    errorsSql = DbSettings.CheckTabErrorsMsSql;
                    break;

                default:
                    throw new NotSupportedException($"{AppSettings.DBO_GENER_ERROR}");
            }

            if (!AppSettings.isTableErrExist)
                CreateErrorsTableIfNotExists(errorsSql);
            if (!AppSettings.isTableAppExist)
                CreateAppointmentsTableIfNotExists(appointmentsSql);
        }

        private static void CreateAppointmentsTableIfNotExists(string sqlQuery) => ExecuteNonQuery(sqlQuery, Tables.AppointmentsTable);
        private static void CreateErrorsTableIfNotExists(string sqlQuery) => ExecuteNonQuery(sqlQuery, Tables.ErrorsTable);


        private static void ExecuteNonQuery(string sql, Tables table)
        {
            string errorMessage = null;
            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = sql;
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is MySqlException ||
                ex is DbException ||
                ex is InvalidOperationException ||
                ex is ConfigurationErrorsException)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                if (!string.IsNullOrEmpty(errorMessage))
                {
                    if (AppSettings.isTableErrExist)
                        SaveErrorLog(errorMessage);
                    else
                    {
                        //throw new NotSupportedException($"{AppSettings.TBL_FATAL_ERROR} {DbSettings.TABLES[(int)table]}:\n{errorMessage}");
                        string safeMessage = HttpUtility.JavaScriptStringEncode($"{AppSettings.TBL_FATAL_ERROR}: {errorMessage}");
                        HttpContext.Current?.Response.Write($"<script>alert('❌ {safeMessage}');</script>");
                    }
                }
                else
                {
                    if (table == Tables.AppointmentsTable)
                        AppSettings.isTableAppExist = true;
                    else
                        AppSettings.isTableErrExist = true;
                }
            }
        }
        #endregion DEFINITIONS_AND_VALIDATIONS

        #region SET_AND_GET_DATA

        private static string GetInsertCommand()
        {
            string InsertAppointmentsSql = null;
            switch (dataBaseType)
            {
                case DatabaseType.MySql:
                    InsertAppointmentsSql = DbSettings.InsertAppointmentsMySql;
                    break;
                case DatabaseType.SqlServer:
                    InsertAppointmentsSql = DbSettings.InsertAppointmentsMsSql;
                    break;
                default:
                    throw new NotSupportedException($"{AppSettings.DBO_GENER_ERROR}");
            }

            return InsertAppointmentsSql;
        }

        public static void SaveAppointments(List<Appointment> appointments)
        {
            EnsureDatabaseAndTablesExist();
            string errorMessage = null;
            string sqlInsertQuery = GetInsertCommand();
            if (!AppSettings.isTableAppExist || string.IsNullOrEmpty(sqlInsertQuery))
                return;

            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = sqlInsertQuery;
                        AddParameters(cmd);

                        foreach (var appt in appointments)
                        {
                            appt.Age    = Appointment.GetAge(appt.BirthDate);
                            appt.Phone  = appt.Phone.Replace("-", "");
                            SetParameterValues(cmd, appt);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex) when (
                ex is SqlException ||
                ex is MySqlException ||
                ex is DbException ||
                ex is InvalidOperationException ||
                ex is ConfigurationErrorsException)
            {
                errorMessage = ex.Message;
            }
            finally
            {
                if (!string.IsNullOrEmpty(errorMessage))
                {
                    if (AppSettings.isTableErrExist)
                        SaveErrorLog($"{AppSettings.SAVE_APPS_ERROR}{errorMessage}");
                    else
                    {
                        string safeMessage = HttpUtility.JavaScriptStringEncode(AppSettings.SAVE_APPS_ERROR + errorMessage);
                        HttpContext.Current?.Response.Write($"<script>alert('❌ {safeMessage}');</script>");
                    }
                }
            }
        }

        private static void AddParameters(IDbCommand cmd)
        {
            AddParam(cmd, "@AppId",                  DbType.Int32);
            AddParam(cmd, "@AppDate",                DbType.DateTime);
            AddParam(cmd, "@IsActive",               DbType.Boolean);
            AddParam(cmd, "@DiaryInternalId",        DbType.Int32);
            AddParam(cmd, "@DiaryInternalName",      DbType.String);
            AddParam(cmd, "@PatientNumber",          DbType.Int32);
            AddParam(cmd, "@FullName",               DbType.String);
            AddParam(cmd, "@Gender",                 DbType.String);
            AddParam(cmd, "@BirthDate",              DbType.DateTime);
            AddParam(cmd, "@Phone",                  DbType.String);
            AddParam(cmd, "@ClinicInternalIdNumber", DbType.Int32);
            AddParam(cmd, "@ClinicInternalIdName",   DbType.String);
            AddParam(cmd, "@ClinicName",             DbType.String);
            AddParam(cmd, "@Age",                    DbType.Int32);
        }

        private static void SetParameterValues(IDbCommand cmd, Appointment appt)
        {
            SetParam(cmd, "@AppId",                  appt.AppId);
            SetParam(cmd, "@AppDate",                appt.AppDate);
            SetParam(cmd, "@IsActive",               appt.IsActive);
            SetParam(cmd, "@DiaryInternalId",        appt.DiaryInternalId);
            SetParam(cmd, "@DiaryInternalName",      appt.DiaryInternalName);
            SetParam(cmd, "@PatientNumber",          appt.PatientNumber);
            SetParam(cmd, "@FullName",               appt.FullName);
            SetParam(cmd, "@Gender",                 appt.Gender);
            SetParam(cmd, "@BirthDate",              appt.BirthDate);
            SetParam(cmd, "@Phone",                  appt.Phone);
            SetParam(cmd, "@ClinicInternalIdNumber", appt.ClinicInternalIdNumber);
            SetParam(cmd, "@ClinicInternalIdName",   appt.ClinicInternalIdName);
            SetParam(cmd, "@ClinicName",             appt.ClinicName);
            SetParam(cmd, "@Age",                    appt.Age);
        }

        private static void AddParam(IDbCommand cmd, string name, DbType type)
        {
            var param = cmd.CreateParameter();
            param.ParameterName = name;
            param.DbType = type;
            cmd.Parameters.Add(param);
        }

        private static void SetParam(IDbCommand cmd, string name, object value)
        {
            ((IDbDataParameter)cmd.Parameters[name]).Value = value ?? DBNull.Value;
        }

        public static void SaveErrorLog(string message, params int[] values)
        {
            EnsureDatabaseAndTablesExist();
            if (!AppSettings.isTableErrExist)
                return;

            try
            {
                using (var conn = GetConnection())
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        string insertSql = (dataBaseType == DatabaseType.MySql) ? 
                            DbSettings.InsertErrorMySql : 
                            DbSettings.InsertErrorMsSql;
                        cmd.CommandText = insertSql;
                        AddParam(cmd, "@Message",       DbType.String);
                        SetParam(cmd, "@Message",       message);
                        
                        AddParam(cmd, "@AppId",         DbType.Int32);
                        AddParam(cmd, "@PatientNumber", DbType.Int32);

                        if (values != null && values.Length > 0)
                        {
                            for (int i = 0; i < values.Length; i++)
                            {
                                switch (i)
                                {
                                    case 0:
                                        SetParam(cmd, "@AppId", values[i]);
                                        break;
                                    case 1:
                                        SetParam(cmd, "@PatientNumber", values[i]);
                                        break;
                                }
                            }
                        }
                        else
                        {
                            SetParam(cmd, "@AppId", 0);
                            SetParam(cmd, "@PatientNumber", 0);
                        }
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                string safeMessage = HttpUtility.JavaScriptStringEncode($"{AppSettings.SAVE_ERRS_ERROR}: {ex.Message}");
                HttpContext.Current?.Response.Write($"<script>alert('❌ {safeMessage}');</script>");
            }
        }

        public static List<Appointment> LoadAppointments()
        {
            var list = new List<Appointment>();
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(DbSettings.SelectAppointmentsSql, conn);
                var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new Appointment
                    {
                        AppId                   = (int)reader["AppId"],
                        FullName                = reader["FullName"].ToString(),
                        AppDate                 = Convert.ToDateTime(reader["AppDate"]),
                        IsActive                = Convert.ToBoolean(reader["IsActive"]),
                        DiaryInternalId         = (int)reader["DiaryInternalId"],
                        DiaryInternalName       = reader["DiaryInternalName"].ToString(),
                        PatientNumber           = (int) reader["PatientNumber"],
                        Gender                  = reader["Gender"].ToString(),
                        BirthDate               = Convert.ToDateTime(reader["BirthDate"]),
                        Phone                   = reader["Phone"].ToString(),
                        ClinicInternalIdNumber  = (int) reader["ClinicInternalIdNumber"],
                        ClinicInternalIdName    = reader["ClinicInternalIdName"].ToString(),
                        ClinicName              = reader["ClinicName"].ToString(),
                        Age                     = (int)reader["Age"]
                    });
                }
            }

            return list;
        }

        public static List<ErrorLog> LoadErrors()
        {
            var list = new List<ErrorLog>();
            using (var conn = new SqlConnection(ConnectionString))
            {
                conn.Open();
                var cmd = new SqlCommand(DbSettings.SelectErrorsSql, conn);
                var reader = cmd.ExecuteReader();
                while (reader.Read())
                {
                    list.Add(new ErrorLog
                    {
                        CreatedAt       = (DateTime)reader["CreatedAt"],
                        Message         = reader["Message"].ToString(),
                        AppId           = (int)reader["AppId"],
                        PatientNumber   = (int)reader["PatientNumber"]
                    });
                }
            }

            return list;
        }
#endregion SET_END_GET_DATA

#region VARIANTS
        //public static void SaveAppointments(List<Appointment> appointmentsList)
        //{
        //    EnsureDatabaseAndTablesExist();
        //    using (var conn = new SqlConnection(ConnectionString))
        //    {
        //        conn.Open();

        //        using (var cmd = new SqlCommand(GetInsertCommand(), conn))
        //        {
        //            // Parameters addition takes place once:
        //            cmd.Parameters.Add("@AppId",                    SqlDbType.Int); // ???
        //            cmd.Parameters.Add("@AppDate",                  SqlDbType.DateTime);
        //            cmd.Parameters.Add("@IsActive",                 SqlDbType.Bit);
        //            cmd.Parameters.Add("@DiaryInternalId",          SqlDbType.Int); // ???
        //            cmd.Parameters.Add("@DiaryInternalName",        SqlDbType.NVarChar, 50);
        //            cmd.Parameters.Add("@PatientNumber",            SqlDbType.Int); // ???
        //            cmd.Parameters.Add("@FullName",                 SqlDbType.NVarChar, 100);
        //            cmd.Parameters.Add("@Gender",                   SqlDbType.NVarChar, 10);
        //            cmd.Parameters.Add("@BirthDate",                SqlDbType.DateTime);
        //            cmd.Parameters.Add("@Phone",                    SqlDbType.NVarChar, 10);
        //            cmd.Parameters.Add("@ClinicInternalIdNumber",   SqlDbType.Int); // ???
        //            cmd.Parameters.Add("@ClinicInternalIdName",     SqlDbType.NVarChar, 50);
        //            cmd.Parameters.Add("@ClinicName",               SqlDbType.NVarChar, 50);
        //            cmd.Parameters.Add("@Age",                      SqlDbType.Int);

        //            foreach (var appointment in appointmentsList)
        //            {
        //                cmd.Parameters["@AppId"].Value                  = appointment.AppId;
        //                cmd.Parameters["@AppDate"].Value                = appointment.AppDate;
        //                cmd.Parameters["@IsActive"].Value               = appointment.IsActive;
        //                cmd.Parameters["@DiaryInternalId"].Value        = appointment.DiaryInternalId;
        //                cmd.Parameters["@DiaryInternalName"].Value      = appointment.DiaryInternalName;
        //                cmd.Parameters["@PatientNumber"].Value          = appointment.PatientNumber;
        //                cmd.Parameters["@FullName"].Value               = appointment.FullName;
        //                cmd.Parameters["@Gender"].Value                 = appointment.Gender;
        //                cmd.Parameters["@BirthDate"].Value              = appointment.BirthDate;
        //                cmd.Parameters["@Phone"].Value                  = appointment.Phone;
        //                cmd.Parameters["@ClinicInternalIdNumber"].Value = appointment.ClinicInternalIdNumber;
        //                cmd.Parameters["@ClinicInternalIdName"].Value   = appointment.ClinicInternalIdName;
        //                cmd.Parameters["@ClinicName"].Value             = appointment.ClinicName;
        //                cmd.Parameters["@Age"].Value                    = appointment.Age;

        //                cmd.ExecuteNonQuery();
        //            }
        //        }
        //    }
        //}

        //private static void AddParameter(IDbCommand cmd, string name, object value)
        //{
        //    var p = cmd.CreateParameter();
        //    p.ParameterName = name;
        //    p.Value = value ?? DBNull.Value;
        //    cmd.Parameters.Add(p);
        //}
#endregion VARIANTS
    }
}