using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Shared.Foundation.Application.Behaviors;
using Shared.Foundation.Application.Interfaces.CQRS;
using Shared.Foundation.Infrastructure.Idempotency;

namespace Shared.Foundation.Tests;

public sealed class IdempotencyBehaviorTests
{
    [Test]
    public async Task Handle_CoalescesConcurrentCommandsWithSameKey()
    {
        var behavior = new IdempotencyBehavior<TestCommand, int>(
            new InMemoryIdempotencyStore(),
            NullLogger<IdempotencyBehavior<TestCommand, int>>.Instance);
        var command = new TestCommand("same");
        var executions = 0;
        var releaseHandler = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        RequestHandlerDelegate<int> next = async _ =>
        {
            Interlocked.Increment(ref executions);
            await releaseHandler.Task;
            return 42;
        };

        var requests = Enumerable.Range(0, 5)
            .Select(_ => behavior.Handle(command, next, CancellationToken.None))
            .ToArray();

        releaseHandler.SetResult();
        var responses = await Task.WhenAll(requests);

        await Assert.That(responses).IsEquivalentTo(new[] { 42, 42, 42, 42, 42 });
        await Assert.That(executions).IsEqualTo(1);
    }

    [Test]
    public async Task Handle_TreatsDifferentKeysAsDifferentCommands()
    {
        var behavior = new IdempotencyBehavior<TestCommand, int>(
            new InMemoryIdempotencyStore(),
            NullLogger<IdempotencyBehavior<TestCommand, int>>.Instance);
        var executions = 0;
        RequestHandlerDelegate<int> next = _ => Task.FromResult(Interlocked.Increment(ref executions));

        var first = await behavior.Handle(new TestCommand("one"), next, CancellationToken.None);
        var second = await behavior.Handle(new TestCommand("two"), next, CancellationToken.None);

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(second).IsEqualTo(2);
        await Assert.That(executions).IsEqualTo(2);
    }

    private sealed record TestCommand(string Key) : ICommand<int>, IIdempotentCommand
    {
        public string IdempotencyKey => Key;
    }
}