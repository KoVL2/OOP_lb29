using System;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UdpChat
{
    public partial class Form1 : Form
    {
        private bool alive = false;
        private UdpClient client;
        private IPAddress groupAddress;
        private string userName;

        // Параметри за замовчуванням
        private int localPort = 8001;
        private int remotePort = 8001;
        private int ttl = 20;
        private string host = "235.5.5.1";

        public Form1()
        {
            InitializeComponent();
            InitializeSettings();
        }

        private void InitializeSettings()
        {
            // Налаштування за замовчуванням
            numLocalPort.Value = 8001;
            numRemotePort.Value = 8001;
            txtHost.Text = "235.5.5.1";
            numTTL.Value = 20;
            chatTextBox.ReadOnly = true;

            loginButton.Enabled = true;
            logoutButton.Enabled = false;
            sendButton.Enabled = false;

            groupAddress = IPAddress.Parse(host);
        }

        //вхід у чат
        private void loginButton_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(userNameTextBox.Text))
            {
                MessageBox.Show("Введіть ім'я користувача!", "Помилка",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Зчитуємо налаштування
            localPort = (int)numLocalPort.Value;
            remotePort = (int)numRemotePort.Value;
            host = txtHost.Text;
            ttl = (int)numTTL.Value;
            userName = userNameTextBox.Text;

            try
            {
                groupAddress = IPAddress.Parse(host);
                client = new UdpClient(localPort);
                client.JoinMulticastGroup(groupAddress, ttl);

                userNameTextBox.ReadOnly = true;

                // Запускаємо потік для прийому повідомлень
                Task receiveTask = new Task(ReceiveMessages);
                receiveTask.Start();

                // Відправляємо повідомлення про вхід
                string message = $"{userName} приєднався до чату";
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);

                loginButton.Enabled = false;
                logoutButton.Enabled = true;
                sendButton.Enabled = true;
                messageTextBox.Focus();

                // Блокуємо налаштування під час чату
                EnableSettings(false);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка входу: " + ex.Message, "Помилка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        //прийом повідомлень
        private void ReceiveMessages()
        {
            alive = true;
            try
            {
                while (alive)
                {
                    IPEndPoint remoteIp = null;
                    byte[] data = client.Receive(ref remoteIp);
                    string message = Encoding.Unicode.GetString(data); // ← message оголошена тут

                    //діагностика
                    this.Invoke(new MethodInvoker(() =>
                    {
                        string time = DateTime.Now.ToString("HH:mm:ss");
                        // Додаємо повідомлення в чат
                        chatTextBox.AppendText($"[{time}] {message}{Environment.NewLine}");
                        chatTextBox.ScrollToCaret();

                    }));
                }
            }
            catch (ObjectDisposedException)
            {
                if (!alive) return;
                throw;
            }
            catch (Exception ex)
            {
                this.Invoke(new MethodInvoker(() =>
                {
                    MessageBox.Show($"Помилка прийому: {ex.Message}");
                }));
            }
        }

        //відправка повідомлень
        private void sendButton_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(messageTextBox.Text)) return;

            try
            {
                string message = $"{userName}: {messageTextBox.Text}";
                byte[] data = Encoding.Unicode.GetBytes(message);
                client.Send(data, data.Length, host, remotePort);
                messageTextBox.Clear();
                messageTextBox.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка відправки: " + ex.Message);
            }
        }

        //вихід з чату
        private void logoutButton_Click(object sender, EventArgs e)
        {
            ExitChat();
        }

        private void ExitChat()
        {
            try
            {
                if (client != null)
                {
                    string message = $"{userName} покинув чат";
                    byte[] data = Encoding.Unicode.GetBytes(message);
                    client.Send(data, data.Length, host, remotePort);
                    client.DropMulticastGroup(groupAddress);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка виходу: " + ex.Message);
            }
            finally
            {
                alive = false;
                if (client != null)
                {
                    client.Close();
                    client = null;
                }

                userNameTextBox.ReadOnly = false;
                userNameTextBox.Clear();
                messageTextBox.Clear();

                loginButton.Enabled = true;
                logoutButton.Enabled = false;
                sendButton.Enabled = false;

                EnableSettings(true);
            }
        }

        //налаштування
        private void btnSettings_Click(object sender, EventArgs e)
        {
            if (alive)
            {
                MessageBox.Show("Спочатку вийдіть з чату для зміни налаштувань!",
                    "Попередження", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Form settingsForm = new Form();
            settingsForm.Text = "Налаштування чату";
            settingsForm.Size = new Size(350, 300);
            settingsForm.StartPosition = FormStartPosition.CenterParent;
            settingsForm.FormBorderStyle = FormBorderStyle.FixedDialog;

            TableLayoutPanel layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(10) };

            // Локальний порт
            layout.Controls.Add(new Label { Text = "Локальний порт:", TextAlign = ContentAlignment.MiddleRight }, 0, 0);
            NumericUpDown numPort = new NumericUpDown();
            numPort.Minimum = 1024;      // спочатку Minimum
            numPort.Maximum = 65535;     // потім Maximum
            numPort.Value = localPort;   // потім Value
            numPort.Width = 150;
            layout.Controls.Add(numPort, 1, 0);

            // Віддалений порт
            layout.Controls.Add(new Label { Text = "Віддалений порт:", TextAlign = ContentAlignment.MiddleRight }, 0, 1);
            NumericUpDown numRemote = new NumericUpDown();
            numRemote.Minimum = 1024;
            numRemote.Maximum = 65535;
            numRemote.Value = remotePort;
            numRemote.Width = 150;
            layout.Controls.Add(numRemote, 1, 1);

            // Multicast адреса
            layout.Controls.Add(new Label { Text = "Multicast адреса:", TextAlign = ContentAlignment.MiddleRight }, 0, 2);
            TextBox txtGroup = new TextBox { Text = host, Width = 150 };
            layout.Controls.Add(txtGroup, 1, 2);

            // TTL
            layout.Controls.Add(new Label { Text = "TTL:", TextAlign = ContentAlignment.MiddleRight }, 0, 3);
            NumericUpDown numTtl = new NumericUpDown();
            numTtl.Minimum = 1;
            numTtl.Maximum = 255;
            numTtl.Value = ttl;
            numTtl.Width = 150;
            layout.Controls.Add(numTtl, 1, 3);

            // Шрифт
            layout.Controls.Add(new Label { Text = "Шрифт:", TextAlign = ContentAlignment.MiddleRight }, 0, 4);
            Button btnFont = new Button { Text = "Вибрати шрифт", Width = 150 };
            layout.Controls.Add(btnFont, 1, 4);

            Button btnOk = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 80 };
            Button btnCancel = new Button { Text = "Скасувати", DialogResult = DialogResult.Cancel, Width = 80 };
            Panel buttonPanel = new Panel { Height = 40 };
            buttonPanel.Controls.Add(btnOk);
            buttonPanel.Controls.Add(btnCancel);
            btnOk.Location = new Point(10, 5);
            btnCancel.Location = new Point(100, 5);

            layout.Controls.Add(buttonPanel, 1, 5);
            layout.SetColumnSpan(buttonPanel, 2);

            Font selectedFont = chatTextBox.Font;
            btnFont.Click += (s, ev) =>
            {
                FontDialog fd = new FontDialog { Font = selectedFont };
                if (fd.ShowDialog() == DialogResult.OK)
                {
                    selectedFont = fd.Font;
                }
            };

            settingsForm.Controls.Add(layout);

            if (settingsForm.ShowDialog() == DialogResult.OK)
            {
                localPort = (int)numPort.Value;
                remotePort = (int)numRemote.Value;
                host = txtGroup.Text;
                ttl = (int)numTtl.Value;
                chatTextBox.Font = selectedFont;
                messageTextBox.Font = selectedFont;

                numLocalPort.Value = localPort;
                numRemotePort.Value = remotePort;
                txtHost.Text = host;
                numTTL.Value = ttl;
            }
        }

        //збереження логів
        private void btnSaveLog_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(chatTextBox.Text))
            {
                MessageBox.Show("Немає повідомлень для збереження!", "Попередження",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveFileDialog sfd = new SaveFileDialog();
            sfd.Filter = "Text Files|*.txt|Log Files|*.log|All Files|*.*";
            sfd.FileName = $"chat_log_{DateTime.Now:yyyyMMdd_HHmmss}.txt";

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    File.WriteAllText(sfd.FileName, chatTextBox.Text);
                    MessageBox.Show("Лог чату збережено!", "Успіх",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Помилка збереження: " + ex.Message, "Помилка",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void EnableSettings(bool enabled)
        {
            numLocalPort.Enabled = enabled;
            numRemotePort.Enabled = enabled;
            txtHost.Enabled = enabled;
            numTTL.Enabled = enabled;
            btnSettings.Enabled = enabled;
        }

        private void messageTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && sendButton.Enabled)
            {
                sendButton_Click(sender, e);
                e.SuppressKeyPress = true;
            }
        }
        // Додайте цей метод у ваш клас Form1
        private void btnFont_Click(object sender, EventArgs e)
        {
            using (FontDialog fd = new FontDialog())
            {
                fd.Font = chatTextBox.Font;
                if (fd.ShowDialog() == DialogResult.OK)
                {
                    chatTextBox.Font = fd.Font;
                    messageTextBox.Font = fd.Font;
                }
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (alive)
            {
                ExitChat();
            }
        }
    }
}