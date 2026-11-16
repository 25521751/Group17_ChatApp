using ChatappZalu;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ClientForm
{
    public partial class ResetPassword : Form
    {
        private readonly string _email;
        private readonly string _code;
        public ResetPassword(string email, string code)
        {
            InitializeComponent();
            this.BackColor = AppColors.Background;
            this.FormBorderColor = AppColors.Border;
            _email = email;
            _code = code;
        }
        private async void btn_ConfirmNewPassword_Click(object sender, EventArgs e)
        {
            string password = txt_NewPassword.Text;
            if(string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Vui lòng nhập mật khẩu mới.");
                return;
            }
            if(password.Contains("|") || password.Contains("\r") || password.Contains("\n"))
            {
                MessageBox.Show("Mật khẩu không được chứa ký tự đặc biệt.");
                return;
            }
            if(password.Length < 8 || !password.Any(char.IsDigit) || !password.Any(char.IsUpper) || !password.Any(c => !char.IsLetterOrDigit(c)))
            {
                MessageBox.Show("Mật khẩu phải có ít nhất 8 ký tự, bao gồm chữ hoa, chữ thường, số và ký tự đặc biệt.");
                return;
            }
            if(txt_ComfirmNewPassword.Text != password)
            {
                MessageBox.Show("Mật khẩu xác nhận không khớp.");
                return;
            }
            btn_ConfirmNewPassword.Enabled = false;
            try
            {
                await ApiClientManager.Api.ResetPasswordAsync(_email, _code, password);
                MessageBox.Show("Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại.");
                DialogResult = DialogResult.OK;
            }
            catch (ApiException ex)
            {
                string errormessage = ex.Code switch
                {
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };
                MessageBox.Show(errormessage, "Đặt lại mật khẩu thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                btn_ConfirmNewPassword.Enabled = true;
            }
        }
    }
}
