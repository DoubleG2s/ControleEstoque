using System;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace ControleEstoque
{
    public partial class Index : Form
    {
        private DataGridView grid;
        private BindingList<Produto> _dados;
        private ProdutoRepository _repo;

        // Índices das colunas
        private int COL_NOME = 0;
        private int COL_PRECO = 1;
        private int COL_EDITAR = 2;
        private int COL_QTD = 3;
        private int COL_PLUS = 4;
        private int COL_MINUS = 5;

        public Index()
        {
            InitializeComponent();

            _repo = new ProdutoRepository(new DbConnection());
            _repo.EnsureSchema();

            BuildGrid();
            CarregarDadosDoBanco();

            // Duplo clique no preço abre o modal
            grid.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex == COL_PRECO)
                    AbrirModalPreco(e.RowIndex);
            };

            // limpeza segura
            this.Disposed += (s, e) => grid?.Dispose();
        }

        private void CarregarDadosDoBanco()
        {
            var lista = _repo.GetAll();
            _dados = new BindingList<Produto>(lista);
            grid.DataSource = _dados;
            AtualizarResumo();
        }

        private void AtualizarResumo()
        {
            var cultura = CultureInfo.GetCultureInfo("pt-BR");
            lblProdutos.Text = (_dados?.Count ?? 0).ToString();
            decimal total = _dados?.Sum(p => p.Preco * p.Quantidade) ?? 0m;
            lblValorEstoque.Text = total.ToString("C2", cultura);
        }

        private void BuildGrid()
        {
            grid = new DataGridView
            {
                AutoGenerateColumns = false,
                AllowUserToAddRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                BorderStyle = BorderStyle.None,
                Anchor = AnchorStyles.Top | AnchorStyles.Left
            };

            // Estilo
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(246, 246, 246);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(32, 32, 32);
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10f);
            grid.ColumnHeadersHeight = 40;
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(32, 32, 32);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(224, 232, 255);
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.GridColor = Color.Gainsboro;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.RowTemplate.Height = 44;

            // Colunas
            var colNome = new DataGridViewTextBoxColumn
            {
                HeaderText = "Nome",
                DataPropertyName = "Nome",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                MinimumWidth = 220,
                ReadOnly = true
            };
            var colPreco = new DataGridViewTextBoxColumn
            {
                HeaderText = "Preço",
                DataPropertyName = "Preco",
                Width = 180,
                ReadOnly = true,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Format = "C2",
                    FormatProvider = CultureInfo.GetCultureInfo("pt-BR"),
                    Alignment = DataGridViewContentAlignment.MiddleLeft
                }
            };
            var colEditar = new DataGridViewButtonColumn
            {
                HeaderText = "",
                Width = 90,
                Text = "Editar",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat
            };
            var colQtd = new DataGridViewTextBoxColumn
            {
                HeaderText = "Quantidade",
                DataPropertyName = "Quantidade",
                Width = 110,
                ReadOnly = true,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            };
            var colPlus = new DataGridViewButtonColumn
            {
                HeaderText = "Ações",
                Width = 60,
                Text = "+",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat
            };
            var colMinus = new DataGridViewButtonColumn
            {
                HeaderText = "",
                Width = 60,
                Text = "–",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat
            };

            grid.Columns.AddRange(colNome, colPreco, colEditar, colQtd, colPlus, colMinus);

            // Eventos
            grid.CellContentClick += Grid_CellContentClick;
            grid.CellPainting += Grid_CellPainting;
            grid.DataBindingComplete += (_, __) => grid.ClearSelection();

            // Posiciona no seu layout (abaixo do separador 2)
            grid.Location = new Point(pnCadastro.Left, spaceSeparatorHorizontal2.Bottom + 8);
            grid.Size = new Size(pnCadastro.Width, this.ClientSize.Height - grid.Top - 16);
            grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            this.Controls.Add(grid);
            grid.BringToFront();
        }

        private void Grid_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            var produto = grid.Rows[e.RowIndex].DataBoundItem as Produto;
            if (produto == null) return;

            if (e.ColumnIndex == COL_EDITAR)
            {
                AbrirModalPreco(e.RowIndex);
            }
            else if (e.ColumnIndex == COL_PLUS)
            {
                var atualizado = _repo.UpdateQuantidade(produto.IdProduto, +1);
                if (atualizado != null)
                {
                    produto.Quantidade = atualizado.Quantidade;
                    grid.Refresh();
                    AtualizarResumo();
                }
            }
            else if (e.ColumnIndex == COL_MINUS)
            {
                var atualizado = _repo.UpdateQuantidade(produto.IdProduto, -1);
                if (atualizado != null)
                {
                    produto.Quantidade = atualizado.Quantidade;
                    grid.Refresh();
                    AtualizarResumo();
                }
            }
        }

        private void AbrirModalPreco(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= _dados.Count) return;

            var produto = _dados[rowIndex];
            using (var dlg = new EditPrecoForm(produto.Preco))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    var atualizado = _repo.UpdatePreco(produto.IdProduto, dlg.NovoPreco);
                    if (atualizado != null)
                    {
                        produto.Preco = atualizado.Preco;
                        grid.Refresh();
                        AtualizarResumo();
                    }
                }
            }
        }

        // Botão "Adicionar Produto" (usa seus TextBoxes)
        private void btnAdicionar_Click(object sender, EventArgs e)
        {
            var cultura = CultureInfo.GetCultureInfo("pt-BR");

            string nome = (txtProduto?.Text ?? "").Trim();
            string precoTexto = (preco?.Text ?? "").Trim();
            string qtdTexto = (txtQtd?.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(nome))
            {
                MessageBox.Show("Informe o nome do produto.", "Adicionar",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtProduto?.Focus();
                return;
            }
            if (!decimal.TryParse(precoTexto, NumberStyles.Currency, cultura, out decimal valor) || valor < 0)
            {
                MessageBox.Show("Preço inválido. Use o formato 999,99.", "Adicionar",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                preco?.Focus();
                return;
            }
            if (!int.TryParse(qtdTexto, NumberStyles.Integer, cultura, out int quantidade) || quantidade < 0)
            {
                MessageBox.Show("Quantidade inválida. Use um inteiro (≥ 0).", "Adicionar",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtQtd?.Focus();
                return;
            }

            // Upsert por nome no banco
            var ret = _repo.AddOrUpdateByName(nome, valor, quantidade);

            // Atualiza o BindingList
            var existente = _dados.FirstOrDefault(p => p.IdProduto == ret.IdProduto);
            if (existente != null)
            {
                existente.Nome = ret.Nome;
                existente.Preco = ret.Preco;
                existente.Quantidade = ret.Quantidade;
            }
            else
            {
                _dados.Add(ret);
            }

            grid.Refresh();
            AtualizarResumo();

            // Limpa campos
            txtProduto.Clear();
            preco.Clear();
            txtQtd.Clear();
            txtProduto.Focus();

            // Seleciona a linha inserida/atualizada
            var idx = _dados.IndexOf(_dados.First(p => p.IdProduto == ret.IdProduto));
            grid.ClearSelection();
            if (idx >= 0 && idx < grid.Rows.Count)
            {
                grid.Rows[idx].Selected = true;
                grid.FirstDisplayedScrollingRowIndex = idx;
            }
        }

        // Desenho dos botões +/–
        private void Grid_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0) return;

            bool isPlus = e.ColumnIndex == COL_PLUS;
            bool isMinus = e.ColumnIndex == COL_MINUS;
            if (!isPlus && !isMinus) return;

            e.PaintBackground(e.ClipBounds, true);
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            var r = e.CellBounds;
            int size = Math.Min(r.Width, r.Height) - 14;
            var circle = new Rectangle(
                r.X + (r.Width - size) / 2,
                r.Y + (r.Height - size) / 2,
                size, size);

            using (var brush = new SolidBrush(Color.FromArgb(33, 118, 255)))
                g.FillEllipse(brush, circle);

            using (var pen = new Pen(Color.White, 2.2f))
            {
                // traço horizontal
                g.DrawLine(pen, circle.Left + 6, circle.Top + circle.Height / 2,
                                circle.Right - 6, circle.Top + circle.Height / 2);

                // traço vertical (apenas +)
                if (isPlus)
                {
                    g.DrawLine(pen, circle.Left + circle.Width / 2, circle.Top + 6,
                                    circle.Left + circle.Width / 2, circle.Bottom - 6);
                }
            }

            e.Handled = true;
        }

        // (Opcional) se quiser fazer algo no Load do Form:
        private void Index_Load(object sender, EventArgs e)
        {
            // vazio
        }
    }
    public class Produto : INotifyPropertyChanged
    {
        private int _idProduto;
        private string _nome;
        private decimal _preco;
        private int _quantidade;

        public int IdProduto { get => _idProduto; set { _idProduto = value; OnChanged(nameof(IdProduto)); } }
        public string Nome { get => _nome; set { _nome = value; OnChanged(nameof(Nome)); } }
        public decimal Preco { get => _preco; set { _preco = value; OnChanged(nameof(Preco)); } }
        public int Quantidade { get => _quantidade; set { _quantidade = value; OnChanged(nameof(Quantidade)); } }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnChanged(string p) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(p));
    }
}

