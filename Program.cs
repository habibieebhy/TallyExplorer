using System;
using System.Data.Odbc;
using System.Collections.Generic;

namespace TallyExplorer
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.Clear();
            Console.WriteLine("=================================================");
            Console.WriteLine("    JSB/JUD TALLY VAULT NAVIGATOR TERMINAL       ");
            Console.WriteLine("=================================================\n");

            string connectionString = "DSN=TallyODBC64_9000;";

            using (OdbcConnection conn = new OdbcConnection(connectionString))
            {
                try
                {
                    Console.WriteLine("[*] Establishing uplink to Port 9000...");
                    conn.Open();
                    Console.WriteLine("[+] Connection Established!\n");

                    // COMPANY SELECTION
                    List<string> companies = new List<string>();
                    using (OdbcCommand cmd = new OdbcCommand("SELECT $Name FROM Company", conn))
                    {
                        using (OdbcDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                companies.Add(reader[0].ToString());
                            }
                        }
                    }

                    if (companies.Count == 0)
                    {
                        Console.WriteLine("[-] No active companies found.");
                        Console.ReadLine();
                        return;
                    }

                    // Forcing selection of the first company found (to bypass the ghost JSB issue)
                    // If you want to switch to JUD, make sure JUD is the ONLY company open in Tally!
                    string targetCompany = companies[0];
                    Console.WriteLine($"\n[+] Target Locked: {targetCompany}");

                    // THE INFINITE NAVIGATION LOOP
                    bool isRunning = true;
                    while (isRunning)
                    {
                        Console.WriteLine("\n=================================================");
                        Console.WriteLine("                MAIN EXTRACTION MENU             ");
                        Console.WriteLine("=================================================");
                        Console.WriteLine("  [1] Accounting Masters (Ledgers, Banks, Parties)");
                        Console.WriteLine("  [2] Inventory Masters (Cement Types, Raw Materials)");
                        Console.WriteLine("  [3] Financial Transactions (Day Book / P&L Data)");
                        Console.WriteLine("  [4] Inventory Movement (Stock Summaries / Quantities)");
                        Console.WriteLine("  [9] Exit Navigator");
                        Console.WriteLine("=================================================");
                        Console.Write("Enter your command: ");
                        
                        string choice = Console.ReadLine();
                        Console.Clear();

                        switch (choice)
                        {
                            case "1":
                                ExecuteQuery(conn, "ACCOUNTING MASTERS", "SELECT $Name, $Parent FROM Ledger");
                                break;
                            case "2":
                                ExecuteQuery(conn, "INVENTORY MASTERS", "SELECT $Name, $BaseUnits FROM StockItem");
                                break;
                            case "3":
                                ExecuteQuery(conn, "FINANCIAL TRANSACTIONS (DAY BOOK)", "SELECT $Date, $VoucherTypeName, $PartyLedgerName, $Amount FROM Voucher");
                                break;
                            case "4":
                                ExecuteQuery(conn, "INVENTORY MOVEMENT", "SELECT $Date, $VoucherTypeName, $StockItemName, $BilledQty, $Rate FROM InventoryEntry");
                                break;
                            case "9":
                                isRunning = false;
                                Console.WriteLine("\nLogging out of Tally Vault...");
                                break;
                            default:
                                Console.WriteLine("\n[-] Invalid command. Try again.");
                                break;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("\n[-] CRITICAL FAILURE: " + ex.Message);
                }
            }

            Console.WriteLine("\nPress ENTER to close terminal...");
            Console.ReadLine();
        }

        // --- THE UNIVERSAL EXTRACTION ENGINE ---
        // This function handles EVERY query you pass it and formats it beautifully.
        static void ExecuteQuery(OdbcConnection conn, string title, string query)
        {
            Console.WriteLine($"\n>>> DOWNLOADING: {title} <<<");
            Console.WriteLine($"[QUERY Executed: {query}]\n");
            
            using (OdbcCommand cmd = new OdbcCommand(query, conn))
            {
                using (OdbcDataReader reader = cmd.ExecuteReader())
                {
                    int columns = reader.FieldCount;
                    int count = 0;

                    // Read up to 30 rows
                    while (reader.Read() && count < 30) 
                    {
                        string rowOutput = "";
                        for (int i = 0; i < columns; i++)
                        {
                            string rawData = reader[i]?.ToString() ?? "N/A";
                            // Truncate long strings to keep the terminal looking clean
                            if (rawData.Length > 20) rawData = rawData.Substring(0, 17) + "...";
                            
                            // Format columns
                            rowOutput += String.Format("{0,-22} | ", rawData);
                        }
                        
                        Console.WriteLine(rowOutput);
                        count++;
                    }
                    Console.WriteLine($"\n... [Showing top {count} records. Press ENTER to return to Main Menu] ...");
                    Console.ReadLine();
                    Console.Clear();
                }
            }
        }
    }
}