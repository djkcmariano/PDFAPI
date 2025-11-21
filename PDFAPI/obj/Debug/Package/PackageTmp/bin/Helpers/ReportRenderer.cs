using Microsoft.Reporting.WinForms;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;

namespace PDFAPI.Helpers
{
    public static class ReportRenderer
    {
        public static byte[] RenderReport(int reportNo, int onlineuserno, int paylocno, Dictionary<string, object> userParams)
        {
            string reportPath = SQLHelp.GetBasePath(reportNo, "rdlc");
            if (!File.Exists(reportPath))
                throw new FileNotFoundException($"Report not found: {reportPath}");

            // Build main report parameters
            var parameters = SQLHelp.BuildParameters(reportNo, onlineuserno, paylocno, userParams);

            // Get main report data
            var mainData = SQLHelp.GetReportData(reportNo, parameters);

            // Prepare subreport dictionary: ReportName -> (DatasetName, DataTable)
            var subReportData = new Dictionary<string, (string datasetName, DataTable data)>();
            DataTable subReports = SQLHelp.GetSubReports(reportNo);

            foreach (DataRow row in subReports.Rows)
            {
                string subReportName = row["xFileName"].ToString(); // must match ReportName in main RDLC
                int subReportNo = Convert.ToInt32(row["reportDetiNo"]);

                var subParams = SQLHelp.GetSubReportParameters(subReportNo, parameters);

                var subData = SQLHelp.GetSubReportData(subReportNo, subParams) ?? new DataTable();
                string datasetNameInSubreport = row["dsName"].ToString(); // dataset name inside subreport

                subReportData[subReportName] = (datasetNameInSubreport, subData);
            }

            using (var localReport = new LocalReport())
            {
                localReport.ReportPath = reportPath;

                // Add main report dataset
                localReport.DataSources.Add(new ReportDataSource("ds", mainData));

                // Add main report parameters
                var paramList = new List<ReportParameter>();
                foreach (var kvp in parameters)
                    paramList.Add(new ReportParameter(kvp.Key, kvp.Value?.ToString() ?? ""));
                localReport.SetParameters(paramList);

                // Register SubreportProcessing **once**



                localReport.SubreportProcessing += (s, e) =>
                {
                    // e.ReportPath contains the ReportName of the subreport control
                    if (subReportData.TryGetValue(e.ReportPath, out var info))
                    {
                        e.DataSources.Add(new ReportDataSource(info.datasetName, info.data));
                    }
                    else
                    {
                        throw new Exception($"Subreport data not found for {e.ReportPath}");
                    }
                };

                // Render PDF
                return localReport.Render("PDF");
            }
        }
    }
}
