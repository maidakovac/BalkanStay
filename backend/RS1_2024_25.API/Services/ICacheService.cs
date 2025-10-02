namespace RS1_2024_25.API.Services
{
    public interface ICacheService
    {
        /// <summary>
        /// Get cached data by key
        /// </summary>
        Task<T?> GetDataAsync<T>(string key);

        /// <summary>
        /// Set data in cache with expiration time
        /// </summary>
        Task<bool> SetDataAsync<T>(string key, T value, TimeSpan expirationTime);

        /// <summary>
        /// Remove cached data by key
        /// </summary>
        Task<bool> RemoveDataAsync(string key);

        /// <summary>
        /// Remove multiple cached data by pattern
        /// </summary>
        Task<bool> RemoveDataByPatternAsync(string pattern);
    }
}



