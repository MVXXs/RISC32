using Risc32.Demo;
using System.Text;

Console.OutputEncoding = new UTF8Encoding(false);
return new DemoApplication(Console.In, Console.Error, Console.OpenStandardOutput()).Run(args);
