using Accord.Math; 
using MathNet.Numerics.LinearAlgebra;

namespace SistemasLinealesWPF
{
    public static class LibrarySolvers
    {
        
        public static double[] GaussPivot_Library(double[,] A, double[] b)
        {
            var M = Matrix<double>.Build.DenseOfArray(A);
            var v = Vector<double>.Build.DenseOfArray(b);
            var x = M.Solve(v); 
            return x.ToArray();
        }

     
        public static (double[] x, double[,] RREF) GaussJordanPivot_Library(double[,] A, double[] b)
        {
            int n = A.GetLength(0);
            var Ab = new double[n, n + 1];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++) Ab[i, j] = A[i, j];
                Ab[i, n] = b[i];
            }

           
            var rref = new ReducedRowEchelonForm(Ab);
            double[,] R = rref.Result; 

            var x = new double[n];
            for (int i = 0; i < n; i++) x[i] = R[i, n];

            return (x, R);
        }
    }
}