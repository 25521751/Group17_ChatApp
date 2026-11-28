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
    public partial class ForgotPassword : Form
    {
        public ForgotPassword()
        {
            InitializeComponent();
            this.BackColor = AppColors.Background;
            this.FormBorderColor = AppColors.Border;
        }

        private async void btn_SendOTP_Click(object sender, EventArgs e)
        {
            string email = txt_Email.Text.Trim();
            if (email.Length == 0)
            {
                MessageBox.Show("Vui lòng nhập email.");
                return;
            }

            btn_SendOTP.Enabled = false;
            try
            {
                await ApiClientManager.Api.ForgotPasswordAsync(txt_Email.Text);
                Hide();
                using var OTPForm = new VerityOTP(email);
                OTPForm.ShowDialog(this);
                Close();
            }
            catch(ApiException ex)
            {
                string errormessage = ex.Code switch
                {
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };
                MessageBox.Show(errormessage, "Gửi mã OTP thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                btn_SendOTP.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể gửi mã OTP qua WebService.\n" + ex.Message,
                    "Zalu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                btn_SendOTP.Enabled = true;
            }
            finally
            {
                btn_SendOTP.Enabled = true;
            }
        }
    }
}
