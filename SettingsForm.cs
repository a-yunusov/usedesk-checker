using System;
using System.Drawing;
using System.Windows.Forms;

public class SettingsForm : Form
{
    public AppConfig NewConfig { get; private set; }

    public SettingsForm(AppConfig current)
    {
        this.Text = "Настройки Usedesk Checker";
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.StartPosition = FormStartPosition.CenterScreen;
        this.MaximizeBox = false;
        this.MinimizeBox = false;
        this.Size = new Size(380, 210);
        this.BackColor = Color.FromArgb(51, 51, 51);
        this.ForeColor = Color.White;

        var lblAgent = new Label { Text = "ID сотрудника:", Left = 20, Top = 15, Width = 320 };
        var txtAgent = new TextBox { Left = 20, Top = 37, Width = 320, Text = current?.AgentId.ToString() ?? "" };

        var lblToken = new Label { Text = "API-токен:", Left = 20, Top = 70, Width = 320 };
        var txtToken = new TextBox { Left = 20, Top = 92, Width = 320, Text = current?.ApiToken ?? "" };

        var btnSave = new Button { Text = "Сохранить", Left = 20, Top = 130, Width = 150 };
        var btnCancel = new Button { Text = "Отмена", Left = 190, Top = 130, Width = 150, DialogResult = DialogResult.Cancel };

        btnSave.Click += (s, e) =>
        {
            if (!int.TryParse(txtAgent.Text.Trim(), out int agentId))
            {
                MessageBox.Show("ID сотрудника должен быть числом.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.IsNullOrWhiteSpace(txtToken.Text))
            {
                MessageBox.Show("API-токен не может быть пустым.", "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            NewConfig = new AppConfig { AgentId = agentId, ApiToken = txtToken.Text.Trim() };
            this.DialogResult = DialogResult.OK;
        };

        this.AcceptButton = btnSave;
        this.CancelButton = btnCancel;
        this.Controls.AddRange(new Control[] { lblAgent, txtAgent, lblToken, txtToken, btnSave, btnCancel });
    }
}