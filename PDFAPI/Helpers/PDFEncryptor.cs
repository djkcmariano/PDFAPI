using iText.Kernel.Pdf;
using System.IO;
using System.Text;

namespace PDFAPI.Helpers
{
    public static class PdfEncryptor
    {
        public static byte[] Encrypt(byte[] pdfBytes, string password)
        {
            byte[] passwordBytes = Encoding.UTF8.GetBytes(password);

            using (var inputStream = new MemoryStream(pdfBytes))
            using (var outputStream = new MemoryStream())
            {
                var writerProps = new WriterProperties()
                    .SetStandardEncryption(
                        passwordBytes,
                        passwordBytes,
                        EncryptionConstants.ALLOW_PRINTING,
                        EncryptionConstants.ENCRYPTION_AES_128
                    );

                using (var pdfReader = new PdfReader(inputStream))
                using (var pdfWriter = new PdfWriter(outputStream, writerProps))
                using (var pdfDoc = new PdfDocument(pdfReader, pdfWriter))
                {
                    // The encryption happens automatically during save
                }

                return outputStream.ToArray();
            }
        }
    }
}
