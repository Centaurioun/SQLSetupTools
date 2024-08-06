using System;
using System.Windows.Forms;

namespace ProductBrowser;

public partial class FindWhat : Form
{
	public FindWhat()
	{
		InitializeComponent();
		textBox1.Text = MyFind.LastFindText;
	}

	private void Go()
	{
		MyFind.LastFindText = textBox1.Text.Trim();

		if (!string.IsNullOrEmpty(textBox1.Text.Trim()))
		{
			var isFound = MyFind.Find(textBox1.Text.Trim());
			DialogResult = isFound ? DialogResult.Yes : DialogResult.No;
		}
	}

	private void btnFindNext_Click(object sender, EventArgs e)
	{
		Go();
	}

	private void btnCancel_Click(object sender, EventArgs e)
	{
		DialogResult = DialogResult.Cancel;
	}

	private void textBox1_KeyDown(object sender, KeyEventArgs e)
	{
		if (e.KeyCode == Keys.Enter) Go();
	}
}