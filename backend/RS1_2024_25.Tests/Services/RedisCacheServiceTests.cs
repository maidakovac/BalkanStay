using FluentAssertions;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Moq;
using RS1_2024_25.API.Services;
using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;

namespace RS1_2024_25.Tests.Services;

public class RedisCacheServiceTests
{
    private readonly Mock<ILogger<RedisCacheService>> _loggerMock;
    private readonly FakeDistributedCache _fakeCache;

    public RedisCacheServiceTests()
    {
        _loggerMock = new Mock<ILogger<RedisCacheService>>();
        _fakeCache = new FakeDistributedCache();
    }

    private RedisCacheService CreateSut()
    {
        return new RedisCacheService(_fakeCache, _loggerMock.Object);
    }

    [Fact]
    public async Task SetAsync_Then_GetAsync_Returns_Stored_Value()
    {
        var sut = CreateSut();
        var key = "test-key";
        var value = new TestCacheItem { Id = 1, Name = "Test" };

        await sut.SetAsync(key, value);
        var result = await sut.GetAsync<TestCacheItem>(key);

        result.Should().NotBeNull();
        result!.Id.Should().Be(1);
        result.Name.Should().Be("Test");
    }

    [Fact]
    public async Task GetAsync_When_Key_Does_Not_Exist_Returns_Null()
    {
        var sut = CreateSut();
        var result = await sut.GetAsync<TestCacheItem>("non-existent-key");
        result.Should().BeNull();
    }

    [Fact]
    public async Task SetAsync_Overwrites_Existing_Key()
    {
        var sut = CreateSut();
        var key = "overwrite-key";
        await sut.SetAsync(key, new TestCacheItem { Id = 1, Name = "First" });
        await sut.SetAsync(key, new TestCacheItem { Id = 2, Name = "Second" });

        var result = await sut.GetAsync<TestCacheItem>(key);

        result.Should().NotBeNull();
        result!.Id.Should().Be(2);
        result.Name.Should().Be("Second");
    }

    private class TestCacheItem
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>
    /// In-memory implementation of IDistributedCache for unit tests.
    /// </summary>
    private class FakeDistributedCache : IDistributedCache
    {
        private readonly ConcurrentDictionary<string, byte[]> _store = new();

        public byte[]? Get(string key) => _store.TryGetValue(key, out var bytes) ? bytes : null;

        public Task<byte[]?> GetAsync(string key, CancellationToken token = default)
        {
            return Task.FromResult(Get(key));
        }

        public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
        {
            _store[key] = value;
        }

        public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
        {
            Set(key, value, options);
            return Task.CompletedTask;
        }

        public void Remove(string key)
        {
            _store.TryRemove(key, out _);
        }

        public Task RemoveAsync(string key, CancellationToken token = default)
        {
            Remove(key);
            return Task.CompletedTask;
        }

        public void Refresh(string key) { }

        public Task RefreshAsync(string key, CancellationToken token = default) => Task.CompletedTask;
    }
}
