using System.IO;
using System.Runtime.Serialization;
using System.Xml;
using System.Xml.Serialization;

namespace SQLReg;

public static class OutputProcessor
{
	//https://www.codeproject.com/Articles/483055/XML-Serialization-and-Deserialization-Part


	public static object DeserializeFromXml<T>(string fileName)
	{
		var deserializer = new XmlSerializer(typeof(T));
		TextReader reader = new StreamReader(fileName);
		var obj = deserializer.Deserialize(reader);

		return obj;
	}

	public static string DataContractSerializeToXml<T>(this T value)
	{
		var serializer = new DataContractSerializer(typeof(T));
		using var sw = new StringWriter();
		using var writer = new XmlTextWriter(sw);
		writer.Formatting = Formatting.Indented; // indent the Xml so it's human readable
		serializer.WriteObject(writer, value);
		writer.Flush();
		var xmlString = sw.ToString();

		return xmlString;
	}


	public static T DataContractDeSerializeToXml<T>(string fileName)
	{
		var fs = new FileStream(fileName,
			FileMode.Open);

		var qt = new XmlDictionaryReaderQuotas
		{
			MaxStringContentLength = 809200
		};

		var reader =
			XmlDictionaryReader.CreateTextReader(fs, qt);
		var ser = new DataContractSerializer(typeof(T));

		// Deserialize the data and read it from the instance.
		var obj =
			(T)ser.ReadObject(reader, true);
		reader.Close();
		fs.Close();

		return obj;
	}
}