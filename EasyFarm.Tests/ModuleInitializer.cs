using System.Runtime.CompilerServices;
using EasyFarm.Classes;

namespace EasyFarm.Tests
{
    internal static class ModuleInitializer
    {
        /// <summary>
        /// Disable all pauses so tests will run faster.
        /// </summary>
        [ModuleInitializer]
        internal static void Initialize()
        {
            TimeWaiter.IsEnabled = false;
        }
    }
}
