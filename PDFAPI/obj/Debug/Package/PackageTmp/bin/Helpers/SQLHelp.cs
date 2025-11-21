using Microsoft.Practices.EnterpriseLibrary.Data;
using Microsoft.Practices.EnterpriseLibrary.Data.Sql;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace PDFAPI.Helpers
{
    public static class SQLHelp
    {
        private static readonly string connStr;
        private static readonly Database db;

        public static string PdfBasePath { get; private set; }
        public static string ConnectionString => connStr;
        static SQLHelp()
        {
            try
            {
                string iniPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "connection.ini");
                if (!File.Exists(iniPath))
                    throw new FileNotFoundException($"Missing configuration file: {iniPath}");

                var lines = File.ReadAllLines(iniPath);
                if (lines.Length < 4)
                    throw new Exception("Invalid connection.ini format. Expected 4 lines (Server, Database, User, Password).");

                string server = PeopleCoreCrypt.Decrypt(lines[0]);
                string database = PeopleCoreCrypt.Decrypt(lines[1]);
                string user = PeopleCoreCrypt.Decrypt(lines[2]);
                string password = PeopleCoreCrypt.Decrypt(lines[3]);

                var builder = new SqlConnectionStringBuilder
                {
                    DataSource = server,
                    InitialCatalog = database,
                    UserID = user,
                    Password = password,
                    MultipleActiveResultSets = true,
                    TrustServerCertificate = true
                };

                connStr = builder.ConnectionString;
                db = new SqlDatabase(connStr);
            }
            catch (Exception ex)
            {
                throw new Exception($"SQLHelp initialization failed: {ex.Message}", ex);
            }
        }
        //static SQLHelp()
        //{
        //    try
        //    {
        //        var configText = File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json"));

        //        string encConn = ExtractValue(configText, "dbConnection");
        //        if (string.IsNullOrEmpty(encConn))
        //            throw new Exception("Encrypted dbConnection missing in appsettings.json");

        //        connStr = PeopleCoreCrypt.Decrypt(encConn);
        //        db = new Microsoft.Practices.EnterpriseLibrary.Data.Sql.SqlDatabase(connStr);
        //    }
        //    catch (Exception ex)
        //    {
        //        throw new Exception($"SQLHelp initialization failed: {ex.Message}", ex);
        //    }
        //}

        #region 🔸 Dynamic Report Helpers

        public static string GetBasePath(int reportNo, string pathType = "rdlc")
        {
            DataTable dt = ExecuteDataTable("ESystemSettings_WebOne", reportNo);
            if (dt == null || dt.Rows.Count == 0)
                return null;

            string rdlcPath = dt.Rows[0]["RdlcPath"].ToString();
            string pdfPath = dt.Rows[0]["PdfPath"].ToString();

            return pathType.Equals("pdf", StringComparison.OrdinalIgnoreCase) ? pdfPath : rdlcPath;
        }

        public static Dictionary<string, object> BuildParameters(int reportNo, int onlineUserNo, int payLocNo, Dictionary<string, object> userParams)
        {
            var parameters = new Dictionary<string, object>
            {
                { "onlineuserno", onlineUserNo },
                { "paylocno", payLocNo }
            };

            DataTable paramDefs = ExecuteDataTable("EReportParam_Web", onlineUserNo, reportNo);
            if (paramDefs == null || paramDefs.Rows.Count == 0)
                return parameters;

            foreach (DataRow row in paramDefs.Rows)
            {
                string paramName = row["ReportField"].ToString();

                if (userParams != null && userParams.ContainsKey(paramName))
                    parameters[paramName] = userParams[paramName];
                else
                    parameters[paramName] = DBNull.Value;
            }

            return parameters;
        }

        public static DataTable GetReportData(int reportNo, Dictionary<string, object> parameters)
        {
            DataTable rptDef = ExecuteDataTable("EReport_WebGet", reportNo);
            if (rptDef == null || rptDef.Rows.Count == 0)
                throw new Exception($"No data source defined for ReportNo {reportNo}.");

            string dataSourceProc = rptDef.Rows[0]["Datasource"].ToString();
            return ExecuteDataTable(dataSourceProc, parameters?.Values?.ToArray() ?? new object[] { });
        }


        public static DataTable GetPayrollEmployees(int payNo)
        {
            return ExecuteDataTable("EGetPayMainEmployee",payNo);
        }


        public static DataTable GetSubReports(int reportNo)
        {
            return ExecuteDataTable("EReportDeti_Web", 0, reportNo);
        }

        public static DataTable GetSubReportData(int reportNo, Dictionary<string, object> parameters)
        {
            DataTable rptDef = ExecuteDataTable("EReportDeti_WebGet", reportNo);
            if (rptDef == null || rptDef.Rows.Count == 0)
                throw new Exception($"No data source defined for SubReportNo {reportNo}.");

            string dataSourceProc = rptDef.Rows[0]["Datasource"].ToString();
            return ExecuteDataTable(dataSourceProc, parameters?.Values?.ToArray() ?? new object[] { });
        }

        public static Dictionary<string, object> GetSubReportParameters(int reportDetiNo, Dictionary<string, object> parentParams)
        {
            var subParams = new Dictionary<string, object>();
            DataTable paramDefs = ExecuteDataTable("EReportDetiParam_Web", 0, reportDetiNo);

            if (paramDefs == null)
                return subParams;

            foreach (DataRow row in paramDefs.Rows)
            {
                string paramName = row["ParamName"].ToString();
                object value = DBNull.Value;

                // 1. Check if the parameter exists in parentParams
                if (parentParams != null && parentParams.ContainsKey(paramName))
                {
                    value = parentParams[paramName];
                }

                // 2. Special mapping: if filterbyno=1 and subreport expects EmployeeNo
                if (paramName.Equals("EmployeeNo", StringComparison.OrdinalIgnoreCase)
                    && parentParams != null
                    && parentParams.TryGetValue("filterbyno", out var filterByNo)
                    && filterByNo?.ToString() == "1"
                    && parentParams.TryGetValue("filterbyid", out var filterById))
                {
                    value = filterById;
                }

                subParams[paramName] = value;
            }

            return subParams;
        }

        #endregion

        #region 🔸 Database Access Helpers

        public static DataTable ExecuteDataTable(string storedProc, params object[] parameters)
        {
            try
            {
                using (DataSet ds = ExecuteDataSet(storedProc, parameters))
                {
                    return (ds != null && ds.Tables.Count > 0) ? ds.Tables[0] : null;
                }
            }
            catch
            {
                return null;
            }
        }

        public static DataSet ExecuteDataSet(string storedProc, params object[] parameters)
        {
            try
            {
                var helper = new clsBase.SQLHelper();
                return helper.ExecuteDataset(connStr, storedProc, parameters);
            }
            catch
            {
                return null;
            }
        }

        public static int ExecuteNonQuery(string storedProc, params object[] parameters)
        {
            try
            {
                return db.ExecuteNonQuery(storedProc, parameters);
            }
            catch
            {
                return 0;
            }
        }

        public static object ExecuteScalar(string storedProc, params object[] parameters)
        {
            try
            {
                return db.ExecuteScalar(storedProc, parameters);
            }
            catch
            {
                return null;
            }
        }

        #endregion

        #region 🔸 Utility Converters

        public static class Generic
        {
            public static int ToInt(object obj) => obj != null && int.TryParse(obj.ToString(), out var val) ? val : 0;
            public static string ToStr(object obj) => obj?.ToString() ?? string.Empty;
            public static decimal ToDec(object obj) => obj != null && decimal.TryParse(obj.ToString(), out var val) ? val : 0;
            public static bool ToBol(object obj) => obj != null && bool.TryParse(obj.ToString(), out var val) && val;
            public static double ToDbl(object obj) => obj != null && double.TryParse(obj.ToString(), out var val) ? val : 0;
        }

        #endregion

        #region 🔸 Private Helpers

        private static string ExtractValue(string json, string key)
        {
            int start = json.IndexOf(key, StringComparison.OrdinalIgnoreCase);
            if (start < 0) return null;

            start = json.IndexOf(':', start);
            if (start < 0) return null;

            int quoteStart = json.IndexOf('"', start);
            int quoteEnd = json.IndexOf('"', quoteStart + 1);

            return (quoteStart > 0 && quoteEnd > quoteStart)
                ? json.Substring(quoteStart + 1, quoteEnd - quoteStart - 1)
                : null;
        }

        #endregion
    }
}
