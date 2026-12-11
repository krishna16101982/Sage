using SageCommonLib.CompanyApi;
using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace SageUserApi
{
    public class Program
    {
        private const string DefaultPort = "5090";

        /// <summary>
        /// Entry point. Optional argument: --port=NNNNN (same convention as the Admin API, used by run.sh / Docker).
        /// </summary>
        public static void Main(string[] _args)
        {
            string _serverPort = DefaultPort;
            if (_args.Length > 0)
            {
                string[] _split = _args[0].Split('=');
                if (_split.Length == 2 && _split[0].Trim().ToLower() == "--port")
                {
                    string _port = _split[1].Trim();
                    if (_port.Length > 0 && _port.Length < 6 && _port.All(char.IsDigit)) _serverPort = _port;
                }
            }
            BuildHostBuilder(_args, _serverPort).Build().Run();
        }

        /// <summary>Host builder discovered by WebApplicationFactory in integration tests.</summary>
        public static IHostBuilder CreateHostBuilder(string[] _args) => BuildHostBuilder(_args, DefaultPort);

        public static IHostBuilder BuildHostBuilder(string[] _args, string _serverPort)
        {
            return Host.CreateDefaultBuilder(_args)
                .ConfigureAppConfiguration((_context, _config) =>
                {
                    // Optional, git-ignored file for machine-specific secrets (connection string, JWT key).
                    _config.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
                    // The i2k2 company API's pages and tokens (git-ignored companyapi-endpoints.json).
                    _config.AddSageCompanyApiEndpoints();
                    _config.AddEnvironmentVariables();
                })
                .UseSerilog()
                .ConfigureWebHostDefaults(_webBuilder =>
                {
                    // No UseKestrel(): the defaults pick Kestrel when run on its own and the IIS in-process server when
                    // hosted in IIS (forcing Kestrel makes IIS fail with 500.30). The port is only used when run on its own.
                    _webBuilder.UseStartup<Startup>().UseUrls($"http://*:{_serverPort}");
                });
        }
    }
}
