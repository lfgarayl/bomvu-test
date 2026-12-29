using Microsoft.EntityFrameworkCore;

namespace Api.Data;

// Call these first in a transaction, before reading what the decision needs.
// PostgreSQL releases the lock when the transaction ends.
public static class Locks
{
    // Changes to one candidate happen one at a time; reads and other candidates don't wait
    public static Task LockCandidate(this AppDbContext db, string id) =>
        db.Database.ExecuteSqlAsync($"SELECT 1 FROM candidates WHERE id = {id} FOR UPDATE");

    // For a reset: waits for every change in progress, and new ones wait for it
    public static Task LockAllCandidates(this AppDbContext db) =>
        db.Database.ExecuteSqlAsync($"LOCK TABLE candidates IN EXCLUSIVE MODE");
}
