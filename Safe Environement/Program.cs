using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Collections.Generic;

class Program
{
    // Arrays to store file and department data centrally
    static readonly string[] files = { "BSIS.txt", "CHS.txt", "WFT.txt", "BPA.txt", "TECHVOC.txt" };
    static readonly string[] deptNames = { "BSIS", "CHS", "WFT", "BPA", "TECHVOC" };
    static readonly string[] fullDeptNames = { "BSIS DEPARTMENT", "BTVTED/CHS DEPARTMENT", "BTVTED/WFT DEPARTMENT", "BPA DEPARTMENT", "TECHVOC DEPARTMENT" };

    static void Main()
    {
        Console.CursorVisible = false;

        string[] mainOptions = { "Create Registration", "Retrieve Records", "Delete Records", "Exit System" };

        while (true)
        {
            int choice = RunInteractiveMenu(mainOptions, "MAIN MENU", true);

            switch (choice)
            {
                case 0: // Create
                    Console.Clear();
                    Console.CursorVisible = true;
                    Create();
                    Console.CursorVisible = false;
                    break;
                case 1: // Retrieve
                    RetrieveMenu();
                    break;
                case 2: // Delete
                    DeleteMenu();
                    break;
                case 3: // Exit
                    Console.Clear();
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine("\n  Closing System... Thank you for using SERMS!");
                    Thread.Sleep(1000);
                    Console.ResetColor();
                    return;
            }
        }
    }

    public static void Create()
    {
        double eventFee = 100;

        DrawHeader("CREATE NEW REGISTRATION", ConsoleColor.Green);

        Console.Write("  Please Select Event Name: ");
        string eventName = Console.ReadLine();

        Console.Write("  Please Select Event Date: ");
        string eventDate = Console.ReadLine();

        Console.Clear();
        DrawHeader("STUDENT INFORMATION", ConsoleColor.Yellow);
        Console.Write("  Enter Student Name: ");
        string studentName = Console.ReadLine();

        Console.CursorVisible = false;
        int deptIndex = RunInteractiveMenu(fullDeptNames, "SELECT DEPARTMENT");
        Console.CursorVisible = true;

        string department = fullDeptNames[deptIndex];
        string targetFile = files[deptIndex];

        Console.Clear();
        DrawHeader("PAYMENT DETAILS", ConsoleColor.Yellow);
        Console.WriteLine($"  EVENT FEE: Php {eventFee}\n");

        double payment = GetValidDouble("  Enter Student Payment: Php ");

        Console.Clear();

        string statusText = "";
        double change = 0;
        double balance = 0;

        // Generate a Unique Reference Number (e.g., TXN-0318-8492)
        Random rnd = new Random();
        string refNo = $"TXN-{DateTime.Now:MMdd}-{rnd.Next(1000, 9999)}";

        if (payment == eventFee)
        {
            DrawHeader("REGISTRATION SUCCESSFUL - FULL PAYMENT", ConsoleColor.Green);
            statusText = "Fully Paid";
        }
        else if (payment > eventFee)
        {
            change = payment - eventFee;
            DrawHeader("REGISTRATION SUCCESSFUL - OVERPAYMENT", ConsoleColor.Green);
            Console.WriteLine($"  Change: Php {change}");
            statusText = "Fully Paid";
        }
        else if (payment > 0 && payment < eventFee)
        {
            balance = eventFee - payment;
            DrawHeader("PARTIAL PAYMENT REGISTRATION", ConsoleColor.Yellow);
            Console.WriteLine($"  Balance: Php {balance}");
            statusText = "Partial";
        }
        else
        {
            DrawHeader("REGISTRATION FAILED", ConsoleColor.Red);
            Console.WriteLine("  Payment must be greater than 0. Registration cancelled.");
            Pause();
            return;
        }

        // --- OFFICIAL RECEIPT DISPLAY ---
        Console.WriteLine($"\n  Official Receipt:");
        Console.WriteLine($"  ---------------------------------");
        Console.WriteLine($"  Ref No:       {refNo}");
        Console.WriteLine($"  Student Name: {studentName}");
        Console.WriteLine($"  Department:   {deptNames[deptIndex]}");
        Console.WriteLine($"  Payment:      Php {payment}");
        Console.WriteLine($"  Status:       {statusText}");
        Console.WriteLine($"  ---------------------------------");

        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        // Save format strictly separated by '|' for easy table parsing later
        string entry = $"{refNo}|{timestamp}|{eventName}|{studentName}|Php {payment}|{statusText}";

        Console.WriteLine();
        ShowLoading("Saving record", ConsoleColor.Cyan);

        try
        {
            File.AppendAllText(targetFile, entry + Environment.NewLine);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n  SUCCESS: Data saved securely to {targetFile}");
            Console.ResetColor();
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n  ERROR: An error occurred while saving: {ex.Message}");
            Console.ResetColor();
        }

        Pause();
    }

    public static void RetrieveMenu()
    {
        string[] options = new string[deptNames.Length + 1];
        deptNames.CopyTo(options, 0);
        options[options.Length - 1] = "Back to Main Menu";

        while (true)
        {
            int choice = RunInteractiveMenu(options, "RETRIEVE RECORDS");

            if (choice == options.Length - 1) break; // Back option selected

            Console.Clear();
            ShowLoading("Fetching records", ConsoleColor.Cyan);
            Console.Clear();
            DisplayRecords(deptNames[choice], files[choice]);
            Pause();
        }
    }

    public static void DisplayRecords(string dept, string filepath)
    {
        DrawHeader($"{dept} DEPARTMENT RECORDS", ConsoleColor.Cyan);

        if (!File.Exists(filepath))
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  No {dept} department file found.");
            Console.ResetColor();
            return;
        }

        string[] lines = File.ReadAllLines(filepath);

        if (lines.Length == 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  No records found in {dept} department.");
            Console.ResetColor();
            return;
        }

        // 1. Setup Table Headers
        string[] headers = { "Ref No.", "Date & Time", "Event Name", "Student Name", "Payment", "Status" };
        int[] colWidths = new int[headers.Length];

        for (int i = 0; i < headers.Length; i++)
        {
            colWidths[i] = headers[i].Length;
        }

        // 2. Parse data, filter out old junk formats, and prevent screen wrapping
        List<string[]> parsedRecords = new List<string[]>();
        int maxColumnWidth = 22; // Limits column size so it doesn't break the console window

        foreach (string line in lines)
        {
            string[] parts = line.Split('|');

            // STRICT CHECK: Only load the new format
            if (parts.Length == headers.Length && parts[0].Trim().StartsWith("TXN-"))
            {
                for (int i = 0; i < parts.Length; i++)
                {
                    parts[i] = parts[i].Trim();

                    // Cut text if too long
                    if (parts[i].Length > maxColumnWidth)
                    {
                        parts[i] = parts[i].Substring(0, maxColumnWidth - 3) + "...";
                    }

                    if (parts[i].Length > colWidths[i])
                    {
                        colWidths[i] = parts[i].Length;
                    }
                }
                parsedRecords.Add(parts);
            }
        }

        if (parsedRecords.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("  Only old format records found. Please go to Delete Menu and 'Delete All Data' to start fresh.");
            Console.ResetColor();
            return;
        }

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"  Total Valid Records: {parsedRecords.Count}\n");
        Console.ResetColor();

        // 3. Draw Top Border
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write("  ┌");
        for (int i = 0; i < colWidths.Length; i++)
        {
            Console.Write(new string('─', colWidths[i] + 2));
            Console.Write(i == colWidths.Length - 1 ? "┐\n" : "┬");
        }

        // 4. Draw Headers
        Console.Write("  │");
        for (int i = 0; i < colWidths.Length; i++)
        {
            Console.Write(" " + headers[i].PadRight(colWidths[i]) + " │");
        }
        Console.WriteLine();

        // 5. Draw Middle Border
        Console.Write("  ├");
        for (int i = 0; i < colWidths.Length; i++)
        {
            Console.Write(new string('─', colWidths[i] + 2));
            Console.Write(i == colWidths.Length - 1 ? "┤\n" : "┼");
        }
        Console.ResetColor();

        // 6. Draw Data Rows
        foreach (string[] row in parsedRecords)
        {
            Console.Write("  │");
            for (int i = 0; i < colWidths.Length; i++)
            {
                // Color code the status text
                if (i == 5 && row[i] == "Fully Paid") Console.ForegroundColor = ConsoleColor.Green;
                else if (i == 5 && row[i] == "Partial") Console.ForegroundColor = ConsoleColor.Yellow;

                Console.Write(" " + row[i].PadRight(colWidths[i]) + " ");
                Console.ResetColor();
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("│");
                Console.ResetColor();
            }
            Console.WriteLine();
        }

        // 7. Draw Bottom Border
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write("  └");
        for (int i = 0; i < colWidths.Length; i++)
        {
            Console.Write(new string('─', colWidths[i] + 2));
            Console.Write(i == colWidths.Length - 1 ? "┘\n" : "┴");
        }
        Console.ResetColor();
    }

    public static void DeleteMenu()
    {
        string[] options = {
            "Delete All BSIS Data",
            "Delete All CHS Data",
            "Delete All WFT Data",
            "Delete All BPA Data",
            "Delete All TECHVOC Data",
            "Delete Specific Record",
            "Back to Main Menu"
        };

        while (true)
        {
            int choice = RunInteractiveMenu(options, "DELETE RECORDS");

            if (choice == options.Length - 1) break; // Back option

            if (choice >= 0 && choice <= 4)
            {
                DeleteAllRecords(deptNames[choice], files[choice]);
            }
            else if (choice == 5)
            {
                DeleteSpecificRecordMenu();
            }
            Pause();
        }
    }

    public static void DeleteSpecificRecordMenu()
    {
        string[] options = new string[deptNames.Length + 1];
        deptNames.CopyTo(options, 0);
        options[options.Length - 1] = "Cancel";

        int deptChoice = RunInteractiveMenu(options, "SELECT DEPARTMENT FOR DELETION");

        if (deptChoice == options.Length - 1) return;

        string filePath = files[deptChoice];
        string deptName = deptNames[deptChoice];

        Console.Clear();
        if (!File.Exists(filePath))
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"\n  No {deptName} records found!");
            Console.ResetColor();
            return;
        }

        var lines = File.ReadAllLines(filePath).ToList();
        if (lines.Count == 0)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"\n  No {deptName} records found!");
            Console.ResetColor();
            return;
        }

        DrawHeader($"{deptName} RECORDS", ConsoleColor.Cyan);
        for (int i = 0; i < lines.Count; i++)
        {
            string readableLine = lines[i].Replace("|", "  -  ");
            Console.WriteLine($"  [{i + 1}] {readableLine}");
        }

        Console.CursorVisible = true;
        int recordNum = GetValidInt($"\n  Enter record number to delete (1-{lines.Count}) or 0 to cancel: ");
        Console.CursorVisible = false;

        if (recordNum == 0) return;
        recordNum -= 1; 

        if (recordNum >= 0 && recordNum < lines.Count)
        {
            lines.RemoveAt(recordNum);
            ShowLoading("Deleting record", ConsoleColor.Red);
            File.WriteAllLines(filePath, lines);
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"\n\n  SUCCESS: Record {recordNum + 1} has been deleted!");
            Console.ResetColor();
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\n  Invalid record number!");
            Console.ResetColor();
        }
    }

    public static void DeleteAllRecords(string dept, string filepath)
    {
        Console.Clear();
        DrawHeader("WARNING", ConsoleColor.Red);
        if (File.Exists(filepath))
        {
            string[] confirmOptions = { "NO, Cancel", "YES, Delete Everything" };
            int confirm = RunInteractiveMenu(confirmOptions, $"Are you sure you want to delete ALL {dept} records?");

            if (confirm == 1)
            {
                ShowLoading("Wiping database", ConsoleColor.Red);
                File.Delete(filepath);
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\n\n  SUCCESS: All {dept} records have been deleted!");
                Console.ResetColor();
            }
            else
            {
                Console.WriteLine("\n  Delete operation cancelled.");
            }
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"\n  No {dept} records found to delete!");
            Console.ResetColor();
        }
    }


    public static int RunInteractiveMenu(string[] options, string prompt, bool isMainMenu = false)
    {
        int selectedIndex = 0;
        ConsoleKey keyPressed;

        do
        {
            Console.Clear();
            Console.WriteLine("\n\n"); 

            if (isMainMenu) DrawMainLogo();
            else DrawHeader(prompt, ConsoleColor.Cyan);

            Console.WriteLine("\n"); 

            int maxOptLen = options.Max(o => o.Length);
            int menuBoxWidth = maxOptLen + 6;
            int leftMargin = (Console.WindowWidth - menuBoxWidth) / 2;
            if (leftMargin < 0) leftMargin = 0;

            for (int i = 0; i < options.Length; i++)
            {
                Console.SetCursorPosition(leftMargin, Console.CursorTop);

                if (i == selectedIndex)
                {
                    Console.ForegroundColor = ConsoleColor.Black;
                    Console.BackgroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"  > {options[i].PadRight(maxOptLen + 2)}");
                    Console.ResetColor();
                }
                else
                {
                    Console.WriteLine($"    {options[i]}");
                }
            }

            Console.WriteLine("\n");

            Console.ForegroundColor = ConsoleColor.DarkGray;
            string hint = "(Use Up/Down Arrows to navigate, Enter to select)";
            Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - hint.Length) / 2), Console.CursorTop);
            Console.WriteLine(hint);
            Console.ResetColor();

            ConsoleKeyInfo keyInfo = Console.ReadKey(true);
            keyPressed = keyInfo.Key;

            if (keyPressed == ConsoleKey.UpArrow)
            {
                selectedIndex--;
                if (selectedIndex == -1) selectedIndex = options.Length - 1;
            }
            else if (keyPressed == ConsoleKey.DownArrow)
            {
                selectedIndex++;
                if (selectedIndex == options.Length) selectedIndex = 0;
            }

        } while (keyPressed != ConsoleKey.Enter);

        return selectedIndex;
    }

    public static void ShowLoading(string message, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.Write($"  {message} ");
        char[] spinner = { '|', '/', '-', '\\' };
        for (int i = 0; i < 15; i++)
        {
            Console.Write(spinner[i % 4]);
            Thread.Sleep(100);
            Console.SetCursorPosition(Console.CursorLeft - 1, Console.CursorTop);
        }
        Console.Write("Done! ");
        Console.ResetColor();
    }

    public static void DrawMainLogo()
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        string[] logo = {
            @"  ____  _____ ____  __  __ ____   ",
            @" / ___|| ____|  _ \|  \/  / ___|  ",
            @" \___ \|  _| | |_) | |\/| \___ \  ",
            @"  ___) | |___|  _ <| |  | |___) | ",
            @" |____/|_____|_| \_\_|  |_|____/  "
        };

        int logoMargin = (Console.WindowWidth - logo[0].Length) / 2;
        if (logoMargin < 0) logoMargin = 0;

        foreach (string line in logo)
        {
            Console.SetCursorPosition(logoMargin, Console.CursorTop);
            Console.WriteLine(line);
        }

        Console.ForegroundColor = ConsoleColor.DarkGray;
        string subText = "SCHOOL EVENT REGISTRATION MANAGEMENT SYSTEM";
        Console.WriteLine();
        Console.SetCursorPosition(Math.Max(0, (Console.WindowWidth - subText.Length) / 2), Console.CursorTop);
        Console.WriteLine(subText + "\n");
        Console.ResetColor();
    }

    public static void DrawHeader(string message, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        string line = new string('─', message.Length + 4);

        string top = $"┌{line}┐";
        string mid = $"│  {message}  │";
        string bot = $"└{line}┘";

        int margin = (Console.WindowWidth - top.Length) / 2;
        if (margin < 0) margin = 0;

        Console.SetCursorPosition(margin, Console.CursorTop); Console.WriteLine(top);
        Console.SetCursorPosition(margin, Console.CursorTop); Console.WriteLine(mid);
        Console.SetCursorPosition(margin, Console.CursorTop); Console.WriteLine(bot);
        Console.WriteLine();
        Console.ResetColor();
    }

    public static void Pause()
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("\n  Press any key to continue...");
        Console.ResetColor();
        Console.ReadKey(true);
    }

    public static int GetValidInt(string prompt)
    {
        int result;

        int margin = (Console.WindowWidth - prompt.Length - 10) / 2;
        if (margin < 0) margin = 0;

        Console.SetCursorPosition(margin, Console.CursorTop);
        Console.Write(prompt);

        while (!int.TryParse(Console.ReadLine(), out result))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.SetCursorPosition(margin, Console.CursorTop);
            Console.WriteLine("Invalid input! Please enter a number.");
            Console.ResetColor();
            Console.SetCursorPosition(margin, Console.CursorTop);
            Console.Write(prompt);
        }
        return result;
    }

    public static double GetValidDouble(string prompt)
    {
        double result;

        int margin = (Console.WindowWidth - prompt.Length - 10) / 2;
        if (margin < 0) margin = 0;

        Console.SetCursorPosition(margin, Console.CursorTop);
        Console.Write(prompt);

        while (!double.TryParse(Console.ReadLine(), out result))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.SetCursorPosition(margin, Console.CursorTop);
            Console.WriteLine("Invalid input! Please enter a valid amount.");
            Console.ResetColor();
            Console.SetCursorPosition(margin, Console.CursorTop);
            Console.Write(prompt);
        }
        return result;
    }
}