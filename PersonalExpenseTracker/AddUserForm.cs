using System;
using System.Windows.Forms;

namespace PersonalExpenseTracker
{
    public class AddUserForm : Form
    {
        private TextBox txtUser;
        private TextBox txtPass;
        private ComboBox cmbRole;
        private Button btnOk;
        private Button btnCancel;

        public AddUserForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.txtUser = new TextBox();
            this.txtPass = new TextBox();
            this.cmbRole = new ComboBox();
            this.btnOk = new Button();
            this.btnCancel = new Button();
            var lblUser = new Label();
            var lblPass = new Label();
            var lblRole = new Label();

            // txtUser
            this.txtUser.Location = new System.Drawing.Point(90, 12);
            this.txtUser.Width = 180;

            // txtPass
            this.txtPass.Location = new System.Drawing.Point(90, 47);
            this.txtPass.Width = 180;
            this.txtPass.PasswordChar = '*';

            // cmbRole
            this.cmbRole.Location = new System.Drawing.Point(90, 82);
            this.cmbRole.Width = 180;
            this.cmbRole.DropDownStyle = ComboBoxStyle.DropDownList;

            // btnOk
            this.btnOk.Location = new System.Drawing.Point(90, 120);
            this.btnOk.Text = "OK";
            this.btnOk.Click += BtnOk_Click;

            // btnCancel
            this.btnCancel.Location = new System.Drawing.Point(180, 120);
            this.btnCancel.Text = "Cancel";
            this.btnCancel.Click += (s, e) => this.DialogResult = DialogResult.Cancel;

            // labels
            lblUser.AutoSize = true;
            lblUser.BackColor = System.Drawing.Color.Transparent;
            lblUser.Location = new System.Drawing.Point(12, 15);
            lblUser.Text = "Username:";

            lblPass.AutoSize = true;
            lblPass.BackColor = System.Drawing.Color.Transparent;
            lblPass.Location = new System.Drawing.Point(12, 50);
            lblPass.Text = "Password:";

            lblRole.AutoSize = true;
            lblRole.BackColor = System.Drawing.Color.Transparent;
            lblRole.Location = new System.Drawing.Point(12, 85);
            lblRole.Text = "Role:";

            // form
            this.ClientSize = new System.Drawing.Size(290, 160);
            // Add controls in order so labels do not overlap textboxes
            this.Controls.Add(lblUser);
            this.Controls.Add(this.txtUser);
            this.Controls.Add(lblPass);
            this.Controls.Add(this.txtPass);
            this.Controls.Add(lblRole);
            this.Controls.Add(this.cmbRole);
            this.Controls.Add(this.btnOk);
            this.Controls.Add(this.btnCancel);
            this.Text = "Add User";

            this.Load += AddUserForm_Load;
        }

        private void AddUserForm_Load(object sender, EventArgs e)
        {
            // Populate role items at runtime to avoid designer-time issues
            if (this.cmbRole.Items.Count == 0)
            {
                this.cmbRole.Items.AddRange(new object[] { "user", "admin" });
                this.cmbRole.SelectedIndex = 0;
            }
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            var u = txtUser.Text.Trim();
            var p = txtPass.Text;
            var r = cmbRole.SelectedItem as string ?? "user";
            if (string.IsNullOrEmpty(u) || string.IsNullOrEmpty(p))
            {
                MessageBox.Show("Username and password required");
                return;
            }
            var ok = Database.CreateUser(u, p, r);
            if (!ok)
            {
                MessageBox.Show("Failed to create user (maybe username exists)");
                return;
            }
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
