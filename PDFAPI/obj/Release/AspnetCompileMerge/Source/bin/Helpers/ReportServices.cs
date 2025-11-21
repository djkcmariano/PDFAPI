using Microsoft.ReportingServices.Interfaces;
using PDFAPI.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading.Tasks;

namespace PDFAPI.Helpers
{
    public static class ReportService
    {
        private static bool IsPayslipReport(int reportNo)
        {
            var result = SQLHelp.ExecuteScalar("EGetPayslipReport", reportNo);
            return result != null && SQLHelp.Generic.ToInt(result) == 1;
        }

        private static string GetEmployeeCodeByPayMainNo(int payMainNo)
        {
            DataTable dt = SQLHelp.ExecuteDataTable("EGetEmployeeCodeEPayMain", payMainNo);
            return (dt != null && dt.Rows.Count > 0) ? dt.Rows[0]["EmployeeCode"].ToString() : "Unknown";
        }

        private static string GetUserPasswordByEmployeeCode(string employeeCode)
        {
            DataTable dt = SQLHelp.ExecuteDataTable("EGetUserPassword", employeeCode);
            return (dt != null && dt.Rows.Count > 0) ? dt.Rows[0]["PasswordE"].ToString() : employeeCode;
        }


        public static async Task<string> GenerateAndEmailReportAsync(int reportNo, int onlineuserno, int paylocno, Dictionary<string, object> parameters)
        {
            string employeecode = string.Empty;
            string password = string.Empty;

            if (IsPayslipReport(reportNo))
            {
                employeecode = GetEmployeeCodeByPayMainNo(SQLHelp.Generic.ToInt(parameters.ContainsKey("PayMainNo") ? parameters["PayMainNo"] : 0));
            }

            password = GetUserPasswordByEmployeeCode(employeecode);
            password = PeopleCoreCrypt.Decrypt(password);

            byte[] pdfBytes = ReportRenderer.RenderReport(reportNo, onlineuserno, paylocno, parameters);
            if (pdfBytes == null || pdfBytes.Length == 0)
                throw new Exception("Failed to render report.");

            string basePath = SQLHelp.GetBasePath(reportNo, "pdf");
            if (!Directory.Exists(basePath))
                Directory.CreateDirectory(basePath);

            string filePath = Path.Combine(basePath, $"{employeecode}.pdf");

            if (File.Exists(filePath))
                File.Delete(filePath);

            byte[] encrypted = PdfEncryptor.Encrypt(pdfBytes, password);

            
            await Task.Run(() => File.WriteAllBytes(filePath, encrypted));

            
            SQLHelp.ExecuteNonQuery("ESendPayslipEmail", employeecode, filePath, SQLHelp.Generic.ToInt(parameters.ContainsKey("PayMainNo") ? parameters["PayMainNo"] : 0));

            return filePath;
        }
    }
}
