    
using Library.ApplicationCore;
using Library.ApplicationCore.Entities;
using Library.ApplicationCore.Enums;
using Library.Console;
using Library.Infrastructure.Data;

public class ConsoleApp
{
    ConsoleState _currentState = ConsoleState.PatronSearch;

    List<Patron> matchingPatrons = new List<Patron>();

    Patron? selectedPatronDetails = null;
    Loan selectedLoanDetails = null!;

    IPatronRepository _patronRepository;
    ILoanRepository _loanRepository;
    ILoanService _loanService;
    IPatronService _patronService;
    JsonData _jsonData; // <-- add field

    public ConsoleApp(
        ILoanService loanService,
        IPatronService patronService,
        IPatronRepository patronRepository,
        ILoanRepository loanRepository,
        JsonData jsonData) // <-- add parameter
    {
        _patronRepository = patronRepository;
        _loanRepository = loanRepository;
        _loanService = loanService;
        _patronService = patronService;
        _jsonData = jsonData; // <-- store
    }

    public async Task Run()
    {
        while (true)
        {
            switch (_currentState)
            {
                case ConsoleState.PatronSearch:
                    _currentState = await PatronSearch();
                    break;
                case ConsoleState.PatronSearchResults:
                    _currentState = await PatronSearchResults();
                    break;
                case ConsoleState.PatronDetails:
                    _currentState = await PatronDetails();
                    break;
                case ConsoleState.LoanDetails:
                    _currentState = await LoanDetails();
                    break;
            }
        }
    }

    async Task<ConsoleState> PatronSearch()
    {
        string searchInput = ReadPatronName();

        matchingPatrons = await _patronRepository.SearchPatrons(searchInput);

        // Guard-style clauses for edge cases
        if (matchingPatrons.Count > 20)
        {
            Console.WriteLine("More than 20 patrons satisfy the search, please provide more specific input...");
            return ConsoleState.PatronSearch;
        }
        else if (matchingPatrons.Count == 0)
        {
            Console.WriteLine("No matching patrons found.");
            return ConsoleState.PatronSearch;
        }

        Console.WriteLine("Matching Patrons:");
        PrintPatronsList(matchingPatrons);
        return ConsoleState.PatronSearchResults;
    }

    static string ReadPatronName()
    {
        string? searchInput = null;
        while (String.IsNullOrWhiteSpace(searchInput))
        {
            Console.Write("Enter a string to search for patrons by name: ");

            searchInput = Console.ReadLine();
        }
        return searchInput;
    }

    static void PrintPatronsList(List<Patron> matchingPatrons)
    {
        int patronNumber = 1;
        foreach (Patron patron in matchingPatrons)
        {
            Console.WriteLine($"{patronNumber}) {patron.Name}");
            patronNumber++;
        }
    }

    async Task<ConsoleState> PatronSearchResults()
    {
        CommonActions options = CommonActions.Select | CommonActions.SearchPatrons | CommonActions.Quit;
        CommonActions action = ReadInputOptions(options, out int selectedPatronNumber);
        if (action == CommonActions.Select)
        {
            if (selectedPatronNumber >= 1 && selectedPatronNumber <= matchingPatrons.Count)
            {
                var selectedPatron = matchingPatrons[selectedPatronNumber - 1];
                selectedPatronDetails = await _patronRepository.GetPatron(selectedPatron.Id);
                if (selectedPatronDetails != null)
                {
                    Console.WriteLine($"Selected Patron: {selectedPatronDetails.Name}");
                }
                return ConsoleState.PatronDetails;
            }
        }
        else if (action == CommonActions.Quit)
        {
            Environment.Exit(0);
        }

        return ConsoleState.PatronSearchResults;
    }

    // Add back ReadInputOptions with SearchBooks support
    static CommonActions ReadInputOptions(CommonActions options, out int optionNumber)
    {
        CommonActions action;
        optionNumber = 0;
        do
        {
            Console.WriteLine();
            WriteInputOptions(options);
            string? userInput = Console.ReadLine();

            action = userInput switch
            {
                "q" when options.HasFlag(CommonActions.Quit) => CommonActions.Quit,
                "s" when options.HasFlag(CommonActions.SearchPatrons) => CommonActions.SearchPatrons,
                "m" when options.HasFlag(CommonActions.RenewPatronMembership) => CommonActions.RenewPatronMembership,
                "e" when options.HasFlag(CommonActions.ExtendLoanedBook) => CommonActions.ExtendLoanedBook,
                "r" when options.HasFlag(CommonActions.ReturnLoanedBook) => CommonActions.ReturnLoanedBook,
                "b" when options.HasFlag(CommonActions.SearchBooks) => CommonActions.SearchBooks,
                _ when int.TryParse(userInput, out optionNumber) => CommonActions.Select,
                _ => CommonActions.Repeat
            };

            if (action == CommonActions.Repeat)
            {
                Console.WriteLine("Invalid input. Please try again.");
            }
        } while (action == CommonActions.Repeat);
        return action;
    }

    // Add back WriteInputOptions with SearchBooks text
    static void WriteInputOptions(CommonActions options)
    {
        Console.WriteLine("Input Options:");
        if (options.HasFlag(CommonActions.ReturnLoanedBook))
        {
            Console.WriteLine(" - \"r\" to mark as returned");
        }
        if (options.HasFlag(CommonActions.ExtendLoanedBook))
        {
            Console.WriteLine(" - \"e\" to extend the book loan");
        }
        if (options.HasFlag(CommonActions.RenewPatronMembership))
        {
            Console.WriteLine(" - \"m\" to extend patron's membership");
        }
        if (options.HasFlag(CommonActions.SearchPatrons))
        {
            Console.WriteLine(" - \"s\" for new search");
        }
        if (options.HasFlag(CommonActions.SearchBooks))
        {
            Console.WriteLine(" - \"b\" to check for book availability");
        }
        if (options.HasFlag(CommonActions.Quit))
        {
            Console.WriteLine(" - \"q\" to quit");
        }
        if (options.HasFlag(CommonActions.Select))
        {
            Console.WriteLine("Or type a number to select a list item.");
        }
    }

    async Task<ConsoleState> PatronDetails()
    {
        // Display patron details
        if (selectedPatronDetails != null)
        {
            Console.WriteLine($"Patron: {selectedPatronDetails.Name}");
            Console.WriteLine($"Membership Expiry: {selectedPatronDetails.MembershipEnd}");
            
            if (selectedPatronDetails.Loans?.Any() == true)
            {
                Console.WriteLine("\nLoans:");
                int loanNumber = 1;
                foreach (var loan in selectedPatronDetails.Loans)
                {
                    Console.WriteLine($"{loanNumber}) {loan.BookItem?.Book?.Title ?? "Unknown"} - Due: {loan.DueDate}");
                    loanNumber++;
                }
            }
        }

        CommonActions options = CommonActions.Select | CommonActions.SearchPatrons | CommonActions.RenewPatronMembership | CommonActions.SearchBooks | CommonActions.Quit;
        CommonActions action = ReadInputOptions(options, out int selectedLoanNumber);

        if (action == CommonActions.Select)
        {
            if (selectedPatronDetails?.Loans != null && selectedLoanNumber >= 1 && selectedLoanNumber <= selectedPatronDetails.Loans.Count())
            {
                selectedLoanDetails = selectedPatronDetails.Loans.ElementAt(selectedLoanNumber - 1);
                return ConsoleState.LoanDetails;
            }
        }
        else if (action == CommonActions.SearchBooks)
        {
            return await SearchBooks();
        }
        else if (action == CommonActions.RenewPatronMembership)
        {
            var result = await _patronService.RenewMembership(selectedPatronDetails!.Id);
            Console.WriteLine($"Membership renewal status: {result}");
            selectedPatronDetails = await _patronRepository.GetPatron(selectedPatronDetails.Id);
        }
        else if (action == CommonActions.SearchPatrons)
        {
            return ConsoleState.PatronSearch;
        }
        else if (action == CommonActions.Quit)
        {
            Environment.Exit(0);
        }

        return ConsoleState.PatronDetails;
    }

    async Task<ConsoleState> LoanDetails()
    {
        if (selectedLoanDetails != null)
        {
            Console.WriteLine($"\nLoan Details:");
            Console.WriteLine($"Book: {selectedLoanDetails.BookItem?.Book?.Title ?? "Unknown"}");
            Console.WriteLine($"Due Date: {selectedLoanDetails.DueDate}");
            Console.WriteLine($"Return Date: {selectedLoanDetails.ReturnDate?.ToString() ?? "Not returned"}");
        }

        CommonActions options = CommonActions.ExtendLoanedBook | CommonActions.ReturnLoanedBook | CommonActions.SearchPatrons | CommonActions.Quit;
        CommonActions action = ReadInputOptions(options, out _);

        if (action == CommonActions.ExtendLoanedBook)
        {
            var result = await _loanService.ExtendLoan(selectedLoanDetails.Id);
            Console.WriteLine($"Loan extension status: {result}");
            if (selectedPatronDetails != null)
            {
                selectedPatronDetails = await _patronRepository.GetPatron(selectedPatronDetails.Id);
            }
            return ConsoleState.PatronDetails;
        }
        else if (action == CommonActions.ReturnLoanedBook)
        {
            var result = await _loanService.ReturnLoan(selectedLoanDetails.Id);
            Console.WriteLine($"Return status: {result}");
            if (selectedPatronDetails != null)
            {
                selectedPatronDetails = await _patronRepository.GetPatron(selectedPatronDetails.Id);
            }
            return ConsoleState.PatronDetails;
        }
        else if (action == CommonActions.SearchPatrons)
        {
            return ConsoleState.PatronSearch;
        }
        else if (action == CommonActions.Quit)
        {
            Environment.Exit(0);
        }

        return ConsoleState.PatronDetails;
    }

    async Task<ConsoleState> SearchBooks()
    {
        string? bookTitle = null;
        while (string.IsNullOrWhiteSpace(bookTitle))
        {
            Console.Write("Enter a book title to search for: ");
            bookTitle = Console.ReadLine();
        }

        await _jsonData.EnsureDataLoaded();

        // Find the book by exact title (case-insensitive)
        var book = _jsonData.Books!
            .FirstOrDefault(b => string.Equals(b.Title, bookTitle, StringComparison.OrdinalIgnoreCase));

        if (book == null)
        {
            Console.WriteLine($"No book found with title \"{bookTitle}\".");
            return ConsoleState.PatronDetails;
        }

        // Retrieve the corresponding BookItem using the BookId
        var bookItem = _jsonData.BookItems!
            .FirstOrDefault(bi => bi.BookId == book.Id);

        if (bookItem == null)
        {
            Console.WriteLine($"{book.Title} is available for loan");
            return ConsoleState.PatronDetails;
        }

        // Check for an active loan (ReturnDate == null) for this BookItem
        var activeLoan = _jsonData.Loans!
            .FirstOrDefault(l => l.BookItemId == bookItem.Id && l.ReturnDate == null);

        if (activeLoan == null)
        {
            Console.WriteLine($"{book.Title} is available for loan");
        }
        else
        {
            Console.WriteLine($"{book.Title} is on loan to another patron. The return due date is {activeLoan.DueDate}");
        }

        return ConsoleState.PatronDetails;
    }
}
