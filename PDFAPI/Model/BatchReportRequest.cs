namespace SecuredPDFApi.Models
{
    public class BatchReportRequest
    {
        public int ReportNo { get; set; }
        public string TransactionNo { get; set; }
        public int UserNo { get; set; }
    }
}
