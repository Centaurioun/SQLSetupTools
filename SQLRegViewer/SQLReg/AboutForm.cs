using System;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;

namespace SQLReg;

public partial class AboutForm : Form
{
	public AboutForm()
	{
		InitializeComponent();
		Init();
	}

	public void Init()
	{
		var ver = Assembly.GetExecutingAssembly().GetName().Version.ToString();
		ver = "  Version " + ver.Replace(".0.0", "");

		var info = "SQL Registry Viewer " + ver;
		lblInfo.Text = info;
	}

	private void OpenUrl(string url)
	{
		Process.Start(url);
	}

	private void button1_Click(object sender, EventArgs e)
	{
		DialogResult = DialogResult.OK;
	}

	private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
	{
		OpenUrl(((Label)sender).Text);
	}
}