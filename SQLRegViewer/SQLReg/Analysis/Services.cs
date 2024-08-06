using System.Collections.Generic;

namespace SQLReg.Analysis;

public static class Services
{
	/*
	    @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\MSSQLFDLauncher",
	    @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\MSSQLSERVER",
	    @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\MSSQLServerOLAPService",
	    @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SQLBrowser",
	    @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SQLSERVERAGENT",
	    @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SQLWriter",
	    @"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\SQLTELEMETRY"

	      if (key.StartsWith("MSSQLServerADHelper")
	            || key.StartsWith("RsFx")
	            || key.StartsWith("DTSPipeline")
	            || key.StartsWith("MsDtsServer")

	    */
	public static string[] KnownServices =
	{
		"MSSQLSERVER", "MSSQL$", "MSSQLSERVERADHelper", "SQLSERVERAGENT",
		"SQLAgent$", "MSSQLServerOLAPService", "MSOLAP$",
		"SQLBrowser", "MSSQLFDLauncher", "MsDtsServer", "ReportServer",
		"SQLWriter", "RsFx", "DTSPipeline",
		"MSSQLLaunchpad", "SSASTELEMETRY", "SQLTELEMETRY",
		"SQL Server Distributed Replay Client",
		"SQL Server Distributed Replay Controller",
		"SSISTELEMETRY",
		"SSISScaleOutMaster",
		"SSISScaleOutWorker"
	};

	public static List<string> ServiceCleanupScript = new();
	public static List<string> ServiceRestoreScript = new();

	public static void Add()
	{
		/****************************************************************************************************/
		//HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services
		/****************************************************************************************************/

		Controller.UpdateProgress("Add Services key...", true);
		ServiceCleanupScript.Clear();
		ServiceRestoreScript.Clear();
		ServiceCleanupScript.Add("\n\r");
		ServiceRestoreScript.Add("\n\r");
		ServiceCleanupScript.Add("REM Known SQL Server related Services.");
		ServiceRestoreScript.Add("REM Known SQL Server related Services.");

		var knownKeys = new List<string>
		{
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\DatabaseMail",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\MSDMine",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\MSSQLSERVER",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\MSSQLServerOLAPService",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLBrowser",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLCTR",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLDumper",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLSERVERAGENT",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLVDI",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLWEP",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLWriter",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLBackupToUrl",
			@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\VSS\Diag\SqlServerWriter"
		};
		var cnt = 0;
		foreach (var key in knownKeys)
			if (RegHelper.IsKeyExist(key))
				if (!Controller.SqlRegKeys.ContainsKey(key))
				{
					cnt++;
					Controller.SqlRegKeys.Add(key,
						new Reason(SourceType.Service, key, "Known SQL related service", true));
				}


		//
		//"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Security\MSSQLSERVER$AUDIT",
		//"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Security\MSSQL$SQL2014$AUDIT",

		var rk = new RegKey(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Security", "");
		foreach (var key in rk.SubKeys)
		{
			var sub = rk.Path + "\\" + key;
			if (key.StartsWith("MSSQL") && key.EndsWith("$AUDIT"))
				if (!Controller.SqlRegKeys.ContainsKey(sub))
				{
					cnt++;
					Controller.SqlRegKeys.Add(sub,
						new Reason(SourceType.Service, sub, "Known SQL related service", true));
				}
		}

		//"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLISPackage100",
		//"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application\SQLISService100",
		rk = new RegKey(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\Application", "");
		foreach (var key in rk.SubKeys)
			if (key.StartsWith("SQLISPackage")
			    || key.EndsWith("SQLISService")
			    || key.EndsWith("SQLNCLI")
			    || key.EndsWith("MSSQLServerADHelper")
			   )

				if (!Controller.SqlRegKeys.ContainsKey(rk.Path + "\\" + key))
				{
					cnt++;
					Controller.SqlRegKeys.Add(rk.Path + "\\" + key,
						new Reason(SourceType.Service, rk.Path + "\\" + key, "Known SQL related service", true));
				}

		rk = new RegKey(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services\EventLog\System", "");
		foreach (var key in rk.SubKeys)
			if (key.StartsWith("RsFx"))
				if (!Controller.SqlRegKeys.ContainsKey(rk.Path + "\\" + key))
				{
					cnt++;
					Controller.SqlRegKeys.Add(rk.Path + "\\" + key,
						new Reason(SourceType.Service, rk.Path + "\\" + key, "Known SQL related serivce", true));
				}


		rk = new RegKey(@"HKEY_LOCAL_MACHINE\SYSTEM\CurrentControlSet\Services", "");
		var protectKeys = new List<string>
		{
			/* "sqlwriter" */
		};
		foreach (var key in rk.SubKeys)
		foreach (var service in KnownServices)
			if (key.StartsWith(service))
			{
				var path = rk.Path + "\\" + key;

				if (!Controller.SqlRegKeys.ContainsKey(path))
				{
					cnt++;
					Controller.SqlRegKeys.Add(path,
						new Reason(SourceType.Service, path, "Known SQL related serivce", true));
					if (!protectKeys.Contains(key))
					{
						ServiceCleanupScript.Add("");
						ServiceRestoreScript.Add("");

						var filename = Utility.CleanFileName(path) + ".hiv";
						var save = "REG SAVE " + "\"" + path + "\" \"" + filename + "\" /y /reg:64";
						var del = "REG DELETE " + "\"" + path + "\" /f /reg:64";


						var add = "REG ADD " + "\"" + path + "\"  /f ";
						var restore = "REG RESTORE " + "\"" + path + "\" \"" + filename + "\" /f ";


						ServiceCleanupScript.Add("NET STOP \"" + key + "\"");
						ServiceCleanupScript.Add(save);
						ServiceCleanupScript.Add("SC DELETE \"" + key + "\"");
						ServiceCleanupScript.Add(del);

						ServiceRestoreScript.Add(add);
						ServiceRestoreScript.Add(restore);
					}
				}
			}

		Controller.UpdateProgress("Services Add keys:" + cnt, true);
	}
}