namespace SE2Core;

/// <summary>Marks the class whose static <c>Declare()</c> defines the plugin's features.</summary>
[AttributeUsage(AttributeTargets.Class)]
internal sealed class FeatureDeclarationsAttribute : Attribute { }
