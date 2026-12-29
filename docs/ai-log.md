# AI log

Corrections made to AI output. Source for "How I used AI" in the README.

Format: **phase - what the AI produced - how it was found - what was done.**

1. **Spec - stale withdraw.** The AI added a confirmation for withdrawing a presented application, but a screen still showing a draft would have skipped it. Found by the independent `spec-reviewer` agent. Withdraw now sends the status the recruiter saw.
2. **Spec - lost summary edits.** "First save wins" could be bypassed if the profile refreshed while the editor was open. Found by `spec-reviewer`. The starting text is now fixed when the editor opens.
3. **Spec - missing fixes.** Only two refusal codes said what to do about them, although the statement asks for it every time. Found by `spec-reviewer`. Added a table with the reason and fix for each code.
4. **Skeleton - mixed EF Core versions.** Pinning only Design and the Npgsql provider left the test project on an older EF Core patch, so it did not compile. Found by `dotnet build`. Pinned `Microsoft.EntityFrameworkCore.Relational` in the API.
