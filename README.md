# DFlashCards

A Windows desktop app for turning local documents and notes into flashcards. Generate drafts with Ollama, keep only the cards you want, and study offline. You can also create and review cards without installing a model.

[Website](https://dhruv-bajaj.github.io/DFlashCards/) · [Download the Windows x64 installer](https://github.com/dhruv-bajaj/DFlashCards/releases/latest/download/DFlashCards-Setup.exe) · [Release notes](https://github.com/dhruv-bajaj/DFlashCards/releases/latest)

![DFlashCards dashboard with an empty library](Dashboard.png)

## Install on Windows

1. Use Windows 10 or 11 x64. Download **DFlashCards-Setup.exe** from Releases. The installer includes the .NET desktop runtime. Ollama and its model files are separate.
2. The installer is unsigned. To check file integrity, run the following command in PowerShell from your download folder and compare the result with the SHA-256 published in the release notes.

   ~~~powershell
   Get-FileHash .\DFlashCards-Setup.exe -Algorithm SHA256
   ~~~

3. Run the installer for your Windows account. Choose whether to add a desktop shortcut. Start **DFlashCards** from the Start menu.
4. To skip AI setup, go to **My decks → Add card**, enter a deck name, question and answer, and save.

## Set up local generation

1. Download [Ollama for Windows](https://ollama.com/download/windows). Run the installer, launch Ollama and leave it running in the background. See the [Windows guide](https://docs.ollama.com/windows) for platform and driver requirements.
2. Open a new PowerShell window. Check the installation and download [Gemma 4 E2B](https://ollama.com/library/gemma4:e2b). Allow several GB of free disk space for the model and additional memory while it runs. If the model already appears in the list, you can skip the pull.

   ~~~powershell
   ollama --version
   ollama list
   ollama pull gemma4:e2b
   ollama list
   ~~~

3. Verify that local generation works and that Ollama reports the model through its API.

   ~~~powershell
   ollama run gemma4:e2b "Reply with the word ready."
   (Invoke-RestMethod http://127.0.0.1:11434/api/tags).models | Select-Object name
   ~~~

4. Open **Settings → Test connection and refresh models**. Select **gemma4:e2b**. Your choice is saved automatically. This app uses the loopback address above. No API key or account is required for a downloaded local model.
5. To switch, pull a compatible local text generation model, for example with **ollama pull qwen3.5:4b**, refresh the list and select it. Models must support JSON output. Use locally downloaded models only. For sensitive material, check Ollama's configuration and disable any cloud features or work disconnected after setup.
6. Start with a short paragraph in **Create cards**. Check the question, answer and excerpt before importing a large folder.

## Create and review

- Open **Create cards**. Drop files, select a folder including subfolders, or paste notes. Enter a deck name or pick an existing deck to append cards. Folder import includes all supported files in that tree, so choose a dedicated folder.
- Supported inputs are PDFs with selectable text, DOCX, PPTX slide text, TXT, Markdown, and saved HTML or HTM. Scans, diagrams, encrypted documents, speaker notes, legacy Office formats, URLs and YouTube are outside this release.
- **Generate drafts** processes sections sequentially. **Stop** keeps completed drafts in memory. The app filters duplicate questions and checks for a matching source excerpt. A matching excerpt does not guarantee a correct answer.
- In **Drafts**, uncheck unwanted cards and choose **Save selected**, or use **Save all** to include every draft. Save before closing. Remaining drafts are temporary.
- In **My decks**, select a deck on the left to browse, rename, add, edit, search or delete. Removing the final card also removes that deck. Select multiple decks using Ctrl or Shift, then **Study** or **Shuffle**. Shuffle affects the session only.
- In **Study**, click the card to reveal the answer. Star individual cards for later. Return to Home to resume the current session or choose Finish on the last card. **Revision** gathers marked cards across decks. Filter by deck name or question, shuffle the results or remove marks. Marks persist after restart.
- Shortcuts in Study include Space to reveal or hide, arrow keys to navigate, R to toggle a mark, S to shuffle, F11 for full screen, and Esc to exit full screen or return to decks.

## Privacy, backup and upgrades

Cards, source names, excerpts and revision marks are stored in plain text in **%LOCALAPPDATA%\DFlashCards\library.json**. Preferences are in **preferences.json** beside it. Keep these files private. To back up or restore, close the app and copy the folder to or from a secure location. Preserve the existing copy before restoring.

The application sends document sections to the local Ollama API for generation. The optional startup update check requests release metadata from GitHub without including your cards or documents. Switch it off under **Settings** to avoid that request. **Check now** works manually. When a newer stable installer is available, the app offers to open the release page. Close the app and run the new installer to update. Uninstalling from Windows Settings leaves the library in place.

## Troubleshooting

| Symptom | What to try |
|---|---|
| Command not found | Reopen PowerShell after installing Ollama. |
| Ollama offline | Start Ollama from the Start menu. If using the CLI alone, run **ollama serve** in a separate terminal. Only one server should use port 11434. |
| Empty model list | Run **ollama list**, verify the local API above, then refresh Settings. |
| Slow or interrupted generation | Try one small document, free memory, or select a smaller local model. The first model load can take longer. |
| No drafts | Check for readable text, duplicate questions and unsupported model output. Try pasting a short factual passage. |
| Update check failed | Check connectivity or visit Releases manually. Studying saved cards works offline. |

## Build and test

Install the .NET 10 SDK, PowerShell 7 and Inno Setup 6 on Windows x64. From a clean checkout, run the following commands in PowerShell. Adjust the compiler path for your installation.

~~~powershell
dotnet restore -r win-x64 -p:SelfContained=true
./Build.ps1 -Compiler "C:\Program Files (x86)\Inno Setup 6\ISCC.exe"
~~~

The build publishes a self-contained payload, runs synthetic tests in a temporary library, checks payload file types and creates **releases\DFlashCards-Setup.exe**. Use **-Offline** after restoring to skip network restore. The Git allowlist excludes local data and build outputs. Add new source files to the allowlist explicitly.
