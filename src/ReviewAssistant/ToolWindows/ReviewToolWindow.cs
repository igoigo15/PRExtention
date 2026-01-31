using System;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;

namespace ReviewAssistant.ToolWindows
{
    [Guid("d9b7f9a0-1c2b-4d79-a6f2-abcdef012345")]
    public class ReviewToolWindow : ToolWindowPane
    {
        public ReviewToolWindow() : base(null)
        {
            this.Caption = "PR Review Assistant";
            this.Content = new MainToolWindowControl();
        }
    }
}