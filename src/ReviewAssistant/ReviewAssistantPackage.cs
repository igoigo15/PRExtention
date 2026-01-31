using System;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace ReviewAssistant
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [InstalledProductRegistration("ReviewAssistant", "Copilot-based PR line-comment poster", "1.0")]
    [ProvideToolWindow(typeof(ToolWindows.ReviewToolWindow), Style = VsDockStyle.Tabbed, DockedWidth = 800)]
    [Guid(PackageGuidString)]
    public sealed class ReviewAssistantPackage : AsyncPackage
    {
        public const string PackageGuidString = "d0f3a5f7-7c9f-4f4a-b8c6-123456789abc";
    }
}