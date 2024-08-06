using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace FixMissingMSI;

public static class Output
{
	/// <summary>
	///     output list to readable text file
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <param name="collection"></param>
	/// <returns></returns>
	public static string FormatListTxt<T>(IEnumerable<T> collection) where T : class
	{
		Logger.LogMsg("FormatListTXT start.");
		var enumerable = collection as T[] ?? collection.ToArray();
		if (!enumerable.Any())
			//return empty table
			return "";

		var columnMaxWidths = GetColumnMaxWidth(enumerable);

		//get the names of fields
		var result = new StringBuilder();
		var resultForEasyReading = new StringBuilder();


		// FieldInfo[] fieldNames = typeof(T).GetFields();// collection.First<T>().GetType().GetFields();
		var fieldNames = GetAllFields(typeof(T)).ToArray();

		//foreach (FieldInfo f in fieldNames)
		for (var i = 0; i < fieldNames.Length; i++)
		{
			var f = fieldNames[i];
			if (f.Name.StartsWith("_")) continue;

			var fname = f.Name.Replace("<", "").Replace(">k__BackingField", "");
			//add some interesting padding so it look good during debugging. every column should at least x charaters, otherwise padding with space
			var len = fname.Length;


			var columnlen = columnMaxWidths[i];
			var paddingSpace = "";
			if (len < columnlen) paddingSpace = new string(' ', columnlen - len);
			//if name length is greather than that, need to adjus the list so that the row can match with column width
			else columnMaxWidths[i] = len; //two quotes,one comma,and one space

			if (i < fieldNames.Length - 1)
				resultForEasyReading.Append("" + fname + ",  " + paddingSpace);
			else resultForEasyReading.Append("" + fname + "  " + paddingSpace);
		}

		result.Append(resultForEasyReading.ToString());
		result.Append("\n");

		foreach (var element in enumerable)
		{
			var rowStr = new StringBuilder();

			var fields = fieldNames; // element.GetType().GetFields();


			for (var i = 0; i < fields.Length; i++)
				//foreach (var f in fields)
			{
				var f = fields[i];
				if (f.Name.StartsWith("_")) continue;

				var columDataStr = "";
				try
				{
					try
					{
						if (f.FieldType == typeof(DateTime))
						{
							var t = (DateTime)f.GetValue(element);
							columDataStr = t.ToString("yyyy-MM-dd HH:mm:ss.fff");
						}
						else
						{
							var val = f.GetValue(element);
							if (val != null) columDataStr = f.GetValue(element).ToString();
						}
					}
					catch (Exception)
					{
						columDataStr = "";
					}

					// Console.Write(f.Name + ":" + f.GetValue(element) + " ");
				}
				catch (Exception ex)
				{
					columDataStr = "";
					Logger.LogMsg("OutputProcessor:Process:" + ex.Message);
				}

				//don't replace " with '
				//columDataStr = columDataStr.Replace("\"", "'");

				var len = columDataStr.Length;
				var columnlen = columnMaxWidths[i];
				var paddingSpace = "";
				if (len < columnlen) paddingSpace = new string(' ', columnlen - len);
				if (i < fields.Length - 1) rowStr.Append("" + columDataStr + ",  " + paddingSpace);
				else rowStr.Append("" + columDataStr + "  " + paddingSpace);
			} //for each field


			rowStr.Append("\n");

			result.Append(rowStr);

			//Console.WriteLine("");
		} //foreach 

		result.Append("\n");
		Logger.LogMsg("FormatListTXT end.");
		return result.ToString();
	}

	/// <summary>
	///     output list to csv text file,without padding space
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <param name="collection"></param>
	/// <returns></returns>
	public static string FormatListCsv<T>(IEnumerable<T> collection) where T : class
	{
		Logger.LogMsg("FormatListCSV start.");
		var enumerable = collection as T[] ?? collection.ToArray();
		if (!enumerable.Any())
			//return empty table
			return "";


		//get the names of fields
		var result = new StringBuilder();
		var resultForEasyReading = new StringBuilder();


		// FieldInfo[] fieldNames = typeof(T).GetFields();// collection.First<T>().GetType().GetFields();
		var fieldNames = GetAllFields(typeof(T)).ToArray();

		//foreach (FieldInfo f in fieldNames)
		for (var i = 0; i < fieldNames.Length; i++)
		{
			var f = fieldNames[i];
			if (f.Name.StartsWith("_")) continue;

			var fname = f.Name.Replace("<", "").Replace(">k__BackingField", "");
			//add some interesting padding so it look good during debugging. every column should at least x charaters, otherwise padding with space


			var paddingSpace = "";

			if (i < fieldNames.Length - 1)
				resultForEasyReading.Append("\"" + fname + "\"," + paddingSpace);
			else resultForEasyReading.Append("\"" + fname + "\"" + paddingSpace);
		}

		result.Append(resultForEasyReading.ToString());
		result.Append("\n");

		foreach (var element in enumerable)
		{
			var rowStr = new StringBuilder();

			var fields = fieldNames; // element.GetType().GetFields();


			for (var i = 0; i < fields.Length; i++)
				//foreach (var f in fields)
			{
				var f = fields[i];
				if (f.Name.StartsWith("_")) continue;

				var columDataStr = "";
				try
				{
					try
					{
						if (f.FieldType == typeof(DateTime))
						{
							var t = (DateTime)f.GetValue(element);
							columDataStr = t.ToString("yyyy-MM-dd HH:mm:ss.fff");
						}
						else
						{
							var val = f.GetValue(element);
							if (val != null) columDataStr = f.GetValue(element).ToString();
						}
					}
					catch (Exception)
					{
						columDataStr = "";
					}
				}
				catch (Exception ex)
				{
					columDataStr = "";
					Logger.LogMsg("OutputProcessor:Process:" + ex.Message);
				}

				//replace " with '
				columDataStr = columDataStr.Replace("\"", "'");
				var paddingSpace = "";
				if (i < fields.Length - 1) rowStr.Append("\"" + columDataStr + "\"," + paddingSpace);
				else rowStr.Append("\"" + columDataStr + "\"" + paddingSpace);
			} //for each field


			rowStr.Append("\n");

			result.Append(rowStr);

			//Console.WriteLine("");
		} //foreach 

		result.Append("\n");
		Logger.LogMsg("FormatListCSV end.");
		return result.ToString();
	}

	public static IEnumerable<FieldInfo> GetAllFields(Type t)
	{
		if (t == null)
			return Enumerable.Empty<FieldInfo>();

		var flags = BindingFlags.Public | BindingFlags.NonPublic |
		            BindingFlags.Static | BindingFlags.Instance |
		            BindingFlags.DeclaredOnly;
		return t.GetFields(flags).Concat(GetAllFields(t.BaseType));
	}

	/// <summary>
	///     caculate column max width, so that the JSON output file is more reabable
	/// </summary>
	/// <typeparam name="T"></typeparam>
	/// <param name="collection"></param>
	/// <returns></returns>
	public static List<int> GetColumnMaxWidth<T>(IEnumerable<T> collection) where T : class
	{
		Logger.LogMsg("GetColumnMaxWidth start.");

		//the caller knows the collection is not empty. 
		var fields = GetAllFields(typeof(T)).ToArray();

		var colNums = fields.Length; // ele.GetType().GetFields().Length;


		var columnMaxWidths = new List<int>(new int[colNums]);

		foreach (var element in collection)
			//FieldInfo[] fields = element.GetType().GetFields();
			for (var i = 0; i < fields.Length; i++)
				try
				{
					var len = 0;
					if (fields[i].FieldType == typeof(DateTime))
					{
						len = 23; //ToString("yyyy-MM-dd HH:mm:ss.fff");
					}
					else
					{
						var val = fields[i].GetValue(element);
						if (val != null) len = fields[i].GetValue(element).ToString().Length;
					}

					//max width, but not longer than 100 chars
					columnMaxWidths[i] = Math.Min(2000, Math.Max(columnMaxWidths[i], len));
				}
				catch (Exception)
				{
					//eat the exception. column width is not critcal thing
				}

		Logger.LogMsg("GetColumnMaxWidth end.");
		return columnMaxWidths;
	}
}