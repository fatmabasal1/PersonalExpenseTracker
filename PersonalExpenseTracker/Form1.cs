using System;
using System.Data;
using System.Globalization;
using System.Windows.Forms;
using System.ComponentModel;

namespace PersonalExpenseTracker
{
    public partial class Form1 : Form
    {
        private int selectedExpenseId = -1;
        private string currentUser = "Guest";
        private string currentRole = "guest";

        public Form1()
        {
            InitializeComponent();
            this.Load += Form1_Load;
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            // Skip runtime initialization when in designer
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime)
                return;

            try
            {
                Database.EnsureDatabaseAndTables();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Database provider error: " + ex.Message + "\nPlease install the System.Data.SQLite NuGet package or switch to another provider.");
                return;
            }

            ShowLogin();
            lblCurrentUser.Text = "User: " + currentUser + " (" + currentRole + ")";
            LoadExpenses();

            // Manage Users button is defined in the designer; do not create a runtime duplicate here.
        }

        private void BtnManageUsers_Click(object sender, EventArgs e)
        {
            using (var um = new UserManagementForm())
            {
                var res = um.ShowDialog();
                if (res == DialogResult.OK && um.SelectedUsername != null)
                {
                    // Switch to selected user
                    currentUser = um.SelectedUsername;
                    currentRole = um.SelectedUserRole ?? "user";
                    lblCurrentUser.Text = "User: " + currentUser + " (" + currentRole + ")";
                }

                // If current user was deleted while managing users, fall back to Guest
                var uid = Database.GetUserId(currentUser);
                if (uid == null)
                {
                    currentUser = "Guest";
                    currentRole = "guest";
                    lblCurrentUser.Text = "User: (not signed in)";
                }

                LoadExpenses();
            }
        }

        private void ShowLogin()
        {
            using (var login = new LoginForm())
            {
                var result = login.ShowDialog();
                if (result == DialogResult.OK)
                {
                    currentUser = login.Username;
                    currentRole = login.Role;
                }
            }
        }

        private void LoadExpenses()
        {
            try
            {
                using (var conn = Database.CreateConnection())
                using (var cmd = conn.CreateCommand())
                {
                    if (string.Equals(currentRole, "admin", StringComparison.OrdinalIgnoreCase))
                    {
                        cmd.CommandText = "SELECT Id, Date, Category, Amount, Description FROM Expenses ORDER BY Date DESC";
                    }
                    else
                    {
                        var uid = Database.GetUserId(currentUser);
                        cmd.CommandText = "SELECT Id, Date, Category, Amount, Description FROM Expenses WHERE UserId = @uid ORDER BY Date DESC";
                        var p = cmd.CreateParameter(); p.ParameterName = "@uid"; p.Value = (object)uid ?? DBNull.Value; cmd.Parameters.Add(p);
                    }
                    conn.Open();
                    using (var reader = cmd.ExecuteReader())
                    {
                        var dt = new DataTable();
                        dt.Load(reader);
                        dgvExpenses.DataSource = dt;
                    }
                }
                ClearInputs();
                ApplyRoleRestrictions();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading expenses: " + ex.Message);
            }
        }

        private void ApplyRoleRestrictions()
        {
            // Simple role-based UI restriction: only admin can delete
            bool isAdmin = string.Equals(currentRole, "admin", StringComparison.OrdinalIgnoreCase);
            btnDelete.Enabled = isAdmin;
            btnUpdate.Enabled = isAdmin || string.Equals(currentRole, "user", StringComparison.OrdinalIgnoreCase);
        }

        private void ClearInputs()
        {
            selectedExpenseId = -1;
            dtpDate.Value = DateTime.Today;
            txtCategory.Text = string.Empty;
            txtAmount.Text = string.Empty;
            txtDescription.Text = string.Empty;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!decimal.TryParse(txtAmount.Text, System.Globalization.NumberStyles.Currency, CultureInfo.InvariantCulture, out decimal amount))
            {
                MessageBox.Show("Invalid amount");
                return;
            }

            try
            {
                var uid = Database.GetUserId(currentUser);
                using (var conn = Database.CreateConnection())
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "INSERT INTO Expenses (Date,Category,Amount,Description,UserId) VALUES (@Date,@Category,@Amount,@Description,@UserId)";
                    var p1 = cmd.CreateParameter(); p1.ParameterName = "@Date"; p1.Value = dtpDate.Value.ToString("yyyy-MM-dd"); cmd.Parameters.Add(p1);
                    var p2 = cmd.CreateParameter(); p2.ParameterName = "@Category"; p2.Value = txtCategory.Text; cmd.Parameters.Add(p2);
                    var p3 = cmd.CreateParameter(); p3.ParameterName = "@Amount"; p3.Value = amount; cmd.Parameters.Add(p3);
                    var p4 = cmd.CreateParameter(); p4.ParameterName = "@Description"; p4.Value = txtDescription.Text; cmd.Parameters.Add(p4);
                    var p5 = cmd.CreateParameter(); p5.ParameterName = "@UserId"; p5.Value = (object)uid ?? DBNull.Value; cmd.Parameters.Add(p5);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                LoadExpenses();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error adding expense: " + ex.Message);
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (selectedExpenseId < 0)
            {
                MessageBox.Show("Select an expense to update");
                return;
            }
            if (!decimal.TryParse(txtAmount.Text, System.Globalization.NumberStyles.Currency, CultureInfo.InvariantCulture, out decimal amount))
            {
                MessageBox.Show("Invalid amount");
                return;
            }

            try
            {
                using (var conn = Database.CreateConnection())
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE Expenses SET Date=@Date,Category=@Category,Amount=@Amount,Description=@Description WHERE Id=@Id";
                    var p1 = cmd.CreateParameter(); p1.ParameterName = "@Date"; p1.Value = dtpDate.Value.ToString("yyyy-MM-dd"); cmd.Parameters.Add(p1);
                    var p2 = cmd.CreateParameter(); p2.ParameterName = "@Category"; p2.Value = txtCategory.Text; cmd.Parameters.Add(p2);
                    var p3 = cmd.CreateParameter(); p3.ParameterName = "@Amount"; p3.Value = amount; cmd.Parameters.Add(p3);
                    var p4 = cmd.CreateParameter(); p4.ParameterName = "@Description"; p4.Value = txtDescription.Text; cmd.Parameters.Add(p4);
                    var p5 = cmd.CreateParameter(); p5.ParameterName = "@Id"; p5.Value = selectedExpenseId; cmd.Parameters.Add(p5);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                LoadExpenses();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error updating expense: " + ex.Message);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (selectedExpenseId < 0)
            {
                MessageBox.Show("Select an expense to delete");
                return;
            }
            var confirm = MessageBox.Show("Are you sure you want to delete the selected expense?", "Confirm", MessageBoxButtons.YesNo);
            if (confirm != DialogResult.Yes) return;

            try
            {
                using (var conn = Database.CreateConnection())
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM Expenses WHERE Id=@Id";
                    var p = cmd.CreateParameter(); p.ParameterName = "@Id"; p.Value = selectedExpenseId; cmd.Parameters.Add(p);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
                LoadExpenses();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error deleting expense: " + ex.Message);
            }
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            LoadExpenses();
        }

        private void dgvExpenses_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var row = dgvExpenses.Rows[e.RowIndex];
            if (row == null) return;

            if (row.Cells[0].Value == null) return;
            selectedExpenseId = Convert.ToInt32(row.Cells[0].Value);
            // Date stored as text yyyy-MM-dd
            if (DateTime.TryParse(Convert.ToString(row.Cells[1].Value), out DateTime dt))
                dtpDate.Value = dt;
            txtCategory.Text = Convert.ToString(row.Cells[2].Value);
            txtAmount.Text = Convert.ToString(row.Cells[3].Value);
            txtDescription.Text = Convert.ToString(row.Cells[4].Value);
        }
    }
}
