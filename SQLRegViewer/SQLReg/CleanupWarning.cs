using System;
using System.Windows.Forms;

namespace SQLReg;

public partial class CleanupWarning : Form
{
	public CleanupWarning()
	{
		InitializeComponent();
	}

	private void CleanupWarning_Load(object sender, EventArgs e)
	{
	}

	private void btnIUnderstand_Click(object sender, EventArgs e)
	{
		DialogResult = DialogResult.OK;
	}

	private void ckboxShowAgain_CheckedChanged(object sender, EventArgs e)
	{
		Controller.ShowWarning = !ckboxShowAgain.Checked;
	}

	private void btnCancel_Click(object sender, EventArgs e)
	{
		DialogResult = DialogResult.Cancel;
	}
}