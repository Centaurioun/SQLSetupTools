using System;
using System.Windows.Forms;

namespace ProductBrowser;

public partial class ScanForm : Form
{
	public ScanForm()
	{
		InitializeComponent();
		Init();
	}

	public void Init()
	{
		textBox1.Text = Product.FilterString;
		if (Product.IsFilterOn)
		{
			radioButtonFilter.Checked = true;
			textBox1.Enabled = true;
		}
		else
		{
			radioButtonAll.Checked = true;
			textBox1.Enabled = false;
		}
	}

	private void btnScan_Click(object sender, EventArgs e)
	{
		if (radioButtonAll.Checked)
		{
			Product.IsFilterOn = false;
			DialogResult = DialogResult.OK;
		}
		else if (radioButtonFilter.Checked)
		{
			if (textBox1.Text.Trim() == "")
			{
				MessageBox.Show("Please input something as product name filter.", "Empty string", MessageBoxButtons.OK,
					MessageBoxIcon.Error);
			}
			else
			{
				Product.FilterString = textBox1.Text.Trim();
				Product.IsFilterOn = true;
				DialogResult = DialogResult.OK;
			}
		}
	}

	private void btnCancel_Click(object sender, EventArgs e)
	{
		DialogResult = DialogResult.Cancel;
	}

	private void radioButtonAll_CheckedChanged(object sender, EventArgs e)
	{
		if (radioButtonAll.Checked)
			textBox1.Enabled = false;
		else if (radioButtonFilter.Checked) textBox1.Enabled = true;
	}
}