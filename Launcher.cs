using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;

class Program
{
    // CONFIG: ajuste a URL base do Vercel (sem barra no final)
    static string BASE_URL = "https://intaladorpadraosi.vercel.app";

    // Senhas por tipo de cliente (exemplo)
    static string SENHA_NFSE = "nfse123";
    static string SENHA_PADRAO = "padrao123";

    static void Main()
    {
        try
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            Console.Title = "Launcher de Atualizacao";
            Console.Clear();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("========================================");
            Console.WriteLine("        LAUNCHER DE ATUALIZACAO         ");
            Console.WriteLine("========================================");
            Console.ResetColor();
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("  Selecione o tipo de cliente:");
            Console.ResetColor();
            Console.WriteLine("    [1] Cliente padrao");
            Console.WriteLine("    [2] Cliente NFSe");
            Console.WriteLine();
            Console.Write("  Sua escolha (1 ou 2): ");
            string tipo = (Console.ReadLine() ?? "").Trim();

            string pastaRemota;
            string senhaEsperada;
            List<string> arquivos = new List<string>();

            if (tipo == "1")
            {
                pastaRemota = "cliente-padrao";
                senhaEsperada = SENHA_PADRAO;
                arquivos.Add("Firebird-2.5.9.27139_0_x64.exe");
                arquivos.Add("Interface Backup 020620251500.exe");
                arquivos.Add("Interface 1.0 251120261600.exe");
            }
            else if (tipo == "2")
            {
                pastaRemota = "cliente-nfse";
                senhaEsperada = SENHA_NFSE;
                arquivos.Add("setup_nfse_dependencies_tecnoaccount_2.1.84.7853.exe");
                arquivos.Add("Firebird-2.5.9.27139_0_x64.exe");
                arquivos.Add("Interface Backup 020620251500.exe");
                arquivos.Add("Interface 1.0 251120261600.exe");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\n  Tipo invalido.");
                Console.ResetColor();
                Pause();
                return;
            }

            Console.Write("\n  Digite a senha: ");
            string senha = ReadPassword();
            if (senha != senhaEsperada)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("\n  Senha incorreta.");
                Console.ResetColor();
                Pause();
                return;
            }

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("  Arquivos que serao baixados e executados:");
            Console.ResetColor();
            foreach (var f in arquivos) Console.WriteLine("    - " + f);
            Console.WriteLine();
            Console.Write("  Deseja criar a pasta C:\\interface\\Utilitarios e baixar arquivos de Utilitarios? (S/N) [N]: ");
            string confUtil = (Console.ReadLine() ?? "").Trim().ToUpper();
            bool baixarUtilitarios = (confUtil == "S" || confUtil == "SIM" || confUtil == "Y");
            List<string> arquivosUtilitarios = new List<string>();
            if (baixarUtilitarios)
            {
                try
                {
                    Directory.CreateDirectory(@"C:\interface\Utilitarios");
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("  Pasta C:\\interface\\Utilitarios criada/verificada.");
                    arquivosUtilitarios.Add("Ibexpert.exe");
                    arquivosUtilitarios.Add("SetupFBRecovery.exe");
                    arquivosUtilitarios.Add("teste.txt");
                    Console.ResetColor();
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("  Erro ao criar pasta: " + ex.Message);
                    Console.ResetColor();
                }
                // Adicione aqui os nomes dos arquivos que estao em /utilitarios/ no site
                // arquivosUtilitarios.Add("arquivo1.exe");
            }
            Console.WriteLine();
            Console.Write("  Deseja continuar com a instalacao dos programas? (S/N) [S]: ");
            string conf = (Console.ReadLine() ?? "").Trim().ToUpper();
            if (conf == "N" || conf == "NAO" || conf == "NÃO")
            {
                Console.ForegroundColor = ConsoleColor.DarkYellow;
                Console.WriteLine("\n  Operacao cancelada.");
                Console.ResetColor();
                Pause();
                return;
            }

            string tempDir = Path.Combine(Path.GetTempPath(), "launcher_atualizacao");
            Directory.CreateDirectory(tempDir);

            using (WebClient wc = new WebClient())
            {
                foreach (var arquivo in arquivos)
                {
                    string url2 = BASE_URL.TrimEnd('/') + "/" + pastaRemota + "/" + arquivo.Replace(" ", "%20");
                    string dest = Path.Combine(tempDir, arquivo);
                    Console.WriteLine("Baixando: " + arquivo + " ...");
                    try
                    {
                        wc.DownloadFile(url2, dest);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Erro ao baixar " + arquivo + ": " + ex.Message);
                        Pause();
                        return;
                    }
                }
                if (baixarUtilitarios && arquivosUtilitarios.Count > 0)
                {
                    foreach (var arquivo in arquivosUtilitarios)
                    {
                        string url2 = BASE_URL.TrimEnd('/') + "/" + "utilitarios" + "/" + arquivo.Replace(" ", "%20");
                        string dest = Path.Combine(@"C:\interface\Utilitarios", arquivo);
                        Console.WriteLine("Baixando (utilitarios): " + arquivo + " ...");
                        try
                        {
                            wc.DownloadFile(url2, dest);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Erro ao baixar " + arquivo + ": " + ex.Message);
                        }
                    }
                }
                else if (baixarUtilitarios && arquivosUtilitarios.Count == 0)
                {
                    Console.WriteLine("Nenhum arquivo de utilitarios configurado no Launcher.");
                }
            }

            Console.WriteLine();
            Console.WriteLine("Downloads concluidos. Executando instaladores...");
            foreach (var arquivo in arquivos)
            {
                string dest = Path.Combine(tempDir, arquivo);
                Console.WriteLine("Executando: " + arquivo);
                try
                {
                    string args;
                    string fileName = dest;
                    bool useShell = true;

                    if (arquivo.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))
                    {
                        fileName = "msiexec";
                        args = "/i \"" + dest + "\" /qn /norestart";
                        useShell = false;
                    }
                    else
                    {
                        // Tentativa silenciosa comum (Inno Setup / NSIS variam). Ajuste se necessario.
                        args = "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-";
                    }

                    var psi = new ProcessStartInfo
                    {
                        FileName = fileName,
                        Arguments = args,
                        UseShellExecute = useShell,
                        Verb = "runas"
                    };
                    var p = Process.Start(psi);
                    if (p != null) p.WaitForExit();
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Erro ao executar " + arquivo + ": " + ex.Message);
                }
            }

            Console.WriteLine("Concluido.");
            Pause();
        }
        catch (Exception e)
        {
            Console.WriteLine("Erro: " + e.Message);
            Pause();
        }
    }

    static string ReadPassword()
    {
        var sb = new System.Text.StringBuilder();
        ConsoleKeyInfo key;
        while (true)
        {
            key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter) { Console.WriteLine(); break; }
            if (key.Key == ConsoleKey.Backspace && sb.Length > 0) { sb.Length--; Console.Write("\b \b"); continue; }
            if (!char.IsControl(key.KeyChar)) { sb.Append(key.KeyChar); Console.Write("*"); }
        }
        return sb.ToString();
    }

    static void Pause()
    {
        Console.WriteLine("Pressione Enter para sair...");
        Console.ReadLine();
    }
}
