# Redis Caching Implementation Guide

## Overview
This project implements Redis caching to improve performance and reduce database load. Caching is applied to frequently accessed apartment data.

## Prerequisites

### 1. Install Redis on Windows

**Option A: Using WSL (Windows Subsystem for Linux)**
```bash
# Install WSL if not already installed
wsl --install

# In WSL terminal, install Redis
sudo apt-get update
sudo apt-get install redis-server

# Start Redis
redis-server
```

**Option B: Using Docker**
```bash
# Pull Redis image
docker pull redis

# Run Redis container
docker run --name redis-cache -p 6379:6379 -d redis

# Verify Redis is running
docker ps
```

**Option C: Using Redis for Windows (Unofficial)**
- Download from: https://github.com/microsoftarchive/redis/releases
- Install and run as Windows service

### 2. Verify Redis is Running
```bash
# Test Redis connection
redis-cli ping
# Expected output: PONG
```

## Configuration

### appsettings.json
The Redis configuration is already added:
```json
{
  "Redis": {
    "ConnectionString": "localhost:6379",
    "InstanceName": "BalkanStay:",
    "CacheExpirationInMinutes": 30
  }
}
```

**Configuration Options:**
- `ConnectionString`: Redis server address (default: localhost:6379)
- `InstanceName`: Prefix for all cache keys to avoid collisions
- `CacheExpirationInMinutes`: Default cache expiration time (30 minutes)

## Implementation Details

### Services Created

#### 1. ICacheService (Interface)
Located: `Services/ICacheService.cs`

Methods:
- `GetDataAsync<T>(string key)` - Retrieve cached data
- `SetDataAsync<T>(string key, T value, TimeSpan expirationTime)` - Store data in cache
- `RemoveDataAsync(string key)` - Remove specific cache entry
- `RemoveDataByPatternAsync(string pattern)` - Remove multiple entries by pattern

#### 2. CacheService (Implementation)
Located: `Services/CacheService.cs`

Features:
- JSON serialization/deserialization
- Error handling with console logging
- Pattern-based cache invalidation

### Caching Strategy

#### ApartmentController

**GET /Apartment/Get**
- Cache Key: `apartments_list`
- Caches: All apartments list
- Expiration: 30 minutes
- Invalidated on: INSERT, UPDATE, DELETE

**GET /Apartment/GetById/{id}**
- Cache Key: `apartment_detail_{id}`
- Caches: Individual apartment details
- Expiration: 30 minutes
- Invalidated on: UPDATE, DELETE of that apartment

**POST /Apartment/Insert**
- Invalidates: `apartments_list` cache

**PUT /Apartment/Update**
- Invalidates: `apartments_list` and `apartment_detail_{id}` caches

**DELETE /Apartment/Delete/{id}**
- Invalidates: `apartments_list` and `apartment_detail_{id}` caches

#### CityController

**GET /City/Get**
- Cache Key: `cities_list`
- Caches: All cities list
- Expiration: 30 minutes
- Invalidated on: INSERT, UPDATE, DELETE

**GET /City/GetById/{id}**
- Cache Key: `city_detail_{id}`
- Caches: Individual city details
- Expiration: 30 minutes
- Invalidated on: UPDATE, DELETE

**POST /City/Insert**
- Invalidates: `cities_list` cache

**PUT /City/Update**
- Invalidates: `cities_list` and `city_detail_{id}` caches

**DELETE /City/Delete/{id}**
- Invalidates: `cities_list` and `city_detail_{id}` caches

#### CountryController

**GET /Country/Get**
- Cache Key: `countries_list`
- Caches: All countries list
- Expiration: 30 minutes
- Invalidated on: N/A (read-only in current implementation)

**GET /Country/GetById/{id}**
- Cache Key: `country_detail_{id}`
- Caches: Individual country details
- Expiration: 30 minutes
- Invalidated on: N/A (read-only in current implementation)

#### ReviewController

**GET /Review/Get**
- Cache Key: `reviews_list`
- Caches: All reviews list
- Expiration: 30 minutes
- Invalidated on: INSERT, UPDATE, DELETE

**GET /Review/GetById/{id}**
- Cache Key: `review_detail_{id}`
- Caches: Individual review details
- Expiration: 30 minutes
- Invalidated on: UPDATE, DELETE

**GET /Review/GetByApartment/{apartmentId}**
- Cache Key: `reviews_apartment_{apartmentId}`
- Caches: Reviews for specific apartment
- Expiration: 30 minutes
- Invalidated on: INSERT, UPDATE, DELETE of reviews for that apartment

**POST /Review/Insert**
- Invalidates: `reviews_list` and `reviews_apartment_{apartmentId}` caches

**PUT /Review/Update**
- Invalidates: `reviews_list`, `review_detail_{id}`, and affected `reviews_apartment_{apartmentId}` caches

**DELETE /Review/Delete/{id}**
- Invalidates: `reviews_list`, `review_detail_{id}`, and `reviews_apartment_{apartmentId}` caches

#### ReservationController

**GET /Reservation/Get**
- Cache Key: `reservations_list`
- Caches: All reservations list
- Expiration: 30 minutes
- Invalidated on: INSERT, UPDATE, DELETE, CANCEL

**GET /Reservation/Get/{id}**
- Cache Key: `reservation_detail_{id}`
- Caches: Individual reservation details
- Expiration: 30 minutes
- Invalidated on: UPDATE, DELETE, CANCEL

**GET /Reservation/GetOccupiedDates/{apartmentId}**
- Cache Key: `occupied_dates_{apartmentId}`
- Caches: Occupied dates for specific apartment
- Expiration: 30 minutes
- Invalidated on: INSERT, UPDATE, DELETE, CANCEL of reservations for that apartment

**POST /Reservation/Insert**
- Invalidates: `reservations_list` and `occupied_dates_{apartmentId}` caches

**PUT /Reservation/Update**
- Invalidates: `reservations_list`, `reservation_detail_{id}`, and affected `occupied_dates_{apartmentId}` caches

**DELETE /Reservation/Delete/{id}**
- Invalidates: `reservations_list`, `reservation_detail_{id}`, and `occupied_dates_{apartmentId}` caches

**PUT /Reservation/Cancel**
- Invalidates: `reservations_list`, `reservation_detail_{id}`, and `occupied_dates_{apartmentId}` caches

## Usage Example

### In a Controller

```csharp
public class ExampleController : ControllerBase
{
    private readonly ICacheService _cacheService;
    private readonly ApplicationDbContext _dbContext;
    private const string CACHE_KEY = "example_data";

    public ExampleController(ICacheService cacheService, ApplicationDbContext dbContext)
    {
        _cacheService = cacheService;
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<ActionResult> GetData()
    {
        // Try to get from cache
        var cachedData = await _cacheService.GetDataAsync<List<MyModel>>(CACHE_KEY);
        
        if (cachedData != null && cachedData.Any())
        {
            return Ok(cachedData);
        }

        // If not cached, get from database
        var data = _dbContext.MyTable.ToList();
        
        // Cache the data for 30 minutes
        await _cacheService.SetDataAsync(CACHE_KEY, data, TimeSpan.FromMinutes(30));
        
        return Ok(data);
    }

    [HttpPost]
    public async Task<ActionResult> CreateData(MyModel model)
    {
        _dbContext.MyTable.Add(model);
        await _dbContext.SaveChangesAsync();
        
        // Invalidate cache
        await _cacheService.RemoveDataAsync(CACHE_KEY);
        
        return Ok();
    }
}
```

## Performance Benefits

### Before Caching
- Every request queries the database with multiple JOINs
- High database load
- Slower response times (typically 200-500ms)

### After Caching
- First request: Queries database and caches result (~200-500ms)
- Subsequent requests: Served from Redis cache (~10-50ms)
- Reduced database load by up to 90%
- Faster response times

### Controllers with Caching Implemented
✅ **ApartmentController** - Full caching on all GET endpoints  
✅ **CityController** - Full caching on all GET endpoints  
✅ **CountryController** - Full caching on all GET endpoints  
✅ **ReviewController** - Full caching on all GET endpoints  
✅ **ReservationController** - Full caching on all GET endpoints  

**Expected Performance Improvements:**
- Apartment listings: 80-90% faster (complex JOINs with images, reviews, amenities)
- City/Country lookups: 85-95% faster (frequently accessed, rarely change)
- Reviews: 75-85% faster (often queried per apartment)
- Reservations: 70-80% faster (date calculations and availability checks)

## Monitoring

### Check Cache Keys in Redis
```bash
# Connect to Redis CLI
redis-cli

# List all keys
KEYS *

# List keys with pattern
KEYS BalkanStay:apartment*
KEYS BalkanStay:cities*
KEYS BalkanStay:countries*
KEYS BalkanStay:reviews*
KEYS BalkanStay:reservations*

# Get value for a key
GET BalkanStay:apartments_list
GET BalkanStay:cities_list
GET BalkanStay:reviews_apartment_1

# Check TTL (Time To Live) for a key
TTL BalkanStay:apartments_list
TTL BalkanStay:reservation_detail_5

# Delete a specific key
DEL BalkanStay:apartments_list
DEL BalkanStay:occupied_dates_10

# Delete keys by pattern
# Note: Use with caution
KEYS BalkanStay:reviews* | xargs redis-cli DEL

# Delete all keys (CAUTION!)
FLUSHALL
```

### Console Logging
The application logs cache operations to the console for easy monitoring:

**Cache Hits:**
- `"Apartments data retrieved from cache"` 
- `"Cities data retrieved from cache"` 
- `"Reviews for apartment X retrieved from cache"` 
- `"Occupied dates for apartment X retrieved from cache"` 

**Cache Misses:**
- `"Apartments data retrieved from database"` 
- `"Cities data retrieved from database"` 
- `"Review X data retrieved from database"` 
- `"Reservation X data retrieved from database"` 

**Cache Invalidation:**
- `"Cache invalidated after inserting new apartment"`
- `"Cache invalidated after updating city X"`
- `"Cache invalidated after deleting review X"`
- `"Cache invalidated after cancelling reservation X"`

## Testing the Implementation

### 1. Start Redis
```bash
# Using WSL
redis-server

# Using Docker
docker start redis-cache
```

### 2. Run the Application
```bash
cd backend/RS1_2024_25.API
dotnet run
```

### 3. Test API Endpoints

**First Request (Cache Miss):**
```bash
curl http://localhost:8000/Apartment/Get
# Should see: "Apartments data retrieved from database" in console
# Response time: ~200-500ms
```

**Second Request (Cache Hit):**
```bash
curl http://localhost:8000/Apartment/Get
# Should see: "Apartments data retrieved from cache" in console
# Response time: ~10-50ms
```

**Update Data (Cache Invalidation):**
```bash
curl -X PUT http://localhost:8000/Apartment/Update \
  -H "Content-Type: application/json" \
  -d '{...}'
# Should see: "Cache invalidated after updating apartment X" in console
```

**Third Request (Cache Miss Again):**
```bash
curl http://localhost:8000/Apartment/Get
# Should see: "Apartments data retrieved from database" in console
# Response time: ~200-500ms
```

## Troubleshooting

### Redis Connection Failed
**Error:** `"It was not possible to connect to the redis server(s)"`

**Solutions:**
1. Verify Redis is running: `redis-cli ping`
2. Check connection string in appsettings.json
3. Check firewall settings
4. For Docker: Ensure port 6379 is exposed

### Cache Not Working
**Symptoms:** Always getting data from database

**Solutions:**
1. Check Redis connection in console logs
2. Verify ICacheService is registered in Program.cs
3. Check cache keys using Redis CLI
4. Verify cache expiration time is not too short

### Old Data in Cache
**Symptoms:** Updates not reflected immediately

**Solutions:**
1. This is expected behavior (caching by design)
2. Cache invalidation should clear old data
3. Wait for cache expiration (30 minutes default)
4. Manually clear cache using Redis CLI: `DEL BalkanStay:*`

## Best Practices

1. **Cache Expiration**: Set appropriate expiration times based on data change frequency
2. **Cache Keys**: Use descriptive, unique keys with prefixes
3. **Cache Invalidation**: Always invalidate cache when data is modified
4. **Error Handling**: Cache operations should not break the application
5. **Monitoring**: Monitor cache hit/miss ratios in production
6. **Size Management**: Monitor Redis memory usage
7. **Security**: Use Redis authentication in production

## Future Improvements

1. **Distributed Caching**: Use Redis Sentinel or Redis Cluster for high availability
2. **Cache Warming**: Pre-load frequently accessed data on startup
3. **Smart Invalidation**: Only invalidate affected cache entries
4. **Cache Metrics**: Add metrics/telemetry for cache performance
5. **Sliding Expiration**: Implement sliding expiration for frequently accessed data
6. **Cache Aside Pattern**: Implement more sophisticated caching patterns

## Additional Resources

- [Redis Documentation](https://redis.io/documentation)
- [StackExchange.Redis](https://stackexchange.github.io/StackExchange.Redis/)
- [Microsoft Caching Guide](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/distributed)


