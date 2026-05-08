using System;
using System.Data;
using System.Data.Odbc;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace TallyExplorer
{
    class Program
    {
        // =====================================================================
        // SKELETON: Main Application Entry Point
        // PURPOSE: Initializes ODBC connection, handles target company selection, 
        //          and drives the main navigation menu loop for the terminal.
        // =====================================================================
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
                        Console.WriteLine("  [5] SYSTEM RECON & SAFE DUMP (TDL Discovery)");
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
                            case "5":
                                RunDynamicDiscovery(conn);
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

        // =====================================================================
        // SKELETON: The Universal Extraction Engine
        // PURPOSE: Handles standard hardcoded queries and formats the output 
        //          beautifully into the terminal for quick data checks.
        // =====================================================================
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

                    while (reader.Read() && count < 30) 
                    {
                        string rowOutput = "";
                        for (int i = 0; i < columns; i++)
                        {
                            string rawData = reader[i]?.ToString() ?? "N/A";
                            if (rawData.Length > 20) rawData = rawData.Substring(0, 17) + "...";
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

        // =====================================================================
        // SKELETON: TDL Dynamic Discovery & Safe Extraction Engine
        // PURPOSE: Uses GetSchema to map available tables, dynamically iterates 
        //          columns, isolates field-level TDL errors with try/catch, 
        //          throttles the connection, and streams results to a CSV log.
        // =====================================================================
        static void RunDynamicDiscovery(OdbcConnection conn)
        {
            Console.WriteLine("=================================================");
            Console.WriteLine("          DYNAMIC TDL DISCOVERY MODULE           ");
            Console.WriteLine("=================================================\n");
            Console.WriteLine("[*] Scanning ODBC Schema for exposed tables...\n");

            List<string> exposedTables = new List<string>();

            // Step 1: Map the Exposed TDL Tables
            try
            {
                DataTable schemaTable = conn.GetSchema("Tables");
                foreach (DataRow row in schemaTable.Rows)
                {
                    string tableName = row["TABLE_NAME"].ToString();
                    exposedTables.Add(tableName);
                    Console.WriteLine($"[+] Discovered Table: {tableName}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[-] Schema Extraction Failed: {ex.Message}");
                Console.ReadLine();
                return;
            }

            Console.WriteLine("\n=================================================");
            Console.Write("Enter the exact name of the table to dump (or 'exit'): ");
            string targetTable = Console.ReadLine();

            if (string.IsNullOrEmpty(targetTable) || targetTable.ToLower() == "exit") return;

            string logFilePath = $"{targetTable}_Dump_{DateTime.Now.ToString("yyyyMMdd_HHmmss")}.csv";
            
            Console.WriteLine($"\n[*] Initiating Deep Dump for [{targetTable}]...");
            Console.WriteLine($"[*] Destination: {logFilePath}");

            try
            {
                using (OdbcCommand cmd = new OdbcCommand($"SELECT * FROM {targetTable}", conn))
                using (OdbcDataReader reader = cmd.ExecuteReader())
                using (StreamWriter writer = new StreamWriter(logFilePath))
                {
                    int fieldCount = reader.FieldCount;
                    string[] headers = new string[fieldCount];

                    // Step 2: Verify Column Availability dynamically
                    for (int i = 0; i < fieldCount; i++)
                    {
                        headers[i] = reader.GetName(i);
                    }
                    
                    // Write CSV Header
                    writer.WriteLine(string.Join(",", headers));
                    Console.WriteLine($"[+] Mapped {fieldCount} columns. Commencing Row-by-Row extraction...\n");

                    int rowCount = 0;

                    // Step 3: Implement a "Row-by-Row" Dump
                    while (reader.Read())
                    {
                        string[] rowData = new string[fieldCount];

                        for (int i = 0; i < fieldCount; i++)
                        {
                            // Step 4: Try-Catch per Field to isolate TDL errors
                            try
                            {
                                string cellValue = reader.GetValue(i)?.ToString() ?? "";
                                // Clean up commas and newlines for safe CSV logging
                                cellValue = cellValue.Replace("\r", "").Replace("\n", " ").Replace(",", ";");
                                rowData[i] = $"\"{cellValue}\""; 
                            }
                            catch
                            {
                                rowData[i] = "\"TDL_ERROR\""; // Mark the broken field without crashing the app
                            }
                        }

                        // Step 5: Log to File
                        writer.WriteLine(string.Join(",", rowData));
                        rowCount++;

                        if (rowCount % 10 == 0)
                        {
                            Console.Write($"\r[*] Extracted {rowCount} records safely...");
                        }

                        // Step 6: Insert a Throttle (Cooldown to keep connection alive)
                        Thread.Sleep(100); 
                    }

                    Console.WriteLine($"\n\n[+] DUMP COMPLETE! Successfully secured {rowCount} records.");
                    Console.WriteLine($"[+] File saved to: {Path.GetFullPath(logFilePath)}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[-] Dump aborted due to fatal table error: {ex.Message}");
            }

            Console.WriteLine("\nPress ENTER to return to Main Menu...");
            Console.ReadLine();
            Console.Clear();
        }
    }
}