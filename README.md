# PostIt

PostIt is a colorful Windows study board for technical interview prep. It comes with a 40-day plan for senior .NET and tech lead interviews. See what’s on today’s schedule, track what needs review, and keep private notes for each topic.

Built with WPF and .NET 10.

## Use the board

- Open **Today** for the cards scheduled for the current date. Use **Study day** to jump to another day or **All days** to see the full plan.
- Click a card to open its details. Set it to **Not Started**, **In Progress**, **Completed**, or **Need Review**, pick a Post-it color, and write or edit your private notes. Click **Save** to keep your changes.
- Use the progress summary to see how much you’ve completed and how many topics still need review. Your notes are visible in the card details.

## Run from source

With the .NET 10 SDK installed on Windows, run this from the directory containing `PostIt.Wpf`:

```powershell
dotnet run --project .\PostIt.Wpf\PostIt.Wpf.csproj
```

## Publish a portable Windows build

The publish profile bundles the app and its runtime into a single Windows x64 executable.

```powershell
dotnet publish .\PostIt.Wpf\PostIt.Wpf.csproj -c Release -p:PublishProfile=Portable-win-x64
```

Open `PostIt.Wpf\bin\Release\net10.0-windows\win-x64\portable\PostIt.Wpf.exe` or copy it to another Windows x64 computer and run it there.

## Back up or move your study plan

PostIt saves your plan, progress, colors, and notes in `%LOCALAPPDATA%\PostIt\study-plan.json`. To take them to another computer, close the app and copy that file to the same location on the destination computer. Create the `PostIt` folder if needed.

