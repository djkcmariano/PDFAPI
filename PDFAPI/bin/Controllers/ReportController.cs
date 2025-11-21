using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Threading.Tasks;
using System.Web.Http;
using PDFAPI.Helpers;
using PDFAPI.Models;

namespace PDFAPI.Controllers
{
    [RoutePrefix("api/report")]
    public class ReportController : ApiController
    {
        [HttpPost]
        [Route("generate-pdf")]
        public async Task<IHttpActionResult> GenerateSingle([FromBody] ReportRequest request)
        {
            try
            {
                if (request.UserNo == 0) return BadRequest("Invalid User");
                if (request.PaylocNo == 0) return BadRequest("Invalid Company");

                var parameters = new Dictionary<string, object>
                {
                    { "OnlineUserNo", request.UserNo },
                    { "PayLocNo", request.PaylocNo }
                };

                string filePath = await ReportService.GenerateAndEmailReportAsync(request.ReportNo, request.UserNo, request.PaylocNo, request.Parameters);
                return Ok(new { Message = "Payslip generated successfully.", File = filePath });
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }
        [HttpPost]
        [Route("send-payslip")]
        public IHttpActionResult SendPayslip([FromBody] ReportRequest request)
        {
            try
            {
                if (request.UserNo == 0) return BadRequest("Invalid User");
                if (request.PaylocNo == 0) return BadRequest("Invalid Company");

                int count = ReportService.QueuePayslips(request);

                return Ok(new { Message = $"{count} Payslip(s) have been queued for sending." });
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }
        [Route("process-next")]
        [HttpPost]
        public async Task<IHttpActionResult> ProcessNextPayslip([FromBody] ReportRequest request)
        {
            try
            {
                string result = await ReportService.ProcessNextJob(request);
                return Ok(new { Message = result });
            }
            catch (Exception ex)
            {
                return InternalServerError(ex);
            }
        }

        //[Route("send-payslip")]
        //public async Task<IHttpActionResult> SendPayslip([FromBody] ReportRequest request)
        //{
        //    try
        //    {
        //        if (request.UserNo == 0) return BadRequest("Invalid User");
        //        if (request.PaylocNo == 0) return BadRequest("Invalid Company");

        //        var parameters = new Dictionary<string, object>
        //        {
        //            { "OnlineUserNo", request.UserNo },
        //            { "PayLocNo", request.PaylocNo }
        //        };

        //        if (request.Parameters != null && request.Parameters.ContainsKey("PayNo"))
        //        {
        //            parameters["PayNo"] = request.Parameters["PayNo"];
        //        }


        //        int PayNo = SQLHelp.Generic.ToInt(parameters.ContainsKey("PayNo") ? parameters["PayNo"] : 0);
        //        DataTable employees = SQLHelp.GetPayrollEmployees(PayNo);
        //        var generatedFiles = new List<string>();
        //        int count = 0;
        //        foreach (DataRow row in employees.Rows)
        //        {
        //            parameters["filterbyno"] = 1;
        //            parameters["filterbyid"] = row["EmployeeNo"];
        //            parameters["PayMainNo"] = row["PayMainNo"];

        //            SQLHelp.ExecuteScalar("EPaySlipEmailQueue_WebSave", row["EmployeeNo"], row["PayMainNo"]);
        //            //string filePath = await ReportService.GenerateAndEmailReportAsync(request.ReportNo, request.UserNo, request.PaylocNo, parameters);

        //            //generatedFiles.Add(filePath);

        //            count ++;
        //        }
        //        return Ok(new { Message = count + " Payslip(s) have been queued for sending."});
        //        //return Ok(new{Message = "Payslip(s) generated successfully.",Files = generatedFiles});

        //    }
        //    catch (Exception ex)
        //    {
        //        return InternalServerError(ex);
        //    }
        //}


    }
}
