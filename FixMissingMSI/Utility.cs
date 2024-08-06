using System;
using System.Collections.Generic;
using System.IO;

namespace FixMissingMSI;

public static class Utility
{
	/// <summary>
	/// convert normal GUID like product code, UpgradeCode to compressed registry key style
	/// 93 CE EF F6   AA 3D  4E 99   84 E1 8F FB F7 2C 43 0D  <--- Source
	//  6F FE EC 39   D3 AA  99 E4   48 1E F8 BF 7F C2 34 D0  <--- Target
	//  -----------   -----  -----   -----------------------
	//  01 23 45 67   89 01  23 45   67 89 01 23 45 67 89 01
	//  0                1                 2              3

	// examples:
	// {93CEEFF6-AA3D-4E99-84E1-8FFBF72C430D} -> 6FFEEC39D3AA99E4481EF8BF7FC234D0
	// {0E837AF0-4C92-4077-83F0-D022073F17C0} -> 0FA738E029C47704380F0D2270F3710C
	// {4AE61EA4-9F6F-4616-9035-0CF343EA462D} -> 4AE16EA4F6F961640953C03F34AE64D2


	public static List<string> GetFilesFromFolder(string sourceDirectory, string[] fileTypes)
	{
		var resultFiles = new List<string>();

		try
		{
			//var mdmpFiles = Directory.EnumerateFiles(sourceDirectory, "*.mdmp", SearchOption.AllDirectories);


			//var fileTypes = new[] { "*.mdmp", "*.dmp" };
			//this require 4.0
			// var files = fileTypes.SelectMany(p => directory.EnumerateFiles(p, SearchOption.AllDirectories));

			foreach (var fileType in fileTypes)
			{
				var files = Directory.GetFiles(sourceDirectory, fileType, SearchOption.AllDirectories);

				resultFiles.AddRange(files);
			}
		}
		catch (Exception ex)
		{
			Logger.LogError("GetFilesFromFolder:" + ex.Message);
		}


		return resultFiles;
	}
}