using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace RS1_2024_25.API.Services
{
    public interface IRedisCacheService
    {
        Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;
        Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class;
        void SetAsyncFireAndForget<T>(string key, T value, TimeSpan? expiration = null) where T : class;
        Task RemoveAsync(string key, CancellationToken cancellationToken = default);
        Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default);
    }

    public class RedisCacheService : IRedisCacheService
    {
        private readonly IDistributedCache _distributedCache;
        private readonly ILogger<RedisCacheService> _logger;
        private static bool _redisAvailable = true;

        public RedisCacheService(IDistributedCache distributedCache, ILogger<RedisCacheService> logger)
        {
            _distributedCache = distributedCache;
            _logger = logger;
        }

        public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
        {
            // ako Redis nije dostupan, preskace se cache
            if (!_redisAvailable)
            {
                return null;
            }

            try
            {
                // timeout od 500ms za cache reading
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(500); 

                var cachedValue = await _distributedCache.GetStringAsync(key, cts.Token);
                
                if (string.IsNullOrEmpty(cachedValue))
                {
                    _logger.LogDebug($"Cache miss for key: {key}");
                    return null;
                }

                _logger.LogDebug($"Cache hit for key: {key}");
                return JsonSerializer.Deserialize<T>(cachedValue);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning($"Cache read timeout for key: {key}");
                _redisAvailable = false; //  oznaci redis kao nedostupan
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"Error retrieving cache for key: {key}. Redis might be unavailable.");
                _redisAvailable = false; // oznaci redis kao nedostupan
                return null;
            }
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class
        {
            if (!_redisAvailable)
            {
                return; // preskoci ako redis nije dostupan
            }

            try
            {
                // timeout od 1000ms za cache writing
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(1000); 

                var options = new DistributedCacheEntryOptions();

                if (expiration.HasValue)
                {
                    options.AbsoluteExpirationRelativeToNow = expiration.Value;
                }
                else
                {
                    // default expiration: 30 minutes
                    options.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
                }

                var serializedValue = JsonSerializer.Serialize(value);
                await _distributedCache.SetStringAsync(key, serializedValue, options, cts.Token);
                
                _redisAvailable = true;
                _logger.LogDebug($"Cached value for key: {key} with expiration: {expiration?.TotalMinutes ?? 30} minutes");
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning($"Cache write timeout for key: {key}");
                _redisAvailable = false;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"Error setting cache for key: {key}. Redis might be unavailable.");
                _redisAvailable = false;
            }
        }

        // Fire-and-forget metoda koja ne ceka Redis odgovor
        public void SetAsyncFireAndForget<T>(string key, T value, TimeSpan? expiration = null) where T : class
        {
            if (!_redisAvailable)
            {
                return;
            }

            
            _ = Task.Run(async () =>
            {
                try
                {
                    await SetAsync(key, value, expiration);
                }
                catch
                {
                    
                }
            });
        }

        public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            if (!_redisAvailable)
            {
                return;
            }

            try
            {
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(500); // 500ms timeout

                await _distributedCache.RemoveAsync(key, cts.Token);
                _logger.LogDebug($"Removed cache for key: {key}");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, $"Error removing cache for key: {key}");
               
            }
        }

        public async Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default)
        {
            try
            {
                
                _logger.LogWarning($"Pattern-based cache removal requested for: {pattern}. Implement SCAN for production.");
                
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error removing cache by pattern: {pattern}");
            }
        }
    }
}

