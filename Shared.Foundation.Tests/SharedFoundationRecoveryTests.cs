using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shared.Foundation.Application.Interfaces.Caching;
using Shared.Foundation.Infrastructure.Caching.Options;
using Shared.Foundation.Infrastructure.Caching.Services;
using Shared.Foundation.Infrastructure.Idempotency;
using Shared.Foundation.Infrastructure.Security.Options;
using Shared.Foundation.Infrastructure.Security.Services;
using StackExchange.Redis;

namespace Shared.Foundation.Tests;

public sealed class SharedFoundationRecoveryTests
{
    [Test]
    public async Task GetOrCreate_MissingIntegerStoresFactoryResult()
    {
        RedisValue stored = RedisValue.Null;
        var service = CreateCacheService(CreateProxy<IDatabase>((method, args) =>
        {
            if (method.Name == nameof(IDatabase.StringGetAsync)) return Task.FromResult(stored);
            if (method.Name != nameof(IDatabase.StringSetAsync)) throw new NotSupportedException(method.Name);
            stored = (RedisValue)args![1]!;
            return Task.FromResult(true);
        }));

        await Assert.That(await service.GetOrCreateAsync("key", () => Task.FromResult(42))).IsEqualTo(42);
        await Assert.That(stored.ToString()).IsEqualTo("42");
    }

    [Test]
    public async Task GetOrCreate_CachedDefaultsDoNotInvokeFactory()
    {
        var service = CreateCacheService(CreateProxy<IDatabase>((method, args) => method.Name == nameof(IDatabase.StringGetAsync)
            ? Task.FromResult<RedisValue>(args![0]!.ToString() == "count" ? "0" : "false")
            : throw new NotSupportedException(method.Name)));

        await Assert.That(await service.GetOrCreateAsync<int>("count", () => throw new InvalidOperationException())).IsEqualTo(0);
        await Assert.That(await service.GetOrCreateAsync<bool>("flag", () => throw new InvalidOperationException())).IsFalse();
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RemoveByPattern_DeletesBoundedBatchesUntilCancelled(bool cancelAfterFirst)
    {
        using var cancellation = new CancellationTokenSource();
        var keys = Enumerable.Range(0, 257).Select(index => (RedisKey)$"item:{index}").ToArray();
        List<RedisKey[]> batches = [];
        var database = CreateProxy<IDatabase>((method, args) =>
        {
            if (method.Name != nameof(IDatabase.KeyDeleteAsync)) throw new NotSupportedException(method.Name);
            var batch = (RedisKey[])args![0]!;
            batches.Add(batch);
            if (cancelAfterFirst) cancellation.Cancel();
            return Task.FromResult((long)batch.Length);
        });
        var server = CreateProxy<IServer>((method, _) => method.Name == nameof(IServer.KeysAsync)
            ? keys.ToAsyncEnumerable() : throw new NotSupportedException(method.Name));
        var connection = CreateProxy<IConnectionMultiplexer>((method, _) => method.Name switch
        {
            nameof(IConnectionMultiplexer.GetDatabase) => database,
            nameof(IConnectionMultiplexer.GetEndPoints) => new System.Net.EndPoint[] { new System.Net.DnsEndPoint("localhost", 6379) },
            nameof(IConnectionMultiplexer.GetServer) => server,
            _ => throw new NotSupportedException(method.Name)
        });
        using var service = new RedisCacheService(connection, new TestKeyBuilder(), Options.Create(new RedisOptions { AllowAdmin = true }), NullLogger<RedisCacheService>.Instance);

        Task Remove() => service.RemoveByPatternAsync("item:*", cancellation.Token);
        if (cancelAfterFirst) await Assert.ThrowsAsync<OperationCanceledException>(Remove);
        else await Remove();

        await Assert.That(batches.Count).IsEqualTo(cancelAfterFirst ? 1 : 2);
        await Assert.That(batches[0].Length).IsEqualTo(256);
        await Assert.That(batches.SelectMany(batch => batch).SequenceEqual(keys.Take(cancelAfterFirst ? 256 : 257))).IsTrue();
    }

    [Test]
    [Arguments("GetAsync")]
    [Arguments("ExistsAsync")]
    [Arguments("RefreshAsync")]
    public async Task CacheRead_UnexpectedFailuresPropagate(string operation)
    {
        var exception = new InvalidOperationException("unexpected cache failure");
        var service = CreateCacheService(CreateFailingDatabase(exception));
        Exception? thrown = null;

        try
        {
            await InvokeCacheOperationAsync(service, operation);
        }
        catch (Exception caught)
        {
            thrown = caught;
        }

        await Assert.That(ReferenceEquals(thrown, exception)).IsTrue();
    }

    [Test]
    [Arguments("GetAsync")]
    [Arguments("ExistsAsync")]
    [Arguments("RefreshAsync")]
    public async Task CacheRead_ExpectedRedisFailuresRetainRecovery(string operation)
    {
        var service = CreateCacheService(CreateFailingDatabase(new RedisException("cache unavailable")));

        var result = await InvokeCacheOperationAsync(service, operation);

        if (operation == "GetAsync")
        {
            await Assert.That(result).IsNull();
        }
        else
        {
            await Assert.That((bool)result!).IsFalse();
        }
    }

    [Test]
    public async Task CacheRead_InvalidCachedJsonRetainsRecovery()
    {
        var database = CreateProxy<IDatabase>((method, _) => method.Name == nameof(IDatabase.StringGetAsync)
            ? Task.FromResult<RedisValue>("{invalid")
            : throw new NotSupportedException(method.Name));
        var service = CreateCacheService(database);

        await Assert.That(await service.GetAsync<string>("key")).IsNull();
    }

    [Test]
    public async Task RedisIdempotency_CleanupFailuresDoNotReplaceOriginalFailure()
    {
        var operationException = new InvalidOperationException("handler failure");
        var responseCleanupException = new RedisException("response cleanup failure");
        var lockCleanupException = new RedisException("lock cleanup failure");
        var lockCleanupCount = 0;
        var database = CreateProxy<IDatabase>((method, _) =>
        {
            switch (method.Name)
            {
                case nameof(IDatabase.StringGetAsync):
                    return Task.FromResult(RedisValue.Null);
                case nameof(IDatabase.StringSetAsync):
                    return Task.FromResult(true);
                case nameof(IDatabase.KeyDeleteAsync):
                    return Task.FromException<bool>(responseCleanupException);
                case nameof(IDatabase.ScriptEvaluateAsync):
                    lockCleanupCount++;
                    return Task.FromException<RedisResult>(lockCleanupException);
                default:
                    throw new NotSupportedException(method.Name);
            }
        });
        var store = new RedisIdempotencyStore(CreateMultiplexer(database), new TestKeyBuilder(), Options.Create(new RedisOptions()));
        Exception? thrown = null;

        try
        {
            await store.GetOrAddAsync("key", _ => Task.FromException<int>(operationException), expiration: null);
        }
        catch (Exception caught)
        {
            thrown = caught;
        }

        await Assert.That(ReferenceEquals(thrown, operationException)).IsTrue();
        await Assert.That(ReferenceEquals(thrown!.Data["Shared.Foundation.IdempotencyResponseCleanupFailure"], responseCleanupException)).IsTrue();
        await Assert.That(ReferenceEquals(thrown.Data["Shared.Foundation.IdempotencyLockCleanupFailure"], lockCleanupException)).IsTrue();
        await Assert.That(lockCleanupCount).IsEqualTo(1);
    }

    [Test]
    public async Task RedisIdempotency_CleanupFailureAfterSuccessPropagates()
    {
        var exception = new RedisException("lock cleanup failure");
        var database = CreateProxy<IDatabase>((method, _) => method.Name switch
        {
            nameof(IDatabase.StringGetAsync) => Task.FromResult(RedisValue.Null),
            nameof(IDatabase.StringSetAsync) => Task.FromResult(true),
            nameof(IDatabase.ScriptEvaluateAsync) => Task.FromException<RedisResult>(exception),
            _ => throw new NotSupportedException(method.Name)
        });
        var store = new RedisIdempotencyStore(CreateMultiplexer(database), new TestKeyBuilder(), Options.Create(new RedisOptions()));
        Exception? thrown = null;

        try
        {
            await store.GetOrAddAsync("key", _ => Task.FromResult(1), expiration: null);
        }
        catch (Exception caught)
        {
            thrown = caught;
        }

        await Assert.That(ReferenceEquals(thrown, exception)).IsTrue();
    }

    [Test]
    public async Task Jwt_InvalidTokensRetainAuthenticationRecovery()
    {
        var service = new JwtTokenService(Options.Create(new JwtOptions
        {
            SecretKey = new string('x', 64),
            Issuer = "test-issuer",
            Audience = "test-audience"
        }));

        await Assert.That(service.ValidateToken("invalid-token")).IsNull();
        await Assert.That(service.IsTokenExpired("invalid-token")).IsTrue();
        await Assert.That(service.ValidateToken(service.GenerateToken("1", "test-user"))).IsNotNull();
    }

    private static IDatabase CreateFailingDatabase(Exception exception) =>
        CreateProxy<IDatabase>((method, _) => method.Name switch
        {
            nameof(IDatabase.StringGetAsync) => Task.FromException<RedisValue>(exception),
            nameof(IDatabase.KeyExistsAsync) or nameof(IDatabase.KeyExpireAsync) => Task.FromException<bool>(exception),
            _ => throw new NotSupportedException(method.Name)
        });

    private static RedisCacheService CreateCacheService(IDatabase database) =>
        new(CreateMultiplexer(database), new TestKeyBuilder(), Options.Create(new RedisOptions()), NullLogger<RedisCacheService>.Instance);

    private static IConnectionMultiplexer CreateMultiplexer(IDatabase database) =>
        CreateProxy<IConnectionMultiplexer>((method, _) => method.Name == nameof(IConnectionMultiplexer.GetDatabase)
            ? database
            : throw new NotSupportedException(method.Name));

    private static async Task<object?> InvokeCacheOperationAsync(RedisCacheService service, string operation) =>
        operation switch
        {
            "GetAsync" => await service.GetAsync<string>("key"),
            "ExistsAsync" => await service.ExistsAsync("key"),
            "RefreshAsync" => await service.RefreshAsync("key", TimeSpan.FromMinutes(1)),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };

    private static T CreateProxy<T>(Func<MethodInfo, object?[]?, object?> handler) where T : class
    {
        var proxy = DispatchProxy.Create<T, TestProxy>();
        ((TestProxy)(object)proxy).Handler = handler;
        return proxy;
    }

    public class TestProxy : DispatchProxy
    {
        public Func<MethodInfo, object?[]?, object?> Handler { get; set; } = null!;

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => Handler(targetMethod!, args);
    }

    private sealed class TestKeyBuilder : ICacheKeyBuilder
    {
        public string BuildKey(string key) => key;
        public string BuildKey(params string[] segments) => string.Join(":", segments);
        public string BuildPattern(string pattern) => pattern;
    }
}
