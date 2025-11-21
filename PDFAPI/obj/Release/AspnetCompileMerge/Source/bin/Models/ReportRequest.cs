using System.Collections.Generic;
namespace PDFAPI.Models
{
    public class ReportRequest
    {
        public int ReportNo { get; set; }
        public int UserNo { get; set; }
        public int PaylocNo { get; set; }
        public Dictionary<string, object> Parameters { get; set; }
    }
}
