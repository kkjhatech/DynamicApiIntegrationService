using System;
using System.Threading;

namespace DynamicApiIntegrationService.Integration
{
    public class RetryHandler
    {
        private readonly int _maxRetries;
        private readonly int _delayMs;

        public RetryHandler(int maxRetries = 3, int delayMs = 1000)
        {
            _maxRetries = Math.Max(1, maxRetries);
            _delayMs = Math.Max(0, delayMs);
        }

        public T ExecuteWithRetry<T>(Func<T> operation, string operationName = null)
        {
            int attempt = 0;
            Exception lastException = null;

            while (attempt <= _maxRetries)
            {
                attempt++;
                try
                {
                    return operation();
                }
                catch (Exception ex)
                {
                    lastException = ex;

                    if (attempt > _maxRetries)
                    {
                        break;
                    }

                    var backoffMs = _delayMs * attempt;
                    Thread.Sleep(backoffMs);
                }
            }

            throw new RetryFailedException(
                $"Operation '{operationName ?? "Unknown"}' failed after {_maxRetries} retries.",
                lastException);
        }

        public void ExecuteWithRetry(Action operation, string operationName = null)
        {
            int attempt = 0;
            Exception lastException = null;

            while (attempt <= _maxRetries)
            {
                attempt++;
                try
                {
                    operation();
                    return;
                }
                catch (Exception ex)
                {
                    lastException = ex;

                    if (attempt > _maxRetries)
                    {
                        break;
                    }

                    var backoffMs = _delayMs * attempt;
                    Thread.Sleep(backoffMs);
                }
            }

            throw new RetryFailedException(
                $"Operation '{operationName ?? "Unknown"}' failed after {_maxRetries} retries.",
                lastException);
        }
    }

    public class RetryFailedException : Exception
    {
        public RetryFailedException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
