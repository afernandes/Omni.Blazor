namespace Omni.Blazor.Tests.Services;

/// <summary>
/// Contrato do <see cref="NotificationService"/> (estado puro, sem IJSRuntime).
/// Cobre Notify/overloads/atalhos, Remove (com OnClose), Clear, o auto-remove
/// por Duration e o disparo de OnChange. Sob Loose mode nao ha JS: assertamos
/// somente o estado observavel (lista Messages, Position) e a contagem de eventos.
/// Duration = 0 evita o Task.Delay agendado, mantendo os testes deterministicos.
/// </summary>
public class NotificationServiceTests : TestContextBase
{
    private static NotificationMessage Msg(double duration = 0, string? summary = "s") =>
        new() { Summary = summary, Duration = duration };

    [Fact]
    public void Notify_adds_message_and_fires_OnChange()
    {
        var svc = new NotificationService();
        var changes = 0;
        svc.OnChange += () => changes++;

        svc.Notify(Msg());

        Assert.Single(svc.Messages);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Notify_overload_builds_message_from_args()
    {
        var svc = new NotificationService();

        svc.Notify(NotificationSeverity.Warning, "Heads up", "detail here", duration: 0);

        var m = Assert.Single(svc.Messages);
        Assert.Equal(NotificationSeverity.Warning, m.Severity);
        Assert.Equal("Heads up", m.Summary);
        Assert.Equal("detail here", m.Detail);
        Assert.Equal(0, m.Duration);
    }

    [Theory]
    [InlineData(NotificationSeverity.Info)]
    [InlineData(NotificationSeverity.Success)]
    [InlineData(NotificationSeverity.Warning)]
    [InlineData(NotificationSeverity.Error)]
    public void Severity_shortcuts_set_expected_severity(NotificationSeverity severity)
    {
        var svc = new NotificationService();

        // duration 0 evita o auto-remove agendado; testamos so a severidade resultante.
        switch (severity)
        {
            case NotificationSeverity.Info: svc.Info("x", duration: 0); break;
            case NotificationSeverity.Success: svc.Success("x", duration: 0); break;
            case NotificationSeverity.Warning: svc.Warning("x", duration: 0); break;
            case NotificationSeverity.Error: svc.Error("x", duration: 0); break;
        }

        var m = Assert.Single(svc.Messages);
        Assert.Equal(severity, m.Severity);
        Assert.Equal("x", m.Summary);
    }

    [Fact]
    public void Remove_present_message_removes_and_invokes_OnClose_and_OnChange()
    {
        var svc = new NotificationService();
        var closed = 0;
        var m = Msg();
        m.OnClose = _ => closed++;
        svc.Notify(m);

        var changes = 0;
        svc.OnChange += () => changes++;

        svc.Remove(m);

        Assert.Empty(svc.Messages);
        Assert.Equal(1, closed);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Remove_unknown_message_is_noop()
    {
        var svc = new NotificationService();
        svc.Notify(Msg());

        var closed = 0;
        var changes = 0;
        var stranger = Msg();
        stranger.OnClose = _ => closed++;
        svc.OnChange += () => changes++;

        svc.Remove(stranger); // nunca foi adicionada -> guarda: no-op

        Assert.Single(svc.Messages);
        Assert.Equal(0, closed);
        Assert.Equal(0, changes);
    }

    [Fact]
    public void Clear_empties_list_and_fires_OnChange()
    {
        var svc = new NotificationService();
        svc.Notify(Msg());
        svc.Notify(Msg());

        var changes = 0;
        svc.OnChange += () => changes++;

        svc.Clear();

        Assert.Empty(svc.Messages);
        Assert.Equal(1, changes);
    }

    [Fact]
    public void Position_defaults_to_TopRight_and_is_settable()
    {
        var svc = new NotificationService();

        Assert.Equal(NotificationPosition.TopRight, svc.Position);

        svc.Position = NotificationPosition.BottomLeft;

        Assert.Equal(NotificationPosition.BottomLeft, svc.Position);
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.MaxValue)]
    public void Notify_UnsupportedDuration_RejectsBeforePublishing(double duration)
    {
        using var service = new NotificationService();
        Assert.Throws<ArgumentOutOfRangeException>(() => service.Notify(new NotificationMessage { Duration = duration }));
        Assert.Empty(service.Messages);
    }

    [Fact]
    public async Task Remove_PersistentThenTimedOccurrence_LeavesTimedOccurrenceScheduled()
    {
        using var service = new NotificationService();
        var shared = new NotificationMessage { Duration = 0 };
        var empty = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        service.OnChange += () => { if (service.Messages.Count == 0) empty.TrySetResult(); };
        service.Notify(shared);
        shared.Duration = 100;
        service.Notify(shared);
        service.Remove(shared);
        await empty.Task.WaitAsync(TimeSpan.FromSeconds(5), Xunit.TestContext.Current.CancellationToken);
        Assert.Empty(service.Messages);
    }

    [Fact]
    public void Notify_preserves_insertion_order()
    {
        var svc = new NotificationService();
        var a = Msg(summary: "a");
        var b = Msg(summary: "b");

        svc.Notify(a);
        svc.Notify(b);

        Assert.Equal(2, svc.Messages.Count);
        Assert.Same(a, svc.Messages[0]);
        Assert.Same(b, svc.Messages[1]);
    }

    [Fact]
    public async Task Notify_with_positive_duration_auto_removes_after_delay()
    {
        using var svc = new NotificationService();
        var m = Msg(duration: 30);

        // The auto-remove fires OnChange when the list empties — await that (bounded),
        // no time-based polling loop (deterministic, not flaky under load).
        var emptied = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        svc.OnChange += () => { if (svc.Messages.Count == 0) emptied.TrySetResult(); };

        svc.Notify(m);
        Assert.Single(svc.Messages);

        await emptied.Task.WaitAsync(
            TimeSpan.FromSeconds(5),
            Xunit.TestContext.Current.CancellationToken);

        Assert.Empty(svc.Messages);
    }

    [Fact]
    public void OnChange_can_reenter_Clear_without_deadlock()
    {
        using var svc = new NotificationService();
        var reentered = 0;
        svc.OnChange += () =>
        {
            if (Interlocked.Exchange(ref reentered, 1) == 0)
            {
                svc.Clear();
            }
        };

        svc.Notify(Msg());

        Assert.Empty(svc.Messages);
    }

    [Fact]
    public async Task Clear_cancels_pending_expiration_without_late_change()
    {
        using var svc = new NotificationService();
        var changes = 0;
        svc.OnChange += () => Interlocked.Increment(ref changes);
        svc.Notify(Msg(duration: 50));

        svc.Clear();
        await Task.Delay(150, Xunit.TestContext.Current.CancellationToken);

        Assert.Equal(2, Volatile.Read(ref changes));
        Assert.Empty(svc.Messages);
    }

    [Fact]
    public void Dispose_clears_state_and_rejects_new_notifications()
    {
        var svc = new NotificationService();
        svc.Notify(Msg(duration: 5_000));

        svc.Dispose();

        Assert.Empty(svc.Messages);
        Assert.Throws<ObjectDisposedException>(() => svc.Notify(Msg()));
    }

    [Fact]
    public void Messages_ConcurrentBurst_PreservesPreviousSnapshotAndAllOccurrences()
    {
        using var service = new NotificationService();
        var shared = new NotificationMessage { Duration = 0 };
        service.Notify(shared);
        var first = service.Messages;
        Parallel.For(0, 200, _ => service.Notify(shared));
        var current = service.Messages;
        Assert.Same(current, service.Messages);
        service.Clear();
        Assert.Single(first);
        Assert.Equal(201, current.Count);
        Assert.All(current, item => Assert.Same(shared, item));
        Assert.Empty(service.Messages);
    }

    [Fact]
    public void Pause_ReusedMessageAndClear_CancelsOnlyTheSelectedDeadline()
    {
        using var service = new NotificationService();
        var message = Msg(60000);
        service.Notify(message);
        service.Notify(message);
        var first = service.Entries[0];
        var second = service.Entries[1];
        var deadline = first.Expiration;
        service.SetPaused(first, true);
        Assert.Null(first.Expiration);
        Assert.True(deadline!.IsCancellationRequested);
        Assert.NotNull(second.Expiration);
        var remaining = first.Remaining;
        service.SetPaused(first, false);
        Assert.NotSame(deadline, first.Expiration);
        Assert.Equal(remaining, first.Remaining);
        service.SetPaused(first, true);
        service.Clear();
        service.SetPaused(first, false);
        Assert.Null(first.Expiration);
        Assert.Empty(service.Messages);
    }

    [Fact]
    public async Task Expire_FailingObserver_StillNotifiesRemainingSubscribers()
    {
        using var service = new NotificationService();
        var delivered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        service.OnChange += () =>
        {
            if (service.Messages.Count == 0) throw new InvalidOperationException("Observer failed");
        };
        service.OnChange += () =>
        {
            if (service.Messages.Count == 0) delivered.TrySetResult();
        };
        service.Notify(Msg(50));
        await delivered.Task.WaitAsync(TimeSpan.FromSeconds(3), Xunit.TestContext.Current.CancellationToken);
        Assert.Empty(service.Messages);
    }

    [Fact]
    public void Remove_ConcurrentPausesAndRepeatedDismissals_DeliversEachCloseOnce()
    {
        using var service = new NotificationService();
        var closed = 0;
        var shared = new NotificationMessage
        {
            Duration = 60000,
            OnClose = _ => Interlocked.Increment(ref closed)
        };
        for (var n = 0; n < 1000; n++) service.Notify(shared);
        var entries = service.Entries;
        Parallel.ForEach(entries.Concat(entries.Reverse()), entry =>
        {
            service.SetPaused(entry, true);
            service.SetPaused(entry, false);
            service.Dismiss(entry);
        });
        Assert.Equal(1000, closed);
        Assert.Empty(service.Messages);
    }
}
