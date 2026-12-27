using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using NexaLink.Translation;

internal static class TranslationServiceTests
{
    private static int count;
    private static readonly Guid Account = Guid.NewGuid();
    private const string Original = "synthetic test";
    private sealed class TestProvider : ITranslationProvider
    {
        public int Calls;
        public TranslationRequest Last;
        public Func<TranslationRequest,CancellationToken,Task<string>> Handler;
        public Task<string> TranslateAsync(TranslationRequest request, CancellationToken token)
        {
            Interlocked.Increment(ref Calls);
            Last = request;
            return Handler(request, token);
        }
    }
    private static void Check(bool result, string name)
    {
        if (!result) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name);
        count++;
    }
    private static TranslationPreferences Settings(bool incoming, bool outgoing)
    {
        return new TranslationPreferences(new TranslationProfile(new DirectionPreferences(incoming,"auto","zh-Hans"),
            new DirectionPreferences(outgoing,"zh-Hans","en")));
    }
    private static TranslationService Service(ITranslationProvider provider)
    {
        return new TranslationService(provider,TimeSpan.FromMilliseconds(200));
    }
    private static TranslationResult Run(TranslationService service, TranslationPreferences prefs,
        TranslationDirection direction, string text, CancellationToken cancellation)
    {
        return service.TranslateAsync(prefs,Account,direction,text,cancellation).GetAwaiter().GetResult();
    }
    private static void VerifyFallback(TranslationResult result, TranslationStatus status, string name)
    {
        Check(result.Status == status && result.DisplayText == Original && !result.IsTranslated, name);
    }
    private static int Main()
    {
        var provider = new TestProvider { Handler = (r,t) => Task.FromResult("test-only-result") };
        var service = Service(provider);
        var enabled = Settings(true,true);
        var noToken = CancellationToken.None;
        VerifyFallback(Run(service,Settings(false,false),TranslationDirection.Incoming,Original,noToken), TranslationStatus.Disabled,"disabled preserves original");
        Check(provider.Calls == 0,"disabled skips adapter");
        var empty = Run(service,enabled,TranslationDirection.Incoming," ",noToken);
        Check(empty.Status == TranslationStatus.EmptyInput && provider.Calls == 0,"empty input skips adapter");
        VerifyFallback(Run(Service(null),enabled,TranslationDirection.Incoming,Original,noToken), TranslationStatus.ProviderUnavailable,"absent provider preserves original");
        using(var cancelled = new CancellationTokenSource())
        {
            cancelled.Cancel();
            VerifyFallback(Run(service,enabled,TranslationDirection.Incoming,Original,cancelled.Token), TranslationStatus.Cancelled,"pre-cancelled preserves original");
            Check(provider.Calls == 0,"pre-cancelled skips adapter");
        }
        var incoming = Run(service,enabled,TranslationDirection.Incoming,Original,noToken);
        Check(incoming.Status == TranslationStatus.Translated && incoming.DisplayText == "test-only-result", "adapter result returned");
        Check(provider.Last.SourceLanguage=="auto" && provider.Last.TargetLanguage=="zh-hans" && provider.Last.Direction==TranslationDirection.Incoming,"incoming direction");
        var outgoing = Run(service,enabled,TranslationDirection.Outgoing,Original,noToken);
        Check(outgoing.IsTranslated && provider.Last.SourceLanguage=="zh-hans" && provider.Last.TargetLanguage=="en" && provider.Last.Direction==TranslationDirection.Outgoing,"outgoing direction");
        enabled.SetOverride(Account,Settings(false,true).Global);
        VerifyFallback(Run(service,enabled,TranslationDirection.Incoming,Original,noToken), TranslationStatus.Disabled,"account preference resolved before call");
        enabled.RemoveOverride(Account);
        provider.Handler = (r,t) => { throw new InvalidOperationException("synthetic failure"); };
        VerifyFallback(Run(service,enabled,TranslationDirection.Incoming,Original,noToken), TranslationStatus.Failed,"synchronous failure fallback");
        provider.Handler = (r,t) => Task.FromResult(" ");
        VerifyFallback(Run(service,enabled,TranslationDirection.Incoming,Original,noToken), TranslationStatus.Failed,"empty result fallback");

        // A provider which never completes until explicitly released.
        var pending = new TaskCompletionSource<string>();
        using(var started = new ManualResetEventSlim(false))
        {
            provider.Handler = (r,t) => { started.Set(); return pending.Task; };
            var watch = Stopwatch.StartNew();
            var call = service.TranslateAsync(enabled,Account,TranslationDirection.Incoming,Original,noToken);
            Check(started.Wait(5000),"adapter invoked off caller");
            VerifyFallback(call.GetAwaiter().GetResult(),TranslationStatus.TimedOut,"timeout preserves original");
            Check(watch.Elapsed < TimeSpan.FromSeconds(5),"timeout bounded");
            VerifyFallback(Run(service,enabled,TranslationDirection.Incoming,Original,noToken), TranslationStatus.Busy,"hung provider does not accumulate calls");
            pending.SetException(new InvalidOperationException("synthetic late failure"));
            // Late fault must be observed and the slot released.
            var deadline=Stopwatch.StartNew();
            TranslationResult next;
            provider.Handler = (r,t) => Task.FromResult("test-only-result");
            do {
                next = Run(service,enabled,TranslationDirection.Incoming,Original,noToken);
                if(next.Status==TranslationStatus.Busy) Thread.Sleep(10);
            } while (next.Status==TranslationStatus.Busy && deadline.ElapsedMilliseconds<5000);
            Check(next.IsTranslated,"slot released after late failure");
        }

        using(var source=new CancellationTokenSource())
        using(var started=new ManualResetEventSlim(false))
        {
            provider.Handler = (r,t) => { started.Set(); return Task.Delay(Timeout.Infinite,t).ContinueWith<string>(x => "", t); };
            var longService=new TranslationService(provider,TimeSpan.FromSeconds(10));
            var call=longService.TranslateAsync(enabled,Account,TranslationDirection.Outgoing,Original,source.Token);
            Check(started.Wait(5000),"cancellation test activated");
            source.Cancel();
            VerifyFallback(call.GetAwaiter().GetResult(),TranslationStatus.Cancelled,"midflight cancellation fallback");
        }
        Console.WriteLine("PASS: " + count + " service checks; test provider only, no live translation.");
        return 0;
    }
}
