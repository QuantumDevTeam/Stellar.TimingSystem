using Stellar.Kernel.Settings;

namespace Stellar.TimingSystem;

/// <summary>
/// The settings of the module, in the <c>Runtime</c> section of the project:
/// <c>"Stellar.TimingSystem:FrameStep": 0.02</c>.
/// </summary>
/// <remarks>A value that cannot be read is told in <see cref="OptionSet.Problems"/> and left at its fallback.</remarks>
public sealed class TimingSystemSettings
    : OptionSet
{
    /// <summary>
    /// Gets the seconds of a frame of the time source <c>Frame</c>; 1/60 by default.
    /// </summary>
    [Option(OptionKind.Positive, Description = "The seconds of a frame of the time source Frame")]
    public double FrameStep { get; } = 1.0 / 60;
}
