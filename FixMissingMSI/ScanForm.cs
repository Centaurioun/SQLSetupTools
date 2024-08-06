using System;
using System.IO;
using System.Windows.Forms;

namespace FixMissingMSI;

public partial class ScanForm : Form
{
	public ScanForm()
	{
		InitializeComponent();
		Init();
	}

	public void Init()
	{
		textBox1.Text = MyData.FilterString;
		tbSQLMediaPath.Text = MyData.SetupSource;

		if (MyData.IsFilterOn)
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
		var source = tbSQLMediaPath.Text.Trim();
		if (source != "")
		{
			if (!Directory.Exists(source))
			{
				MessageBox.Show("The specified folder doesn't exist!\n" + tbSQLMediaPath.Text.Trim(), "Invalid folder",
					MessageBoxButtons.OK, MessageBoxIcon.Error);
				//need to return
				return;
			}

			MyData.SetupSource = source;
		}
		else
		{
			var result = MessageBox.Show("Setup source folder is not specified."
			                             + "\n\nYou may fail to fix missing/mismatched cached MSI/MSP files." +
			                             "\n\nPlease click Yes to scan anyway. "
			                             + "or click No to cancel this operation.",
				"Setup source folder is not specified",
				MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
			if (result == DialogResult.No)
				return;
			MyData.SetupSource = "";
		}

		if (radioButtonAll.Checked)
		{
			MyData.IsFilterOn = false;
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
				MyData.FilterString = textBox1.Text.Trim();
				MyData.IsFilterOn = true;
				DialogResult = DialogResult.OK;
			}
		}
	}

	private void btnFolderBrowse_Click(object sender, EventArgs e)
	{
		var dialog = new FolderBrowserDialog();


		if (dialog.ShowDialog() == DialogResult.OK)
			//  MessageBox.Show("You selected: " + dialog.FileName);
			tbSQLMediaPath.Text = dialog.SelectedPath;
	}

	private void radioButtonAll_CheckedChanged(object sender, EventArgs e)
	{
		if (radioButtonAll.Checked)
			textBox1.Enabled = false;
		else if (radioButtonFilter.Checked) textBox1.Enabled = true;
	}

	private void btnCancel_Click(object sender, EventArgs e)
	{
		DialogResult = DialogResult.Cancel;
	}
}