using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using UglyToad.PdfPig;

namespace StudentInformationSys.Services
{
    public class TextExtractionService
    {
        private const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB
        private const int MaxCharacters = 50000;

        public string ExtractText(string fileName, Stream stream)
        {
            if (stream.Length > MaxFileSizeBytes)
            {
                throw new InvalidOperationException("File size exceeds the 5 MB limit.");
            }

            var extension = Path.GetExtension(fileName).ToLowerInvariant();
            string text = string.Empty;

            if (extension == ".pdf")
            {
                text = ExtractTextFromPdf(stream);
            }
            else if (extension == ".docx")
            {
                text = ExtractTextFromDocx(stream);
            }
            else
            {
                throw new InvalidOperationException("Unsupported file type. Only PDF and DOCX files are allowed.");
            }

            // Clean unwanted text patterns
            text = CleanExtractedText(text);

            if (text.Length > MaxCharacters)
            {
                text = text.Substring(0, MaxCharacters);
            }

            return text;
        }

        private string ExtractTextFromPdf(Stream stream)
        {
            try
            {
                using (var pdfDocument = PdfDocument.Open(stream))
                {
                    var pagesText = pdfDocument.GetPages().Select(p => p.Text).ToList();
                    var combinedText = string.Join("\n", pagesText);
                    if (string.IsNullOrWhiteSpace(combinedText))
                    {
                        throw new InvalidOperationException("This PDF appears to be scanned or image-only. OCR is required to extract text.");
                    }
                    return combinedText;
                }
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to extract text from PDF file. It might be corrupted or image-only.", ex);
            }
        }

        private string ExtractTextFromDocx(Stream stream)
        {
            try
            {
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Read, true))
                {
                    var entry = archive.GetEntry("word/document.xml");
                    if (entry == null) return string.Empty;
                    using (var entryStream = entry.Open())
                    {
                        var doc = XDocument.Load(entryStream);
                        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                        var paragraphs = doc.Descendants(w + "p");
                        var pTexts = paragraphs.Select(p => string.Concat(p.Descendants(w + "t").Select(t => t.Value))).Where(txt => !string.IsNullOrEmpty(txt));
                        return string.Join("\n", pTexts);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("Failed to extract text from Word document.", ex);
            }
        }

        private string CleanExtractedText(string text)
        {
            // Remove common header/footer patterns
            var patterns = new[]
            {
                @"QB:.*?(\n|$)",
                @"Teacher:.*?(\n|$)",
                @"College:.*?(\n|$)",
                @"Mid Term.*?(\n|$)",
                @"Question Bank.*?(\n|$)",
                @"Page \d+.*?(\n|$)"
            };

            foreach (var pattern in patterns)
            {
                text = Regex.Replace(text, pattern, "", RegexOptions.IgnoreCase);
            }

            // Remove excessive whitespace and empty lines
            text = Regex.Replace(text, @"\n\s*\n\s*\n", "\n\n");
            text = text.Trim();

            return text;
        }
    }
}
