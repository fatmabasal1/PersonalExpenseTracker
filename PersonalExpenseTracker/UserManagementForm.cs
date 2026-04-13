using System;
using System.Windows.Forms;

namespace PersonalExpenseTracker
{
    public class UserManagementForm : Form
    {
        private DataGridView dgvUsers;
        private Button btnAddUser;
        private Button btnLoginAs;
        private Button btnDeleteUser;
        private Button btnClose;

        public int? SelectedUserId { get; private set; }
        public string SelectedUsername { get; private set; }
        public string SelectedUserRole { get; private set; }

        public UserManagementForm()
        {
            InitializeComponent();
            LoadUsers();
        }

        private void InitializeComponent()
        {
            this.dgvUsers = new DataGridView { Location = new System.Drawing.Point(12, 12), Size = new System.Drawing.Size(360, 200), ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill };
            this.btnAddUser = new Button { Location = new System.Drawing.Point(12, 220), Text = "Add User" };
            this.btnLoginAs = new Button { Location = new System.Drawing.Point(100, 220), Text = "Login As" };
            this.btnDeleteUser = new Button { Location = new System.Drawing.Point(188, 220), Text = "Delete User" };
            this.btnClose = new Button { Location = new System.Drawing.Point(276, 220), Text = "Close" };
            this.btnAddUser.Click += BtnAddUser_Click;
            this.btnClose.Click += (s, e) => this.Close();
            this.btnLoginAs.Click += BtnLoginAs_Click;
            this.btnDeleteUser.Click += BtnDeleteUser_Click;
            this.dgvUsers.SelectionChanged += DgvUsers_SelectionChanged;
            this.ClientSize = new System.Drawing.Size(390, 260);
            this.Controls.Add(dgvUsers);
            this.Controls.Add(btnAddUser);
            this.Controls.Add(btnLoginAs);
            this.Controls.Add(btnDeleteUser);
            this.Controls.Add(btnClose);
            this.Text = "User Management";
        }

        private void LoadUsers()
        {
            try
            {
                dgvUsers.DataSource = Database.GetAllUsers();
                UpdateButtonsState();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading users: " + ex.Message);
            }
        }

        private void BtnAddUser_Click(object sender, EventArgs e)
        {
            using (var f = new AddUserForm())
            {
                if (f.ShowDialog() == DialogResult.OK)
                {
                    LoadUsers();
                }
            }
        }

        private void BtnLoginAs_Click(object sender, EventArgs e)
        {
            if (dgvUsers.CurrentRow == null) return;
            SelectedUserId = dgvUsers.CurrentRow.Cells[0].Value as int? ?? Convert.ToInt32(dgvUsers.CurrentRow.Cells[0].Value);
            SelectedUsername = Convert.ToString(dgvUsers.CurrentRow.Cells[1].Value);
            SelectedUserRole = Convert.ToString(dgvUsers.CurrentRow.Cells[2].Value);
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void BtnDeleteUser_Click(object sender, EventArgs e)
        {
            if (dgvUsers.CurrentRow == null) return;
            var role = Convert.ToString(dgvUsers.CurrentRow.Cells[2].Value);
            if (string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("The admin user cannot be deleted.");
                return;
            }

            var id = Convert.ToInt32(dgvUsers.CurrentRow.Cells[0].Value);
            var username = Convert.ToString(dgvUsers.CurrentRow.Cells[1].Value);
            var confirm = MessageBox.Show($"Delete user '{username}' and all their expenses?", "Confirm", MessageBoxButtons.YesNo);
            if (confirm != DialogResult.Yes) return;
            var ok = Database.DeleteUser(id);
            if (!ok)
                MessageBox.Show("Failed to delete user");
            LoadUsers();
        }

        private void DgvUsers_SelectionChanged(object sender, EventArgs e)
        {
            UpdateButtonsState();
        }

        private void UpdateButtonsState()
        {
            if (dgvUsers.CurrentRow == null)
            {
                btnDeleteUser.Enabled = false;
                btnLoginAs.Enabled = false;
                return;
            }
            var role = Convert.ToString(dgvUsers.CurrentRow.Cells[2].Value);
            bool isAdmin = string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase);
            btnDeleteUser.Enabled = !isAdmin;
            btnLoginAs.Enabled = true;
        }
    }
}
