using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace AquaBill.Tests
{
    public sealed class TestFailureException : Exception
    {
        public TestFailureException(string message) : base(message) { }
    }

    public static class Assert
    {
        public static void IsTrue(bool condition, string message = "Expected true.")
        {
            if (!condition) throw new TestFailureException(message);
        }

        public static void IsFalse(bool condition, string message = "Expected false.")
        {
            if (condition) throw new TestFailureException(message);
        }

        public static void AreEqual<T>(T expected, T actual, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new TestFailureException(string.Format("{0}Expected <{1}>, Actual <{2}>.",
                    string.IsNullOrEmpty(message) ? "" : message + " | ", expected, actual));
            }
        }

        public static void IsNotNull(object obj, string message = "Expected non-null.")
        {
            if (obj == null) throw new TestFailureException(message);
        }

        public static void IsNull(object obj, string message = "Expected null.")
        {
            if (obj != null) throw new TestFailureException(message);
        }

        public static TException Throws<TException>(Action action, string message = null) where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                throw new TestFailureException(string.Format("{0}Expected exception {1}, got {2}: {3}",
                    string.IsNullOrEmpty(message) ? "" : message + " | ", typeof(TException).Name, ex.GetType().Name, ex.Message));
            }
            throw new TestFailureException(string.Format("{0}Expected exception {1}, but no exception was thrown.",
                string.IsNullOrEmpty(message) ? "" : message + " | ", typeof(TException).Name));
        }
    }

    public sealed class TestRunner
    {
        private readonly List<Tuple<string, Action>> _cases = new List<Tuple<string, Action>>();

        public void Add(string name, Action body)
        {
            _cases.Add(Tuple.Create(name, body));
        }

        public int RunAll()
        {
            int passed = 0;
            int failed = 0;
            Stopwatch sw = Stopwatch.StartNew();

            foreach (Tuple<string, Action> tc in _cases)
            {
                Stopwatch one = Stopwatch.StartNew();
                try
                {
                    tc.Item2();
                    one.Stop();
                    passed++;
                    Console.WriteLine("  [PASS] {0} ({1} ms)", tc.Item1, one.ElapsedMilliseconds);
                }
                catch (Exception ex)
                {
                    one.Stop();
                    failed++;
                    Console.WriteLine("  [FAIL] {0} ({1} ms): {2}", tc.Item1, one.ElapsedMilliseconds, ex.Message);
                }
            }

            sw.Stop();
            Console.WriteLine();
            Console.WriteLine("==== KẾT QUẢ KIỂM THỬ: {0} PASS | {1} FAIL | TỔNG {2} ({3} ms) ====",
                passed, failed, _cases.Count, sw.ElapsedMilliseconds);
            return failed == 0 ? 0 : 1;
        }
    }
}
