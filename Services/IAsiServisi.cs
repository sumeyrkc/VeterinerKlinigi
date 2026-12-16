using VeterinerKlinigi.Dtos;

namespace VeterinerKlinigi.Services;

// Aşı takvimi sorguları (REST API ve MCP aynı servisi kullanır)
public interface IAsiServisi
{
    Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(string sahipId, int evcilHayvanId);
    Task<List<AsiTakvimiDto>> AsiTakvimiAdaGoreAsync(string sahipId, string hayvanAdi);
}
