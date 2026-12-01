using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.ViewModels
{
    /// <summary>
    /// Base class of all view models that <see cref="ViewLocator"/> maps to a view.
    /// </summary>
    public abstract class ViewModelBase : ObservableObject
    {
        private Task _lastSequentialOperation = Task.CompletedTask;

        /// <summary>
        /// Runs an operation after all operations started earlier through this method on the same instance have finished.
        /// </summary>
        /// <remarks>
        /// Use it for loads that clear and refill collections, so that two loads cannot interleave and add items twice.
        /// A failed earlier operation does not stop later ones. Its caller receives its exception.
        /// </remarks>
        /// <param name="operation">The operation to run.</param>
        /// <returns>A task that completes when the operation has finished, with its exception if it failed.</returns>
        protected Task RunSequentiallyAsync(Func<Task> operation)
        {
            Task next = RunAfterAsync(_lastSequentialOperation, operation);
            _lastSequentialOperation = next;
            return next;
        }

        private static async Task RunAfterAsync(Task previous, Func<Task> operation)
        {
            await previous.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
            await operation();
        }
    }
}
