using VeterinerKlinigi.Dtos;

namespace VeterinerKlinigi.Services;

// aşı takvimi (API ve MCP kullanıyor)
public interface IAsiServisi
{
    Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(string sahipId, int evcilHayvanId);
    Task<List<AsiTakvimiDto>> AsiTakvimiAdaGoreAsync(string sahipId, string hayvanAdi);
}
