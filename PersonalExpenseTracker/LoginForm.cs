using System;
using System.Windows.Forms;

namespace PersonalExpenseTracker
{
    public partial class LoginForm : Form
    {
        public string Username { get; private set; }
        public string Role { get; private set; }

        public LoginForm()
        {
            InitializeComponent();
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            var user = txtUsername.Text.Trim();
            var pass = txtPassword.Text;
            var role = Database.ValidateUser(user, pass);
            if (role != null)
            {
                Username = user;
                Role = role;
                DialogResult = DialogResult.OK;
                Close();
            }
            else
            {
                MessageBox.Show("Invalid credentials");
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
