using System.Data;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Accord.Math; 
using MathNet.Numerics.LinearAlgebra; 


namespace SistemasLinealesWPF;


public partial class MainWindow : Window
{
    private DataTable? _tablaAug; // Tabla para la matriz aumentada

    public MainWindow()
    {
        InitializeComponent();
    }


    //====== Botones ======
    private void btnCrear_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(txtN.Text, out int n) || n <= 0)
        {
            MessageBox.Show("n inválido.");
            return;
        }
        _tablaAug = CrearTablaAumentada(n);
        grid.ItemsSource = _tablaAug.DefaultView;
        txtSalida.Clear();
        Imprimir($"Matriz aumentada creada: {n} x {n + 1} (última columna es b).");
    }

    private void btnGauss_Click(object sender, RoutedEventArgs e)
    {
        if (!TryLeerAugmented(out double[,] A, out double[] b))
            return;


        try
        {
            var x = LibrarySolvers.GaussPivot_Library(A, b);
            Imprimir("Solución por Gauss con pivoteo:");
            for (int i = 0; i < x.Length; i++)
                Imprimir($"x{i + 1} = {x[i].ToString("F4",CultureInfo.InvariantCulture)}");
        }
        catch (Exception ex)
        {
            MessageBox.Show("Error durante Gauss: " + ex.Message);
        }
    }
    private void btnGaussJordan_Click(object sender, RoutedEventArgs e)
    {
        if (!TryLeerAugmented(out double[,] A, out double[] b)) return;

        try
        {
            var (x, R) = LibrarySolvers.GaussJordanPivot_Library(A, b); // Accord RREF
            Imprimir("Solución por Gauss-Jordan con pivoteo:");
            Imprimir(FormatMatrix(R));
            Imprimir("Solución (4 decimales):");
            for (int i = 0; i < x.Length; i++)
                Imprimir($"x{i + 1} = {x[i].ToString("F4", CultureInfo.InvariantCulture)}");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Error");
        }


    }
    private void btnLimpiar_Click(object sender, RoutedEventArgs e) => txtSalida.Clear();



    // ---------- Helpers UI ----------
    private DataTable CrearTablaAumentada(int n)
    {
        var dt = new DataTable();
        for (int j = 0; j < n; j++) dt.Columns.Add($"x{j + 1}", typeof(double));
        dt.Columns.Add("b", typeof(double));

        for (int i = 0; i < n; i++)
        {
            var row = dt.NewRow();
            for (int j = 0; j < n + 1; j++) row[j] = 0.0;
            dt.Rows.Add(row);
        }
        return dt;
    }

    private bool TryLeerAugmented(out double[,] A, out double[] b)
    {
        A = default!;
        b = default!;

        
        grid.CommitEdit();
        grid.CommitEdit();

        if (_tablaAug == null || _tablaAug.Rows.Count == 0)
        {
            MessageBox.Show("Primero crea la matriz aumentada.");
            return false;
        }

        int n = _tablaAug.Rows.Count;
        if (_tablaAug.Columns.Count != n + 1)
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
                if (!TryGetDouble(_tablaAug.Rows[i][j], out double val))
                {
                    MessageBox.Show($"Valor invalido en fila {i + 1}, columna x{j + 1}.");
                    return false;
                }
                A[i, j] = val;
            }

            if (!TryGetDouble(_tablaAug.Rows[i][n], out double rhs))
            {
                MessageBox.Show($"Valor invalido en fila {i + 1}, columna b.");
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
        s = s.Replace(',', '.'); // acepta coma o punto segun
        return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private void Imprimir(string s)
    {
        txtSalida.AppendText(s + Environment.NewLine);
        txtSalida.ScrollToEnd();
    }

    private static string FormatMatrix(double[,] M)
    {
        var sb = new StringBuilder();
        int r = M.GetLength(0);
        int c = M.GetLength(1);
        int split = c - 1; 

        for (int i = 0; i < r; i++)
        {
            sb.Append("| ");
            for (int j = 0; j < c; j++)
            {
                sb.Append(M[i, j].ToString("F4", CultureInfo.InvariantCulture).PadLeft(12));
                if (j == split - 1) sb.Append(" || "); else sb.Append(" ");
            }
            sb.AppendLine("|");
        }
        return sb.ToString();
    }
    private void AseguraTabla(int n)
    {
        if (_tablaAug == null || _tablaAug.Rows.Count != n || _tablaAug.Columns.Count != n + 1)
        {
            txtN.Text = n.ToString();
            _tablaAug = CrearTablaAumentada(n);
            grid.ItemsSource = _tablaAug.DefaultView;
        }
    }
    private void LlenaFila(int i, params double[] valores)
    {
        
        for (int j = 0; j < valores.Length; j++)
            _tablaAug.Rows[i][j] = valores[j];
    }


    private void btnSeidel_Click(object sender, RoutedEventArgs e)
    {
        var w = new GaussSeidelWindow();
        { 
        
        w.Owner = this;
        }
        w.ShowDialog();
    }

    private void btnEj1_Click(object sender, RoutedEventArgs e)
    {
        AseguraTabla(3);
        LlenaFila(0, 3, 4, 3, 10);
        LlenaFila(1, 1, 5, -1, 7);
        LlenaFila(2, 6, 3, 7, 15);
        Imprimir("Ejemplo 1 cargado we");
    }

    private void btnEj2_Click(object sender, RoutedEventArgs e)
    {
        AseguraTabla(3);
        LlenaFila(0, 3, 2, -5, 0);
        LlenaFila(1, 2, -3, 1, 0);
        LlenaFila(2, 1, 4, -1, 4);
        Imprimir("Ejemplo 2 cargado we");
    }
}