namespace VetKlinik.Web.Models;

/// <summary>Kullanıcının MCP istemcisine verdiği kişisel erişim anahtarı (yalnızca hash'i saklanır).</summary>
public class McpAnahtar
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string AnahtarHash { get; set; } = "";
    public DateTime Olusturma { get; set; }
}
