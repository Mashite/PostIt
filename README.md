# PostIt

PostIt is a colorful Windows study board for technical interview prep. Its 40-day curriculum has 117 predefined topics covering senior .NET engineering, technical leadership, cloud deployment, and AI engineering. The final day ends with a senior software engineer mock interview.

Built with WPF and .NET 10.

## Use the board

- Open **Today** for the cards scheduled for the current date. Use **Study day** to jump to another day or **All days** to see the full plan.
- Click a card to open its details. Set it to **Not Started**, **In Progress**, **Completed**, or **Need Review**, pick a Post-it color, and write or edit your private notes. Click **Save** to keep your changes.
- In the details window, use **Copy study prompt** to copy an interactive interview practice prompt for the topic. Paste it into the AI assistant you want to study with.
- Use the progress summary to see how much you’ve completed and how many topics still need review. Your notes are visible in the card details.
- Use **Next** to open the next unfinished curriculum topic. The board shows planned time and any recorded study minutes. Open **Archive** to read retired topics and their saved notes and history.

## Quick Review

At startup, review up to ten distinct prompts from active **Completed** and **Need Review** topics. Previous misses and **Review again** come first, followed by Need Review topics. Ties favor unanswered questions and then shuffle. **Skip** leaves the previous result alone. **Continue to app** closes the review at any time. Submitted answers are saved immediately. The summary counts answered questions as reviewed and lists skips separately.

Choose **Edit questions** to open `questions.json` in Notepad. The first time, replace the empty `[]` with your JSON array and save as UTF-8. Choose **Reload** on the empty screen. Changes during a session take effect on the next launch. You can also paste new entries into the existing array, separated by commas.

These two examples are for the format only. Replace the topic placeholders with the exact titles on your board or the topic GUIDs from the plan. Use GUIDs for duplicate titles or to keep a link after a rename. Unmatched titles and archived topics are skipped.

```json
[
  {
    "id": "sample-open",
    "topic": "YOUR TOPIC TITLE",
    "question": "What does FIFO mean?",
    "answer": "First in, first out."
  },
  {
    "id": "sample-choice",
    "topic": "YOUR TOPIC TITLE",
    "question": "Which structure normally uses FIFO?",
    "options": ["Stack", "Queue", "Set"],
    "answer": "Queue",
    "explanation": "A queue removes the oldest item first."
  }
]
```

Give each question a unique, stable string `id`. Use a new ID for a replacement question so it starts without a result. Omit `options` for self-assessment. For multiple choice, supply at least two distinct options, an answer matching one option exactly, and a short explanation.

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

Existing schedules stay in place on startup. The curriculum upgrade is opt-in in code and is disabled during ordinary use. Quick Review reads only the board's topic IDs, titles and statuses.

Also copy `questions.json` and `review-results.json` from that folder if present. The latter records the latest result per question ID (`true` for known, `false` for review). Back up existing destination files before replacing them. Copying the portable executable alone leaves all three data files behind.

## Run the study plan checks

```powershell
dotnet run --project .\PostIt.Tests\PostIt.Tests.csproj
```

