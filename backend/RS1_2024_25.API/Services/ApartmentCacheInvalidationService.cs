namespace RS1_2024_25.API.Services
{
    public interface IApartmentCacheInvalidationService
    {
        Task InvalidateApartmentAsync(int apartmentId, CancellationToken cancellationToken = default);
    }

    public class ApartmentCacheInvalidationService : IApartmentCacheInvalidationService
    {
        private readonly IRedisCacheService _cacheService;

        public ApartmentCacheInvalidationService(IRedisCacheService cacheService)
        {
            _cacheService = cacheService;
        }

        public async Task InvalidateApartmentAsync(int apartmentId, CancellationToken cancellationToken = default)
        {
            await _cacheService.RemoveAsync($"apartment:{apartmentId}", cancellationToken);
            await _cacheService.RemoveAsync("apartments:all", cancellationToken);
        }
    }
}
