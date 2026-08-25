using System;
using Microsoft.Xna.Framework;

namespace Brackeys_2026
{
    /// <summary>
    /// The main class.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            using (Game game = new PlatformBrackeys_2026Game())
                game.Run();
        }
    }
}