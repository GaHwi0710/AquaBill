using System;
using System.Text;

namespace AquaBill.Tests
{
    internal static class Program
    {
        private static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("==== BỘ KIỂM THỬ TỰ ĐỘNG AQUABILL ====");

            TestRunner runner = new TestRunner();
            UnitTests.Register(runner);
            SqlIntegrationTests.Register(runner);

            return runner.RunAll();
        }
    }
}
