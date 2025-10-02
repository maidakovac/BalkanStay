using System.Text.Json;
using StackExchange.Redis;

namespace RS1_2024_25.API.Services
{
    public class CacheService : ICacheService
    {
        private readonly IDatabase _cacheDb;
        private readonly IConnectionMultiplexer _redis;

        public CacheService(IConnectionMultiplexer redis)
        {
            _redis = redis;
            _cacheDb = redis.GetDatabase();
        }

        public async Task<T?> GetDataAsync<T>(string key)
        {
            try
            {
                var value = await _cacheDb.StringGetAsync(key);
                
                if (!string.IsNullOrEmpty(value))
                {
                    return JsonSerializer.Deserialize<T>(value!);
                }
                
                return default;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting data from cache: {ex.Message}");
                return default;
            }
        }

        public async Task<bool> SetDataAsync<T>(string key, T value, TimeSpan expirationTime)
        {
            try
            {
                var serializedValue = JsonSerializer.Serialize(value);
                return await _cacheDb.StringSetAsync(key, serializedValue, expirationTime);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error setting data in cache: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> RemoveDataAsync(string key)
        {
            try
            {
                return await _cacheDb.KeyDeleteAsync(key);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error removing data from cache: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> RemoveDataByPatternAsync(string pattern)
        {
            try
            {
                var endpoints = _redis.GetEndPoints();
                var server = _redis.GetServer(endpoints.First());
                
                var keys = server.Keys(pattern: pattern);
                
                foreach (var key in keys)
                {
                    await _cacheDb.KeyDeleteAsync(key);
                }
                
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error removing data by pattern from cache: {ex.Message}");
                return false;
            }
        }
    }
}



