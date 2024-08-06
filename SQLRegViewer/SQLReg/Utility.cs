using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SQLReg;

public static class Utility
{
	public static string ReverseStringDirect(string s)
	{
		var array = new char[s.Length];
		var forward = 0;
		for (var i = s.Length - 1; i >= 0; i--) array[forward++] = s[i];
		return new string(array);
	}

	/// <summary>
	///     swap string characters between odd and even chars
	///     say, "1234"==>"2143"
	/// </summary>
	/// <param name="source"></param>
	/// <param name="stringToSwap"></param>
	/// <returns></returns>
	public static string SwapOddEven(string stringToSwap)
	{
		var array = stringToSwap.ToCharArray();

		// even size strings iterate the whole array
		// odd size strings stop one short 
		var offset = stringToSwap.Length % 2;
		for (var i = 0; i < array.Length - offset; i += 2) (array[i], array[i + 1]) = (array[i + 1], array[i]);

		return new string(array);
	}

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
	/// </summary>
	/// <param name="GUID"></param>
	/// <param name="guid"></param>
	/// <param name="debug"></param>
	/// <returns></returns>
	public static string ConvertGuid2CompressedRegistryStyle(string guid, bool debug = false)
	{
		if (guid.Contains("{") && guid.Contains("}"))
		{
			if (guid.Length != 38)
			{
				if (debug) Logger.LogError("Guid length!=38 " + guid);
				return null;
			}

			var parts = guid.Replace("{", "").Replace("}", "").Split('-');
			if (parts.Length != 5)
			{
				if (debug) Logger.LogError("Guid doesn't have 4 characters of '-'  " + guid);
				return null;
			}

			//Now i got a valid guid

			var part0 = ReverseStringDirect(parts[0]);
			var part1 = ReverseStringDirect(parts[1]);
			var part2 = ReverseStringDirect(parts[2]);
			var part3 = SwapOddEven(parts[3]);
			var part4 = SwapOddEven(parts[4]);
			return part0 + part1 + part2 + part3 + part4;
		}

		if (debug) Logger.LogError("Guid doesn't have { and } " + guid);
		return null;
	}

	public static string ConvertCompressedCodeToNormal(string ccode)
	{
		if (ccode.Length != 32) return "";
		var sb = new StringBuilder();
		sb.Append("{");

		// {93CEEFF6-AA3D-4E99-84E1-8FFBF72C430D} -> 6FFEEC39D3AA99E4481EF8BF7FC234D0
		//6FFEEC39 D3AA99E4481EF8BF7FC234D0

		//Now i got a valid guid
		var parts = new string[5];

		parts[0] = ccode.Substring(0, 8);
		parts[1] = ccode.Substring(8, 4);
		parts[2] = ccode.Substring(12, 4);
		parts[3] = ccode.Substring(16, 4);
		parts[4] = ccode.Substring(20, 12);

		var part0 = ReverseStringDirect(parts[0]);
		var part1 = ReverseStringDirect(parts[1]);
		var part2 = ReverseStringDirect(parts[2]);
		var part3 = SwapOddEven(parts[3]);
		var part4 = SwapOddEven(parts[4]);


		return part0 + "-" + part1 + "-" + part2 + "-" + part3 + "-" + part4;
	}

	public static string CleanFileName(string filename)
	{
		var builder = new StringBuilder();
		var invalid = Path.GetInvalidFileNameChars();
		foreach (var cur in filename)
			if (!invalid.Contains(cur))
				builder.Append(cur);
			else builder.Append("_");
		return builder.ToString();
	}

	//require .NET 4.5
	/*
	public static List<string> GetFilesFromFolder(string sourceDirectory, string[] fileTypes)
	{
	    List<string> resultFiles = new List<string>();

	    try
	    {
	        //var mdmpFiles = Directory.EnumerateFiles(sourceDirectory, "*.mdmp", SearchOption.AllDirectories);

	        DirectoryInfo di = new DirectoryInfo(sourceDirectory);
	        var i = 0;

	        var directory = new DirectoryInfo(sourceDirectory);
	        //var fileTypes = new[] { "*.mdmp", "*.dmp" };
	        var files = fileTypes.SelectMany(p => directory.EnumerateFiles(p, SearchOption.AllDirectories));

	        //foreach (var dumpfile in di.EnumerateFiles("*.mdmp", SearchOption.AllDirectories))
	        foreach (var f in files)
	        {
	            i++;
	            // if (i > 6) break;
	            resultFiles.Add(f.FullName);


	        }


	    }
	    catch (Exception ex)
	    {
	        Logger.LogError(ex.Message);


	    }


	    return resultFiles;
	}


*/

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