using System;
using System.Collections.Generic;
using System.Linq;
 
using System.Windows.Forms;

namespace FixMissingMSI
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize(); // New API for .NET Core WinForms
            Application.Run(new Form1());
        }
    }
}
