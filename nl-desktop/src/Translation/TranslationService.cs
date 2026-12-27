using System;
using System.Threading;
using System.Threading.Tasks;

namespace NexaLink.Translation
{
    public enum TranslationDirection { Incoming, Outgoing }
    public enum TranslationStatus { Translated, Disabled, EmptyInput, ProviderUnavailable, Busy, Cancelled, TimedOut, Failed }

    public sealed class TranslationRequest
    {
        public string Text { get; private set; }
        public string SourceLanguage { get; private set; }
        public string TargetLanguage { get; private set; }
        public TranslationDirection Direction { get; private set; }
        internal TranslationRequest(string text, DirectionPreferences preference, TranslationDirection direction)
        {
            Text = text;
            SourceLanguage = preference.Source;
            TargetLanguage = preference.Target;
            Direction = direction;
        }
    }

    // Implemented by an adapter to the previously accepted provider.
    // No network/provider implementation, credentials, or auto-send here.
    public interface ITranslationProvider
    {
        Task<string> TranslateAsync(TranslationRequest request, CancellationToken cancellation);
    }

    public sealed class TranslationResult
    {
        public TranslationStatus Status { get; private set; }
        public string DisplayText { get; private set; }
        public bool IsTranslated { get { return Status == TranslationStatus.Translated; } }
        internal TranslationResult(TranslationStatus status, string displayText)
        {
            Status = status;
            DisplayText = displayText;
        }
    }

    public sealed class TranslationService
    {
        private readonly ITranslationProvider provider;
        private readonly TimeSpan timeout;
        // Prevent a non-cooperative provider from accumulating unlimited work.
        private readonly SemaphoreSlim slot = new SemaphoreSlim(1, 1);

        public TranslationService(ITranslationProvider provider, TimeSpan timeout)
        {
            if (timeout < TimeSpan.FromMilliseconds(1) || timeout > TimeSpan.FromMinutes(2))
                throw new ArgumentOutOfRangeException("timeout");
            this.provider = provider;
            this.timeout = timeout;
        }

        private static TranslationResult Unchanged(TranslationStatus status, string original)
        {
            return new TranslationResult(status, original);
        }

        public async Task<TranslationResult> TranslateAsync(TranslationPreferences preferences,
            Guid accountId, TranslationDirection direction, string original, CancellationToken cancellation)
        {
            if (preferences == null) throw new ArgumentNullException("preferences");
            if (direction != TranslationDirection.Incoming && direction != TranslationDirection.Outgoing)
                throw new ArgumentOutOfRangeException("direction");
            if (cancellation.IsCancellationRequested) return Unchanged(TranslationStatus.Cancelled, original);
            if (String.IsNullOrWhiteSpace(original)) return Unchanged(TranslationStatus.EmptyInput, original);
            TranslationProfile profile = preferences.Resolve(accountId);
            DirectionPreferences settings = direction == TranslationDirection.Incoming ? profile.Incoming : profile.Outgoing;
            if (!settings.Enabled) return Unchanged(TranslationStatus.Disabled, original);
            if (provider == null) return Unchanged(TranslationStatus.ProviderUnavailable, original);
            if (!slot.Wait(0)) return Unchanged(TranslationStatus.Busy, original);

            var providerCancellation = new CancellationTokenSource();
            TranslationRequest request = new TranslationRequest(original, settings, direction);
            // Invoke even a poorly behaved synchronous provider outside the UI context.
            Task<string> work;
            try
            {
                work = Task.Run(async delegate
                {
                    providerCancellation.Token.ThrowIfCancellationRequested();
                    if (cancellation.IsCancellationRequested) throw new OperationCanceledException();
                    Task<string> result = provider.TranslateAsync(request, providerCancellation.Token);
                    if (result == null) throw new InvalidOperationException("Provider did not supply a task.");
                    return await result.ConfigureAwait(false);
                });
            }
            catch (Exception)
            {
                providerCancellation.Dispose();
                slot.Release();
                return Unchanged(TranslationStatus.Failed, original);
            }

            bool timedOut;
            using (var waitCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
            {
                Task limit = Task.Delay(timeout, waitCancellation.Token);
                Task winner = await Task.WhenAny(work, limit).ConfigureAwait(false);
                timedOut = winner != work;
                // No provider code is attached to this token; only the delay is cancelled.
                waitCancellation.Cancel();
            }

            if (timedOut || cancellation.IsCancellationRequested)
            {
                // Do not allow a provider cancellation callback to block the caller.
                // Keep the slot occupied until BOTH the provider and cancellation complete.
                Task stop = Task.Run(delegate
                {
                    try { providerCancellation.Cancel(); }
                    catch (Exception) { /* Never expose provider exception text. */ }
                });
                Task.WhenAll(new Task[] { work, stop }).ContinueWith(
                    completed =>
                    {
                        var observed = completed.Exception;
                        providerCancellation.Dispose();
                        slot.Release();
                    }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                return Unchanged(cancellation.IsCancellationRequested ? TranslationStatus.Cancelled : TranslationStatus.TimedOut, original);
            }

            try
            {
                string translated = await work.ConfigureAwait(false);
                if (cancellation.IsCancellationRequested) return Unchanged(TranslationStatus.Cancelled, original);
                if (String.IsNullOrWhiteSpace(translated)) return Unchanged(TranslationStatus.Failed, original);
                return new TranslationResult(TranslationStatus.Translated, translated);
            }
            catch (Exception)
            {
                return Unchanged(cancellation.IsCancellationRequested ? TranslationStatus.Cancelled : TranslationStatus.Failed, original);
            }
            finally
            {
                providerCancellation.Dispose();
                slot.Release();
            }
        }
    }
}
