using System.Text;

namespace Dms.Core.Data;

/// <summary>Builds a tiny, valid one-page PDF for demo data and tests. Plain ASCII text only.</summary>
public static class SamplePdf
{
    public static byte[] Create(params string[] lines)
    {
        var text = new StringBuilder("BT /F1 16 Tf 60 770 Td 24 TL");
        foreach (var line in lines)
        {
            var escaped = line.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
            text.Append($" ({escaped}) Tj T*");
        }
        text.Append(" ET");

        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {text.Length} >>\nstream\n{text}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"
        ];

        var pdf = new StringBuilder("%PDF-1.4\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(pdf.Length);
            pdf.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }

        // The cross-reference table tells a PDF reader at which byte each object starts.
        var tableStart = pdf.Length;
        pdf.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets)
        {
            pdf.Append($"{offset:D10} 00000 n \n");
        }
        pdf.Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{tableStart}\n%%EOF\n");

        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
}
