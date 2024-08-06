namespace SQLReg;

public class RegProperty
{
	public RegProperty(string nm, string tp, string data)
	{
		Name = nm;
		Type = tp;
		Data = data;
	}

	public string Name { get; set; }
	public string Type { get; set; }
	public string Data { get; set; }
}