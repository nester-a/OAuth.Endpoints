using System.Text.Encodings.Web;
using System.Text.Unicode;

namespace OAuth.Endpoints.Http;

internal static class HtmlEncoding
{
    public static readonly HtmlEncoder Encoder = HtmlEncoder.Create(UnicodeRanges.All);
}
