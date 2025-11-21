using Microsoft.Ajax.Utilities;
using Microsoft.ReportingServices.Interfaces;
using Newtonsoft.Json;
using PDFAPI.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PDFAPI.Helpers
{
    public static class ReportService
    {
        
        //Check if report is PaySlip
        private static bool IsPayslipReport(int reportNo)
        {
            var result = SQLHelp.ExecuteScalar("EGetPayslipReport", reportNo);
            return result != null && SQLHelp.Generic.ToInt(result) == 1;
        }


        // Get the EmployeeCode - will be used for file name
        private static string GetEmployeeCodeByPayMainNo(int payMainNo)
        {
            DataTable dt = SQLHelp.ExecuteDataTable("EGetEmployeeCodeEPayMain", payMainNo);
            return (dt != null && dt.Rows.Count > 0) ? dt.Rows[0]["EmployeeCode"].ToString() : "Unknown";
        }

        //Get the password used in 
        private static string GetUserPasswordByEmployeeCode(string employeeCode)
        {
            DataTable dt = SQLHelp.ExecuteDataTable("EGetUserPassword", employeeCode);
            return (dt != null && dt.Rows.Count > 0) ? dt.Rows[0]["PasswordE"].ToString() : employeeCode;
        }


        public static int QueuePayslips(ReportRequest request)
         {
            int count = 0;
            int payNo = SQLHelp.Generic.ToInt(request.Parameters?["PayNo"] ?? 0);
            DataTable employees = SQLHelp.GetPayrollEmployees(payNo);

            foreach (DataRow row in employees.Rows)
            {
                SQLHelp.ExecuteScalar("EPaySlipEmailQueue_WebSave", row["EmployeeNo"], row["PayMainNo"]);
                count++;
            }

            // Optionally trigger the first job automatically
            Task.Run(() => ProcessNextJobAsync(request));

            return count;
        }

        public static async  Task<string> ProcessNextJob(ReportRequest request)
        {
            DataTable dt = SQLHelp.ExecuteDataTable( "EGetPayslipQueue");

            if (dt.Rows.Count == 0) return "All jobs processed";

            DataRow row = dt.Rows[0];
            int queueNo = Convert.ToInt32(row["PayslipEmailQueueNo"]);
            string empCode = row["EmployeeCode"].ToString();
            int payMainNo = Convert.ToInt32(row["PayMainNo"]);

            // Mark job as "In Progress"
            SQLHelp.ExecuteNonQuery("EPayslipQueueUpdateStatus",1,queueNo,"");

            try
            {
                var parameters = new Dictionary<string, object>
            {
                {"filterbyno", 1},
                {"filterbyid", empCode},
                {"PayMainNo", payMainNo}
            };



                int reportNo = request?.ReportNo ?? 0;    
                int payLocNo = request?.PaylocNo ?? 0;
                int userno = request?.UserNo ?? 0;
                // Generate the report for this employee
                await  ReportService.GenerateAndEmailReportAsync(reportNo, userno, payLocNo, parameters);

                //// Update queue as completed
                //SQLHelp.ExecuteNonQuery("EPayslipQueueUpdateStatus",2, queueNo,filePath);

                // Trigger next job asynchronously
                Task.Run(() => ProcessNextJobAsync(request));

                return $"Processed {empCode}";
            }
            catch
            {
                SQLHelp.ExecuteNonQuery("EPayslipQueueUpdateStatus", 3, queueNo, "");
                throw;
            }
        }

        private static readonly HttpClient _http = new HttpClient();

        private static async Task ProcessNextJobAsync(ReportRequest request)
        {
            DataTable dt = SQLHelp.ExecuteDataTable("EGetAPIPaySlipSettings", 3);
            if (dt.Rows.Count == 0)
                return;

            DataRow row = dt.Rows[0];
            string serverUrl = row["APIPayslipSettingsDesc"].ToString();



            while (true)
            {
                try
                {
                    await Task.Delay(1000); // non-blocking delay

                    // Build JSON payload from request
                     var json = JsonConvert.SerializeObject(request);
                    var content = new StringContent(json, Encoding.UTF8, "application/json");

                    // POST to API
                    HttpResponseMessage response = await _http.PostAsync(serverUrl, content);
                    response.EnsureSuccessStatusCode(); // throws if not 2xx

                    string result = await response.Content.ReadAsStringAsync();
                    Console.WriteLine(result); // optional logging

                }
                catch (HttpRequestException httpEx)
                {
                    Console.WriteLine($"HTTP error: {httpEx.Message}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"General error: {ex.Message}");
                }
            }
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

            
           File.WriteAllBytes(filePath, encrypted);

            
            SQLHelp.ExecuteNonQuery("ESendPayslipEmail", employeecode, filePath, SQLHelp.Generic.ToInt(parameters.ContainsKey("PayMainNo") ? parameters["PayMainNo"] : 0));

            return filePath;
        }
    }
}
