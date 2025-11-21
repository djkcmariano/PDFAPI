using clsBase;
using PDFAPI.Helpers;
using PDFAPI.Models;
using System;
using System.IO;
using System.Web.Http;

namespace PDFAPI.Controllers
{
    [RoutePrefix("api/config")]
    public class ConfigController : ApiController
    {
        private readonly string iniFilePath;

        public ConfigController()
        {
            iniFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "connection.ini");
        }

        [HttpPost]
        [Route("save-dbconfig")]
        public IHttpActionResult SaveDbConfig([FromBody] DbConfig request)
        {
            if (request == null)
                return BadRequest("Request body is empty.");

            if (string.IsNullOrWhiteSpace(request.Server) ||
                string.IsNullOrWhiteSpace(request.Database) ||
                string.IsNullOrWhiteSpace(request.User) ||
                string.IsNullOrWhiteSpace(request.Password))
            {
                return BadRequest("All fields (Server, Database, User, Password) are required.");
            }

            try
            {
                // Encrypt the fields
                string encServer = PeopleCoreCrypt.Encrypt(request.Server.Trim());
                string encDatabase = PeopleCoreCrypt.Encrypt(request.Database.Trim());
                string encUser = PeopleCoreCrypt.Encrypt(request.User.Trim());
                string encPassword = PeopleCoreCrypt.Encrypt(request.Password.Trim());

                // Write encrypted values to file
                string[] lines =
                {
                    encServer,
                    encDatabase,
                    encUser,
                    encPassword
                };

                File.WriteAllLines(iniFilePath, lines);

                return Ok(new
                {
                    Message = "Database configuration saved successfully.",
                    FilePath = iniFilePath
                });
            }
            catch (Exception ex)
            {
                return InternalServerError(new Exception(
                    $"Failed to save connection.ini: {ex.Message}"
                ));
            }
        }
    }
}
