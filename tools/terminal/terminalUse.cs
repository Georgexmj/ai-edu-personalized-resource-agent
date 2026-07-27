using Microsoft.PowerShell.Commands;
using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Management.Automation;
using System.Text;

namespace A3.tools.terminal
{
    public class TerminalUse : IDisposable
    {
        private PowerShell _powershell;
        public PowerShell powerShell { get { return _powershell; } }

        public TerminalUse(List<string>? startCommand = null)
        {
            _powershell = PowerShell.Create();
            if (startCommand != null)
            {
                foreach(var str in startCommand)
                {
                    _powershell.AddScript(str);
                }
            }
        }

        public void addCommand(List<string> command)
        {
            foreach(var str in command)
            {
               _powershell.AddScript(str);
            }
        }

        public string Invoke()
        {
            var results = _powershell.Invoke();
            var stdout = string.Join("\n", results.Select(r => r.ToString()));
            if (_powershell.HadErrors)
            {
                var errors = _powershell.Streams.Error.ReadAll();
                string errorMsg = string.Join("\n", errors.Select(e => e.ToString()));
                return $"FAILED: {errorMsg}\nOutput: {stdout}";
            }
            return stdout;
        }

        public void Dispose()
        {
            _powershell?.Dispose();
        }
    }
}
