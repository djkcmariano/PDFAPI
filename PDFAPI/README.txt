PDFAPI - RDLC Report Generator and PDF Encryptor
================================================

Version: 1.0
Framework: ASP.NET Web API (.NET Framework 4.8)
Purpose: Automated RDLC report generation, PDF encryption, and email delivery through SQL Server.
Author : Dee Jann Karlo C. Mariano
Date: 2025/11/3

------------------------------------------------
(THIS SECTION IS FOR ANOTHER VERSION OR UPDATE)
------------------------------------------------
OVERVIEW
------------------------------------------------
PDFAPI is a backend service designed to automate report generation and secure distribution.
It integrates Microsoft RDLC, iText7 PDF libraries, and SQL Server Mail into a single pipeline
for producing encrypted PDF reports and dispatching them via email.

The system exposes an API endpoint that receives report parameters, generates the RDLC report,
encrypts it with a password, saves the result to disk, and triggers a SQL stored procedure
(sp_send_dbmail) to send the file as an attachment.

------------------------------------------------
CORE FEATURES
------------------------------------------------
1. Dynamic RDLC Rendering - Uses Microsoft.Reporting.WebForms to process .rdlc templates.
2. PDF Encryption - Utilizes iText7 and BouncyCastle to apply password-based encryption.
3. SQL-based Email Dispatch - Executes SQL stored procedure sp_send_dbmail for emailing.
4. File Storage Management - Saves encrypted reports to a disk directory from configuration.

------------------------------------------------
SYSTEM FLOW
------------------------------------------------
1. API Request
   Endpoint: POST /api/report/generate

   Sample Payload:
   {
  "reportNo": 697,
  "userNo": -99,
  "paylocNo": 8,
  "parameters": {
    "filterbyno": "1", -- Meaning Employee Number
    "filterbyid": "12373", -- Employee Number
    "PayMainNo": "179504" 
  }
}

2. Report Generation
   - RDLC template is loaded based on ReportNo.
   - Parameters are applied and rendered using LocalReport.
   - Output exported as PDF bytes.

3. PDF Encryption
   - PDF passed to PdfEncryptor.Encrypt().
   - Encrypted with configured password.
   - Saved to disk at the defined path.

4. Email Dispatch
   - API executes stored procedure:
     EXEC dbo.SendReportEmail @UserNo = 9999, @FilePath = 'D:\Reports\HR_Report_20251031.pdf'
   - SQL Server sends email via sp_send_dbmail.

------------------------------------------------
ARCHITECTURE
------------------------------------------------
Component                  | Responsibility                      | Technology
----------------------------|--------------------------------------|-------------
Controllers                 | Accepts requests / API responses     | ASP.NET Web API
ReportService.cs            | Generates RDLC / PDF export          | Microsoft.Reporting
PdfEncryptor.cs             | Applies password encryption          | iText7 + BouncyCastle
DatabaseHelper.cs           | Executes SQL mail procedures         | System.Data.SqlClient
Models                      | Defines request/response objects     | C# POCO classes

------------------------------------------------
DEPENDENCIES
------------------------------------------------
Library                                    | Purpose                        | Version
-------------------------------------------|--------------------------------|---------
Microsoft.ReportingServices.ReportViewer... | RDLC rendering                 | 150.1484.0
iText7, iText7.BouncyCastle.Adapter, iText7.Commons | PDF creation & encryption | 8.0.1
EnterpriseLibrary.Data                     | Database access                | 6.0.1304.0
Newtonsoft.Json                            | JSON parsing                   | 13.0.3
Microsoft.AspNet.WebApi                    | REST API framework             | 5.2.9
SQL Server                                 | sp_send_dbmail email service   | -

------------------------------------------------
CONFIGURATION
------------------------------------------------
appsettings.json Example:
  "Kestrel": {
    "Endpoints": {
      "Http": { "Url": "http://0.0.0.0:5065" }
    }
  }
}


DATABASE CONNECTION
1. API Request
   Endpoint: POST /api/config/save-dbconfig

   Sample Payload:
{
  "Server": "ServerName",
  "Database": "DBName",
  "User": "sa",
  "Password": "SuperSecuredPasswordOf2025"
}

------------------------------------------------
BUILD AND RUN
------------------------------------------------
1. Restore NuGet packages:
   Update-Package -Reinstall

2. Clean and rebuild project:
   - Delete /bin and /obj folders
   - Rebuild solution

3. Run the project using IIS Express or local IIS.

4. Test API endpoint:
   http://localhost:5065/api/report/generate

------------------------------------------------
ERROR HANDLING
------------------------------------------------
Common Issues:
Error Message                                      | Description                                      | Resolution
---------------------------------------------------|--------------------------------------------------|-------------
Could not load file or assembly ‘itext.commons’    | Version mismatch between assemblies              | Ensure all iText7 packages have same version
PdfException / BouncyCastleFactoryCreator          | Missing encryption adapter                       | Install iText7.BouncyCastle.Adapter + iText7.Commons
SQL mail error                                     | SQL mail profile not configured                  | Check sp_send_dbmail setup

------------------------------------------------
MAINTENANCE NOTES
------------------------------------------------
- Keep all iText7 package versions aligned.
- Ensure OutputDirectory has write permissions for IIS AppPool identity.
- Regularly delete old reports to manage disk space.
- Monitor msdb mail logs for failed SQL mail jobs.

------------------------------------------------
FUTURE ENHANCEMENTS
------------------------------------------------
- Scheduled cleanup for old reports.
- Centralized logging (Serilog / App Insights).
- Migration to .NET 6+ for long-term support.
