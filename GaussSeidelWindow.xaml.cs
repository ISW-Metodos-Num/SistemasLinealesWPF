using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace SistemasLinealesWPF
{
    /// <summary>
    /// Lógica de interacción para GaussSeidelWindow.xaml
    /// </summary>
    public partial class GaussSeidelWindow : Window
    {

        private DataTable? _aug;
        private DataTable? _iterTable;
        public GaussSeidelWindow()
        {
            InitializeComponent();
        }

        private void btnCrear_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtN.Text, out int n) || n <= 0)
            {
                MessageBox.Show("n invalido we");
                return;
            }
            _aug = CrearTablaAumentada(n);
            gridAug.ItemsSource = _aug.DefaultView;

            gridIter.ItemsSource = null;
            txtSol.Clear();
        }
        private void btnEjemplo_Click(object sender, RoutedEventArgs e)
        {
            
            txtN.Text = "3";
            _aug = CrearTablaAumentada(3);
            gridAug.ItemsSource = _aug.DefaultView;

            LlenaFila(0, 10, 2, -1, 11);
            LlenaFila(1, -2, 10, -1, 10);
            LlenaFila(2, -1, 2, 10, 10);

            txtTol.Text = "0.001"; 
            txtIter.Text = "50";
        }

        private void btnResolver_Click(object sender, RoutedEventArgs e)
        {
            if (!TryLeerAugmented(out double[,] A, out double[] b, out int n)) return;

            if(!double.TryParse(txtTol.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double tol) || tol <= 0)
            {
                MessageBox.Show("eaMax invalido");
                return;
            }

            if (!int.TryParse(txtIter.Text, out int iterMax) || iterMax <= 0)
            {
                MessageBox.Show("iterMax invalido");
                return;
            }

            try
            {
                var (X, table) = GaussSeidel(A, b, tol, iterMax);
                _iterTable = table;
                gridIter.ItemsSource = _iterTable.DefaultView;

                var sb = new StringBuilder();
                sb.AppendLine("La solucion es:");
                for (int i = 0; i < X.Length; i++)
                {
                    sb.AppendLine($"x{i + 1} = {X[i].ToString("F4",CultureInfo.InvariantCulture)}");
                    txtSol.Text = sb.ToString();
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Error en seidel");
            }


        }
        //core
        private (double[] X, DataTable Iter) GaussSeidel(double[,] A, double[] b, double tol, int iterMax)
        {
            int n = A.GetLength(0);
            // Chequeo básico de pivotes no nulos (si 0, intenta swap simple)
            for (int i = 0; i < n; i++)
            {
                if (Math.Abs(A[i, i]) < 1e-15)
                {
                    int p = -1;
                    for (int r = i + 1; r < n; r++)
                        if (Math.Abs(A[r, i]) > 1e-15) { p = r; break; }
                    if (p == -1)
                        throw new InvalidOperationException($"Pivote A[{i + 1},{i + 1}] ≈ 0. Reordena ecuaciones para diagonal no nula.");
                    SwapRows(A, b, i, p);
                }
            }

            // Tabla de iteraciones dinámica: X1..Xn, E1..En
            var table = new DataTable();
            for (int j = 0; j < n; j++) table.Columns.Add($"X{j + 1}", typeof(double));
            for (int j = 0; j < n; j++) table.Columns.Add($"ε{j + 1}", typeof(double));

            var xOld = new double[n]; // arranque en 0 (puedes cambiarlo si quieres)
            var xNew = new double[n];
            var err = new double[n];

            // Fila k=0 (x=0, ε=1)
            var row0 = table.NewRow();
            for (int j = 0; j < n; j++) row0[j] = 0.0;
            for (int j = 0; j < n; j++) row0[n + j] = 1.0;
            table.Rows.Add(row0);

            for (int k = 1; k <= iterMax; k++)
            {
                // Computa xNew
                for (int i = 0; i < n; i++)
                {
                    double sum = 0.0;
                    for (int j = 0; j < n; j++)
                    {
                        if (j == i) continue;
                        // Usa valores más recientes (Gauss-Seidel)
                        sum += A[i, j] * (j < i ? xNew[j] : xOld[j]);
                    }
                    xNew[i] = (b[i] - sum) / A[i, i];
                }

                // Errores relativos aproximados por componente
                double maxE = 0.0;
                for (int i = 0; i < n; i++)
                {
                    double denom = Math.Abs(xNew[i]);
                    err[i] = denom > 0 ? Math.Abs((xNew[i] - xOld[i]) / xNew[i]) : Math.Abs(xNew[i] - xOld[i]);
                    if (err[i] > maxE) maxE = err[i];
                }

                // Registrar fila
                var row = table.NewRow();
                for (int j = 0; j < n; j++) row[j] = Math.Round(xNew[j], 4);
                for (int j = 0; j < n; j++) row[n + j] = Math.Round(err[j], 4);
                table.Rows.Add(row);

                // Criterio de paro
                if (maxE < tol) break;

                // Avanza
                Array.Copy(xNew, xOld, n);
            }

            // Resultado final (último xNew)
            return (xNew, table);
        }




        //utilidades
        private DataTable CrearTablaAumentada(int n)
        {
            var dt = new DataTable();
            for (int j = 0; j < n; j++) dt.Columns.Add($"x{j + 1}", typeof(double));
            dt.Columns.Add("b", typeof(double));
            for (int i = 0; i < n; i++)
            {
                var r = dt.NewRow();
                for (int j = 0; j < n + 1; j++) r[j] = 0.0;
                dt.Rows.Add(r);
            }
            return dt;
        }

        private void LlenaFila(int i, params double[] v)
        {
            if (_aug == null) return;
            for (int j = 0; j < v.Length; j++) _aug.Rows[i][j] = v[j];
        }

        private bool TryLeerAugmented(out double[,] A, out double[] b, out int n)
        {
            A = default!;
            b = default!;
            n = 0;

            gridAug.CommitEdit();
            gridAug.CommitEdit();

            if (_aug == null || _aug.Rows.Count == 0)
            {
                MessageBox.Show("Primero crea [A|b].");
                return false;
            }

            n = _aug.Rows.Count;
            if (_aug.Columns.Count != n + 1)
            {
                MessageBox.Show("La tabla debe ser n x (n+1).");
                return false;
            }

            A = new double[n, n];
            b = new double[n];

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    if (!TryGetDouble(_aug.Rows[i][j], out double val))
                    {
                        MessageBox.Show($"Valor inválido en fila {i + 1}, columna x{j + 1}.");
                        return false;
                    }
                    A[i, j] = val;
                }

                if (!TryGetDouble(_aug.Rows[i][n], out double rhs))
                {
                    MessageBox.Show($"Valor inválido en fila {i + 1}, columna b.");
                    return false;
                }
                b[i] = rhs;
            }
            return true;
        }

        private static bool TryGetDouble(object? o, out double value)
        {
            if (o == null) { value = 0; return false; }
            var s = o.ToString()?.Trim() ?? "";
            s = s.Replace(',', '.');
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static void SwapRows(double[,] A, double[] b, int r1, int r2)
        {
            int n = A.GetLength(1);
            for (int j = 0; j < n; j++)
                (A[r1, j], A[r2, j]) = (A[r2, j], A[r1, j]);
            (b[r1], b[r2]) = (b[r2], b[r1]);
        }

    }
}
