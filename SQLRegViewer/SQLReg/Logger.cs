using System;
using System.IO;
using System.Reflection;

namespace SQLReg;

public static class Logger
{
	public static string LogFileName = "";
	public static int LogNum;
	public static StreamWriter Logsw;

	public static void SetupLog(string fileName = "")
	{
		var computer = Environment.MachineName;
		var exe = Assembly.GetExecutingAssembly().GetName().Name;
		if (string.IsNullOrEmpty(fileName)) fileName = exe + "_" + computer + "_";

		if (Logsw != null)
		{
			Logsw.Close();
			Logsw = null;
		}

		var path = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
		//string path2 = System.IO.Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().GetName().CodeBase);
		if (!Directory.Exists(Path.Combine(path, "LOG"))) Directory.CreateDirectory(Path.Combine(path, "LOG"));
		path = Path.Combine(path, "LOG");
		var name = fileName + LogNum + DateTime.Now.ToString("_yyyy-MM-dd_HH_mm_ss_") + ".log";

		LogFileName = Path.Combine(path, name);

		Logsw = new StreamWriter(LogFileName, false);

		var ver = Assembly.GetExecutingAssembly().GetName().Version.ToString();
		LogMsg("SQLRegistryViewer Version " + ver);

		LogMsg(LogFileName);

		++LogNum;
	}

	public static void LogMsg(string msg)
	{
		if (Logsw != null)
		{
			Logsw.WriteLine(
				DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + msg);
			Logsw.Flush();
		}
		else
		{
			SetupLog();
			if (Logsw != null)
			{
				Logsw.WriteLine(
					DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + msg);
				Logsw.Flush();
			}
		}
	}

	public static void LogWarning(string msg)
	{
		LogMsg("[WARNING]" + msg);
	}
	/*
	public static void LogError(string msg, [CallerMemberName]string memberName = "", [CallerFilePath]string file = "",
	    [CallerLineNumber]int lineNum = 0)
	{



	    //if (msg.Contains("[ERROR]"))
	    //    Console.ForegroundColor = ConsoleColor.Red;
	    //else if (msg.Contains("[WARNING]")) Console.ForegroundColor = ConsoleColor.Yellow;
	    //else Console.ForegroundColor = ConsoleColor.Gray;

	    string txt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
	        + "[ERROR]["   +Path.GetFileName(file) + ":" + lineNum + ":"+ memberName + "]"
	        +
	        "" + msg;
	    if (logsw != null) { logsw.WriteLine(txt); logsw.Flush(); }
	    else
	    {
	        SetupLog();
	        if (logsw != null)
	        {
	            logsw.WriteLine(txt); logsw.Flush();
	        }

	    }


	}


*/


	public static void LogError(string msg)
	{
		/*
		if (msg.Contains("[ERROR]"))
		    Console.ForegroundColor = ConsoleColor.Red;
		else if (msg.Contains("[WARNING]")) Console.ForegroundColor = ConsoleColor.Yellow;
		else Console.ForegroundColor = ConsoleColor.Gray;
		*/
		var txt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
		          + "[ERROR]" + msg;
		if (Logsw != null)
		{
			Logsw.WriteLine(txt);
			Logsw.Flush();
		}
		else
		{
			SetupLog();
			if (Logsw != null)
			{
				Logsw.WriteLine(txt);
				Logsw.Flush();
			}
		}
	}
}