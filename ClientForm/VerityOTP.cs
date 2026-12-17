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
    public partial class VerityOTP : Form
    {
        private readonly string _email;
        private int _cooldown;
        public VerityOTP(string email)
        {
            InitializeComponent();
            this.BackColor = AppColors.Background;
            this.FormBorderColor = AppColors.Border;
            _email = email;
            lb_Info.Text = $"Mã OTP đã được gửi đến email: {_email}. Mã có hiệu lực 10 phút.";
            txt_OTP.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true;
                }
            };
            Startcooldown();
        }
        private void Startcooldown()
        {
            _cooldown = 60;
            btn_ReSendOTP.Enabled = false;
            btn_ReSendOTP.Text = $"Gửi lại mã OTP ({_cooldown}s)";
            TimerReSend.Start();
        }


        private void TimerReSend_Tick(object sender, EventArgs e)
        {
            _cooldown--;
            if (_cooldown <= 0)
            {
                TimerReSend.Stop();
                btn_ReSendOTP.Enabled = true;
                btn_ReSendOTP.Text = "Gửi lại mã";
            }
            else
            {
                btn_ReSendOTP.Text = $"Gửi lại mã OTP ({_cooldown}s)";
            }
        }
        private async void btn_ReSendOTP_Click(object sender, EventArgs e)
        {
            try
            {
                await ApiClientManager.Api.ForgotPasswordAsync(_email);
            }
            catch (ApiException ex)
            {
                string errormessage = ex.Code switch
                {
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };
                MessageBox.Show(errormessage, "Gửi mã OTP thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể gửi mã OTP qua WebService.\n" + ex.Message,
                    "Zalu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Startcooldown();
            }
        }
        private async void btn_ConfirmOTP_Click(object sender, EventArgs e)
        {
            if(txt_OTP.Text.Length !=6)
            {
                MessageBox.Show("Mã OTP phải có 6 chữ số.");
                return;
            }
            btn_ConfirmOTP.Enabled = false;
            try
            {
                await ApiClientManager.Api.VerifyResetCodeAsync(_email, txt_OTP.Text);
                Hide();
                using var ResetPasswordForm = new ResetPassword(_email, txt_OTP.Text);
                DialogResult = ResetPasswordForm.ShowDialog(this);
            }
            catch (ApiException ex)
            {
                string errormessage = ex.Code switch
                {
                    "INVALID_CODE" => "Mã OTP không hợp lệ.",
                    "TOO_MANY_ATTEMPTS" => "Bạn đã nhập sai mã OTP 5 lần. Vui lòng thử lại sau 10 phút.",
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };
                MessageBox.Show(errormessage, "Xác nhận mã OTP thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                btn_ConfirmOTP.Enabled = true;
            }
            finally
            {
                btn_ConfirmOTP.Enabled = true;
            }
        }
    }
}
