using System.Threading.Tasks;

namespace At.luki0606.ClassPulse.ViewModels
{
    /// <summary>
    /// A page whose data is loaded when it is shown, not in its constructor.
    /// </summary>
    public interface ILoadablePage
    {
        /// <summary>
        /// Loads the page data. A load that starts while another is running waits for it, so loads never overlap.
        /// </summary>
        /// <returns>A task that completes when loading has finished.</returns>
        Task LoadAsync();
    }
}
