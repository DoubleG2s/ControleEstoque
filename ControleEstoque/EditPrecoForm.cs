using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace ControleEstoque
{
    public partial class EditPrecoForm : Form
    {
        private TextBox txtPreco;
        private Button btnSalvar, btnCancelar;
        public decimal NovoPreco { get; private set; }

        public EditPrecoForm(decimal precoAtual)
        {
            Text = "Alterar preço";
            Font = new Font("Segoe UI", 10f);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            ClientSize = new Size(320, 140);

            var lblTitulo = new Label { Text = "Novo preço", AutoSize = true, Location = new Point(20, 15) };
            var lblRS = new Label { Text = "R$", AutoSize = true, Location = new Point(20, 48), ForeColor = Color.Gray };
            txtPreco = new TextBox { Location = new Point(50, 44), Width = 120 };
            txtPreco.Text = precoAtual.ToString("N2", CultureInfo.GetCultureInfo("pt-BR"));

            btnSalvar = new Button { Text = "Salvar", Location = new Point(170, 90), Width = 65 };
            btnSalvar.Click += (s, e) =>
            {
                var cultura = CultureInfo.GetCultureInfo("pt-BR");
                if (!decimal.TryParse(txtPreco.Text.Trim(), NumberStyles.Currency, cultura, out var valor) || valor < 0)
                {
                    MessageBox.Show("Preço inválido. Use o formato 999,99.", "Preço", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtPreco.Focus(); txtPreco.SelectAll(); return;
                }
                NovoPreco = valor;
                DialogResult = DialogResult.OK;
                Close();
            };

            btnCancelar = new Button { Text = "Cancelar", Location = new Point(240, 90), Width = 70, DialogResult = DialogResult.Cancel };
            AcceptButton = btnSalvar; CancelButton = btnCancelar;

            Controls.Add(lblTitulo); Controls.Add(lblRS); Controls.Add(txtPreco);
            Controls.Add(btnSalvar); Controls.Add(btnCancelar);
        }
    }
}
