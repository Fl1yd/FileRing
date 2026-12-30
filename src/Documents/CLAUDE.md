# Documents, PDF, books

| File | What it decides |
|---|---|
| `DocumentMaker.cs` | who gets the job: Office, Edge or PDFium |
| `PdfMaker.cs` | compress a PDF, split it into pictures and text, merge several into one, take some pages |
| `PdfFile.cs`, `PdfiumMethods.cs` | a wrapper over PDFium, nothing else calls it |
| `OfficeApp.cs` | Word, Excel and PowerPoint installed by the user |
| `Edge.cs` | Edge without a window: printing to PDF and parsing HTML |
| `BookReader.cs`, `Fb2Reader.cs`, `EpubReader.cs` | any text into one `Book` |
| `BookCleaner.cs` | what gets into a book from someone else's HTML |
| `BookWriter.cs`, `EpubWriter.cs` | a `Book` into a page for printing, TXT and EPUB |

## How it works

- A new text format: teach the app to read it into a `Book` or to write it from one. The rest works
  by itself.
- Finished HTML is printed to PDF as is, with its own styling. Everything else is printed with our
  page, which is not allowed to use the network or scripts.
- The "Pages" action arrives without the pages themselves (`Operation.NeedsPages`). `JobQueue` then
  asks the window to show them, and the job starts after the choice in `Views/PagesPanel`.
- Extra pages are not deleted from a copy. The wanted ones are moved into a new file instead,
  otherwise the removed content would stay inside.
- Documents go one at a time: they have their own queue in `JobQueue`.
- Edge runs with a separate profile in `data\edge` and does not touch the user's tabs.
- PDF compression changes only pictures. Transparent ones and ones repeated across pages stay as they
  were.

## Traps

- PDFium must not be called from two threads: every call in `PdfFile` is under a shared lock.
- There is only one PowerPoint per computer: close it only if it is empty and invisible.
- Office takes the profile folder from whoever called it. With a substituted one it cannot save
  anything, so `build.ps1` restores the environment before running the tests.

## Intentionally absent

- PDF to Word: the layout always falls apart.
- Text recognition on scans.
- A bundled LibreOffice: hundreds of megabytes for the sake of those who have no Office.
