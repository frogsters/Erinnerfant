using UIKit;

namespace Erinnerfant;

/// <summary>Native entry point.</summary>
public static class Program
{
    /// <summary>Starts the UIKit application with <see cref="AppDelegate"/>.</summary>
    public static void Main(string[] args) => UIApplication.Main(args, null, typeof(AppDelegate));
}
